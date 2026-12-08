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
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace EDDCanonnPanel.Base
{
    public static class WebRequests
    {
        #region Networking 

        // Performs a GET request to the specified endpoint
        static public (bool success, string response) PerformGetRequest(string fullUrl)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"EDDCanonn Request Get {fullUrl}");

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(fullUrl);
                request.Method = "GET";
                request.Accept = "application/json";
                request.UserAgent = "EDDCanonnClientV" + CanonnUtil.V.ToString();
                request.Timeout = 20000;

                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    if (response.StatusCode != HttpStatusCode.OK)
                    {
                        string error = $"EDDCanonn GET request failed. Status: {response.StatusCode}";
                        System.Diagnostics.Debug.WriteLine($"EDDCanonn Task get {error}");
                        return (false, null);
                    }

                    using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    {
                        var res = (true, reader.ReadToEnd());
                        System.Diagnostics.Debug.WriteLine($"EDDCanonn Request Get Complete {fullUrl}");
                        return res;
                    }
                }
            }
            catch (WebException ex) when (ex.Response is HttpWebResponse httpResponse)
            {
                string error = $"EDDCanonn GET request failed. Status: {httpResponse.StatusCode}, Error: {ex}";
                System.Diagnostics.Debug.WriteLine($"EDDCanonn Task get {error}");
                return (false, null);
            }
            catch (Exception ex)
            {
                string error = $"EDDCanonn Error performing GET request: {ex}";
                System.Diagnostics.Debug.WriteLine($"EDDCanonn Task get {error}");
                return (false, null);
            }
        }

        // Performs a POST request to the specified endpoint with JSON data
        static public (bool success, string response) PerformPostRequest(string fullUrl, string postData, string contentType)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"EDDCanonn Request Post {fullUrl}");

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(fullUrl);
                request.Method = "POST";
                request.ContentType = contentType;
                request.ContentLength = Encoding.UTF8.GetByteCount(postData);
                request.UserAgent = "EDDCanonnClientV" + CanonnUtil.V.ToString();
                request.Timeout = 20000;

                using (StreamWriter writer = new StreamWriter(request.GetRequestStream()))
                {
                    writer.Write(postData);
                }

                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    if (response.StatusCode != HttpStatusCode.OK && response.StatusCode != HttpStatusCode.Created)
                    {
                        string error = $"EDDCanonn POST request failed. Status: {response.StatusCode}";
                        System.Diagnostics.Debug.WriteLine($"EDDCanonn Task Post {error}");
                        return (false, null);
                    }

                    using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    {
                        var res = (true, reader.ReadToEnd());
                        System.Diagnostics.Debug.WriteLine($"EDDCanonn Request Post Complete {fullUrl}");
                        return res;
                    }
                }
            }
            catch (WebException ex) when (ex.Response is HttpWebResponse httpResponse)
            {
                string error = $"EDDCanonn POST request failed. Status: {httpResponse.StatusCode}, Error: {ex}";
                System.Diagnostics.Debug.WriteLine($"EDDCanonn Task Post {error}");
                return (false, null);
            }
            catch (Exception ex)
            {
                string error = $"EDDCanonn Error performing POST request: {ex}";
                System.Diagnostics.Debug.WriteLine($"EDDCanonn Task Post {error}");
                return (false, null);
            }
        }
        #endregion
    }
}
