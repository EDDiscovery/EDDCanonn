/******************************************************************************
 * 
 * Copyright 2022-2026 EDDiscovery development team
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

using EDDCanonnPanel.Base;
using EDDCanonnPanel.Utility;
using ExtendedControls;
using QuickJSON;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using static EDDDLLInterfaces.EDDDLLIF;


namespace EDDCanonnPanel
{
    partial class EDDCanonnUserControl : UserControl, IEDDPanelExtension
    {

        private readonly TaskPool dataHandler;
        private EDDPanelCallbacks PanelCallBack;
        private EDDCallBacks DLLCallBack;

        public EDDCanonnUserControl()
        {
            InitializeComponent();
            dataHandler = new TaskPool();
            AutoScaleMode = AutoScaleMode.Inherit;
        }

        #region EDD Panel Interface

        public void Initialise(EDDPanelCallbacks callbacks, int displayid, string themeasjson, string configuration)
        {
            DLLCallBack = CanonnEDDClass.DLLCallBack;
            PanelCallBack = callbacks;
            ThemeChanged(themeasjson);
            UpdateSystemBar("Start Up...");
            linkLabelEDDCanonn.Text = "EDDCanonn v" + CanonnUtil.V;
        }

        public bool SupportTransparency => false;
        public bool DefaultTransparent => false;

        public void SetTransparency(bool ison, Color curcol)
        {
            this.BackColor = curcol;
        }

        public void TransparencyModeChanged(bool on)
        {
        }

        public void LoadLayout()
        {
            PanelCallBack.LoadGridLayout(dataGridPatrol);
            PanelCallBack.LoadGridLayout(dataGridViewData);
            PanelCallBack.LoadGridLayout(dataGridViewBio);
            PanelCallBack.LoadGridLayout(dataGridViewRing);
            PanelCallBack.LoadGridLayout(dataGridViewGMO);
        }

        public void InitialDisplay()
        {
            InitializeNews();
            InitializeCodex();
            InitializePatrols();

            // callback to see if history is ready, if it does, do the spansh request on the current system

            if (DLLCallBack.RequestHistory(1, false, out JournalEntry je) == true)
            {
                CanonnUtil.UserName = je.cmdrname;
                UpdateSystemBar("Loading " + CanonnUtil.UserName);
                DLLCallBack.RequestSpanshDump(RequestTag.OnStart, this, "", 0, true, false, null);
            }
        }

        void IEDDPanelExtension.CursorChanged(JournalEntry je)
        {
        }

        public void Closing()
        {
            dataHandler.Closing();
        }

        public bool AllowClose()
        {
            return true;
        }

        public string HelpKeyOrAddress()
        {
            return LinkUtil.EDDCanonnGitHub;
        }

        public void ControlTextVisibleChange(bool on)
        {
        }

        #endregion

        #region EDD Event Interface

        public void HistoryChange(int count, string commander, bool beta, bool legacy)
        {
            CanonnUtil.UserName = commander;
            UpdateSystemBar("Loading " + CanonnUtil.UserName);
            DLLCallBack.RequestSpanshDump(RequestTag.OnStart, this, "", 0, true, false, null);
        }

        //If false, jornals are ignored. Only released after the 'OnStart' data result.
        private bool _journalLock = false;
        //If false, events are held back.
        private bool _eventLock = false;
        public void NewUnfilteredJournal(JournalEntry je)
        {
            if (!_journalLock)
                return;

            dataHandler.StartTaskAsync( $"NewUnfilteredJournalEntry {je.name} in {je.systemname}", 
                (token) =>
                {
                    JObject o = je.json.JSONParseObject();
                    string eventId = je.eventid;

                    if (eventId.Equals("FSDJump") || eventId.Equals("Location"))
                    {
                        SafeBeginInvoke("NewUnfilterdJournalEntry-RequestSpansh", () =>
                            {
                                _eventLock = false; // As long as we make a callback, we hold back the events (canonn events excluded).
                                ResetSystemData();
                                DLLCallBack.RequestSpanshDump(o, this, je.systemname, je.systemaddress, true, false, null);
                            });

                        // The callback may take some time. That's why we give the user some feedback in an early stage.
                        SafeBeginInvoke("NewUnfilterdJournalEntry-2",() =>
                        {
                            labelSystem.Text = je.systemname;
                            labelBodyCount.Text = "Fetch...";
                        });

                        return;
                    }

                    while (!_eventLock) // Wait until a 'DataResult' has been completed.
                    {
                        token.ThrowIfCancellationRequested();
                        Task.Delay(250, token).Wait();
                    }

                    ProcessEvent(je);
                }
            );
        }

        public void NewFilteredJournal(JournalEntry je)
        {
        }

        public void NewUIEvent(string jsonui)
        {
        }

        public void NewTarget(Tuple<string, double, double, double> target)
        {
        }

        #endregion

        #region EDD Panel Interface Other callbacks

        public void ThemeChanged(string themeasjson)
        {
            JObject theme = JObject.Parse(themeasjson);
            Theme thm = Theme.FromJSON(theme);
            thm.ApplyStd(this);
        }

        public void ScreenShotCaptured(string file, Size s)
        {
        }

        #endregion


        #region UC interaction with CanonnEDDClass for DLL

        public enum RequestTag
        {
            OnStart,
            ReFetch
        };


        // callback from EDD with data.. Passed by CannonEDDClass back to us
        public void DataResultCallBackFromDLLRequest(object requestTag, string data)
        {
            if (requestTag == null || data == null)
                return; //No tag or data, nothing to process.

            JObject o = data.JSONParse().Object();
            if (!(requestTag is RequestTag || requestTag is JObject))
                return; //Invalid tag format.

            //System.Diagnostics.Debug.WriteLine(Environment.NewLine + "=== DataResult Back from EDD ===" + Environment.NewLine + o.ToString(true, "  ") ?? "none" + Environment.NewLine);

            dataHandler.StartTaskAsync("Data Result from EDDCallback", (token) =>
                {
                    if (requestTag is RequestTag rt)
                    {
                        if (rt.Equals(RequestTag.OnStart) || rt.Equals(RequestTag.ReFetch)) //Triggered by panel creation.
                        {
                            lock (_lockSystemData)
                                ProcessSpanshDump(o);

                            _eventLock = _journalLock = true; //Plugin startup complete.
                            if (systemData == null)
                                lock (_lockSystemData)
                                    systemData = new SystemData();
                        }
                        else if (false)
                        {
                            //...
                        }
                    }
                    else if (requestTag is JObject jb && new[] { "Location", "FSDJump" }.Contains(jb["event"].StrNull()))
                    {
                        lock (_lockSystemData)
                        {
                            ProcessSpanshDump(o);
                            if (systemData == null)
                                ProcessNewSystem(jb);
                        }
                        _eventLock = true; //Process collected events.
                    }

                    UpdateUI(true);
                    UpdatePatrols();
                }
            );
        }


        #endregion

        #region UpdateUI


        // Update due to Data callback from spansh etc request
        // Update due to new system from events

        private void UpdateUI(bool jumped = false) //Updates all UI events. Except for the patrols.
        {
            dataHandler.StartTaskAsync( "UpdateUI",
                (token) =>
                {
                    while (systemData == null) //We have to wait until the system data has been loaded.
                    {
                        token.ThrowIfCancellationRequested(); //We abort here if a cancellation was requested.
                        Task.Delay(250, token).Wait();
                    }

                    SystemData system = DeepCopySystemData();

                    if (system == null) //Ensure system data is valid before updating UI.
                        return;
                    UpdateSystemBarFields(system, jumped);
                    UpdateTabControl(system, jumped);
                    UpdateTabControlAlternateGrids(system);
                }
            );
        }

        #endregion


        #region Notify - list of items by dictionary added to the Data grid in tab control

        private enum NType
        {
            [Description("This system is not yet known to spansh.")]
            systemNotKnown,
            [Description("Spansh data may be incorrect. FSS all bodies.")]
            spanshIncorrect,
            [Description("A GMO is available for this system.")]
            gmoAvailable,
            [Description("D-Scan is required.")]
            dscanRequired
        }
        private Dictionary<NType, DataGridViewRow> notifications;

        private string NTypeDescription(NType type)
        {
            return
                typeof(NType)
                        .GetField(type.ToString())
                        ?.GetCustomAttribute<DescriptionAttribute>()
                        ?.Description;
        }

        // this DGV gets added to Tab Data ..
        private Dictionary<NType, DataGridViewRow> DataGridNotifications
        {
            get
            {
                lock (_lockSystemData)
                {
                    if (notifications == null)
                        notifications = new Dictionary<NType, DataGridViewRow>();
                    return notifications;
                }
            }
        }

        #endregion


        #region UI

        private void dataGridPatrol_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right)
                return;

            DataGridView.HitTestInfo hit = dataGridPatrol.HitTest(e.X, e.Y);
            if (hit.RowIndex < 0 || hit.ColumnIndex < 0)
                return;

            dataGridPatrol.ClearSelection();
            dataGridPatrol.Rows[hit.RowIndex].Cells[hit.ColumnIndex].Selected = true;
        }

        private void extComboBoxPatrolOrRange_IndexChanged(object sender, EventArgs e)
        {
            extComboBoxRange.Enabled = extComboBoxPatrol.Enabled = false;       // need to disable here as updatepatrols can be called in thread
            UpdatePatrols();
        }

        private void buttonNextNews_Click(object sender, EventArgs e)
        {
            NewsIndexChanged(1);
        }

        private void buttonPrevNews_Click(object sender, EventArgs e)
        {
            NewsIndexChanged(-1);
        }

        private void dataGridViewBio_CellMouseDoubleClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            BioCellClick(sender, e);
        }

        private void pictureBoxCanonn_Click(object sender, EventArgs e)
        {
            LinkUtil.OpenUrl(LinkUtil.CanonnWebPage);
        }

        private void linkLabelEDDCanonn_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            LinkUtil.OpenUrl(LinkUtil.EDDCanonnGitHub);
        }

        private void pictureBoxEDD_Click(object sender, EventArgs e)
        {
            LinkUtil.OpenUrl(LinkUtil.EDDGitHub);
        }

        private void labelSystem_Click(object sender, EventArgs e)
        {
            LinkUtil.OpenUrl(LinkUtil.SignalsCanonnTech + systemData?.Name?.Replace(" ", "%20"));
        }

        private void UpdateSystemBarFields(SystemData system, bool jumped)
        {
            if (system == null) //Safety first.
                return;

            SafeBeginInvoke("UpdateSystemBarFields", () =>
            {
                labelSystem.Text = system.Name ?? "none";
                labelCommander.Text = "Cmdr " + CanonnUtil.UserName;
                labelBodyCount.Text = "Body Count: " + system.CountBodysFilteredByNodeType(new string[] { "Planet", "Star" }) + " / " + (system.BodyCount == -1 ? "?" : system.BodyCount.ToString());
            });
        }

        private void UpdateSystemBar(string arg)
        {
            SafeBeginInvoke("Update System Bar", () =>
            {
                labelSystem.Text = "Unknown";
                labelCommander.Text = arg;
            });
        }
        #endregion

        #region Invokers

        private void SafeBeginInvoke(string name, Action action)
        {
            //System.Diagnostics.Debug.WriteLine($"EDDCannon SafeBeginInvoke {name}");

            if (this.IsHandleCreated && !this.IsDisposed)
            {
                BeginInvoke(new Action(() =>
                {
                    try
                    {
                        System.Diagnostics.Debug.WriteLine($"EDDCannon SafeBeginInvoke start perform in thread {name}");
                        action();
                        System.Diagnostics.Debug.WriteLine($"EDDCannon SafeBeginInvoke end perform in thread {name}");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Trace.WriteLine($"EDDCanonn UI update exception failed in invoked action {name} : {ex}");
                    }
                }));
            }
            else
                System.Diagnostics.Trace.WriteLine($"EDDCannon SafeBeginInvoke {name} FAILED due to {this.IsHandleCreated} and {this.IsDisposed}");

        }

        private void SafeInvoke(string name, Action action)
        {
            if (this.IsHandleCreated && !this.IsDisposed)
            {
                try
                {
                    Invoke(new Action(() =>
                    {
                        try
                        {
                            action();
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Trace.WriteLine($"EDDCanonn UI update exception failed in invoked action {name} : {ex}");
                        }
                    }));
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.WriteLine($"EDDCanonn UI update failed in SafeInvoke: {ex}");
                }
            }
            else
                System.Diagnostics.Trace.WriteLine($"EDDCannon SafeInvoke {name} FAILED due to {this.IsHandleCreated} and {this.IsDisposed}");
        }

        #endregion


    }
}
