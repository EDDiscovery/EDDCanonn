/******************************************************************************
 * 
 * Copyright © 2022-2022 EDDiscovery development team
 * 
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at:
 * 
 *     http://www.apache.org/licenses/LICENSE-2.0
 * 
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 * 
 ******************************************************************************/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using EDDCanonnPanel.Base;
using EDDCanonnPanel.Utility;
using QuickJSON;

namespace EDDCanonnPanel.Emitter
{
    public class CanonnEmitter

    {
        private TaskPool dataHandler;

        public CanonnEmitter()
        {
            Debug.WriteLine("EDDCanonnEmitter Made instance");

            CanonnEDDClass.OnNewJournalEntry += ProcessJournalEntry;
            CanonnEDDClass.OnTermination += Closing;

            dataHandler = new TaskPool();

            lock (canonnPushLock) //wip
                InitializeWhitelist();
        }

        private readonly object canonnPushLock = new object();
        private void ProcessJournalEntry(EDDDLLInterfaces.EDDDLLIF.JournalEntry entry)
        {
            if (entry.json == null || Whitelist == null || string.IsNullOrEmpty(entry.eventid))
                return;

            JObject o = entry.json.JSONParseObject();
            if (o == null)
                return;

            string eventId = entry.eventid;

            if (IsEventValid(eventId, o)) // Send event to canonn if valid.
            {
                dataHandler.StartTaskAsync($"Emitter - Canonn-Push : Event => {eventId}", 
                    () =>
                    {

                        lock (canonnPushLock)
                        {
                            string payload = Payload.BuildPayload(entry, CanonnEDDClass.GetStatusJson()).ToString(true, "  ");
                            string buildMsg = Environment.NewLine + $"Build payload for: {eventId} => " + Environment.NewLine + $" {payload} " + Environment.NewLine;
                            System.Diagnostics.Debug.WriteLine(buildMsg);

                            (bool success, string response) = WebRequests.PerformPostRequest(LinkUtil.CanonnPostUrl, payload, "application/json");

                            string statusMsg = Environment.NewLine + $"Status: =>" + Environment.NewLine + $" {success} : {response} " + Environment.NewLine;
                            System.Diagnostics.Debug.WriteLine(statusMsg);
                        }
                    },
                    ex =>
                    {
                        string error = $"EDDCanonn Unexpected error in Canonn-Push: {ex}";
                        System.Diagnostics.Debug.WriteLine(error);
                    }
                );
            }
        }

        public void Closing()
        {
            dataHandler?.Closing();
        }

        #region WhiteList

        private WhitelistData Whitelist;
        private void InitializeWhitelist()
        {
            Whitelist = new WhitelistData();
            // Fetch the whitelist
            dataHandler.StartTaskAsync("Emitter - InitializeWhitelist",
                () =>
                {
                    try
                    {
                        JArray whitelistItems = WebRequests.PerformGetRequest(LinkUtil.CanonnPostUrl + "Whitelist")
                        .response.JSONParseArray();
                        if (whitelistItems == null || whitelistItems.Count == 0)
                            throw new Exception("EDDCanonn Whitelist is null");

                        for (int i = 0; i < whitelistItems.Count; i++)
                        {
                            AddToWhitelistItem(whitelistItems[i].Object());
                        }

                    }
                    catch (Exception ex)
                    {
                        string error = $"EDDCanonn Error processing whitelist: {ex}";
                        System.Diagnostics.Debug.WriteLine(error);
                        throw;
                    }
                },
                ex =>
                {
                    Whitelist = null;
                    string error = $"EDDCanonn Error in InitializeWhitelist Task: {ex}";
                    System.Diagnostics.Debug.WriteLine(error);
                }
            );
        }

        private void AddToWhitelistItem(JObject itemObject)
        {
            string definitionRaw = itemObject["definition"].Str();
            if (string.IsNullOrEmpty(definitionRaw))
                return;

            JObject definitionObject = definitionRaw.JSONParse().Object();

            // Default key to identify the type. Choose the most common one.
            string typeKey = "event";
            string typeValue = definitionObject[typeKey].Str();
            // Everything that does not contain the default key is treated as undefined.
            if (string.IsNullOrEmpty(typeValue))
                typeValue = "undefined";

            WhitelistEvent existingEvent = null;
            for (int e = 0; e < Whitelist.Events.Count; e++)
            {
                if (Whitelist.Events[e].Type.Equals(typeValue, StringComparison.InvariantCultureIgnoreCase))
                {
                    existingEvent = Whitelist.Events[e];
                    break;
                }
            }

            if (existingEvent == null)
            {
                existingEvent = new WhitelistEvent { Type = typeValue };
                Whitelist.Events.Add(existingEvent);
            }

            Dictionary<string, object> dataBlock = new Dictionary<string, object>();
            List<string> keys = new List<string>(definitionObject.PropertyNames());

            for (int kk = 0; kk < keys.Count; kk++)
            {
                string key = keys[kk];
                if (!key.Equals(typeKey, StringComparison.InvariantCultureIgnoreCase))
                {
                    object val = definitionObject[key].Value;
                    dataBlock[key] = val;
                }
            }
            if (dataBlock.Count > 0)
                existingEvent.DataBlocks.Add(dataBlock);
        }

        private bool IsEventValid(string eventName, JObject jsonObject)
        {
            WhitelistEvent eventNode = Whitelist.Events.FirstOrDefault(e =>
                e.Type.Equals(eventName, StringComparison.InvariantCultureIgnoreCase));

            if (eventNode != null && IsDataBlockValid(eventNode, jsonObject))
                return true;

            if (eventNode == null)
            {
                eventNode = Whitelist.Events.FirstOrDefault(e =>
                e.Type.Equals("undefined", StringComparison.InvariantCultureIgnoreCase));

                if (eventNode != null && IsDataBlockValid(eventNode, jsonObject))
                    return true;
            }

            return false;
        }

        private bool IsDataBlockValid(WhitelistEvent eventNode, JObject jsonObject)
        {
            if (eventNode.DataBlocks.Count == 0)
                return true;

            foreach (var dataBlock in eventNode.DataBlocks)
            {
                bool allKeyValuePairsMatch = true;

                foreach (var key in dataBlock.Keys)
                {
                    if (!jsonObject.Contains(key))
                    {
                        allKeyValuePairsMatch = false;
                        break;
                    }

                    if (!jsonObject[key].ToString().Trim('"').Equals(dataBlock[key].ToString()
                        , StringComparison.InvariantCultureIgnoreCase))
                    {
                        allKeyValuePairsMatch = false;
                        break;
                    }
                }

                if (allKeyValuePairsMatch)
                    return true;
            }

            return false;
        }
        #endregion
    }
}
