using EDDCanonnPanel.Base;
using EDDCanonnPanel.Utility;
using KdTree;
using KdTree.Math;
using QuickJSON;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace EDDCanonnPanel
{
    partial class EDDCanonnUserControl 
    {
        private Patrols patrols;
        private void InitializePatrols()
        {
            System.Diagnostics.Debug.Assert(Application.MessageLoop);

            extComboBoxRange.Enabled = extComboBoxPatrol.Enabled = false;
            extComboBoxPatrol.Items.Add("All"); //The 'all' KdTree-Dictionary has already been set in “Patrols.cs”.

            patrols = new Patrols();

            extComboBoxRange.Items.AddRange(DataUtil.PatrolRanges.Select(x => x.ToString() + " LY").ToArray());

            ConcurrentBag<Task> tasks = new ConcurrentBag<Task>(); //We have to make sure that all workers are finished before we update the patrols.

            //Start a 'head worker' to avoid blocking the UI thread.
            dataHandler.StartTaskAsync("InitializePatrol -> HeadThread",
                (token) =>
                {
                    //Fetch information about available patrols.
                    List<Dictionary<string, string>> records = DataUtil.ParseTsv(WebRequests.PerformGetRequest(LinkUtil.PatrolUrl).response);
                    foreach (Dictionary<string, string> record in records)
                    {
                        token.ThrowIfCancellationRequested(); //We abort here if a cancellation was requested.
                        try
                        {
                            string description = record.TryGetValue("Description", out string descriptionValue)
                            ? descriptionValue : "uncategorized";
                            bool enabled = record.TryGetValue("Enabled", out string enabledValue)
                            && enabledValue == "Y";
                            string type = record.TryGetValue("Type", out string typeValue)
                            ? typeValue : string.Empty;
                            string url = record.TryGetValue("Url", out string urlValue)
                            ? urlValue : string.Empty;

                            if (!enabled)
                                continue;
                            if (description.Equals("Landscape Signals"))
                                continue;

                            if (type.Equals("tsv")) //Worker for tsv files.
                            {
                                // comment below out to make it easier to debug sequentially: CreateFromTSV(url, description, new CancellationToken());
                                tasks.Add(dataHandler.StartTaskAsync($"InitializePatrol -> TSV SubThread: {description}",
                                    (subToken) =>
                                    {
                                        CreatePatrolFromTSV(url, description, subToken);
                                    },
                                    ex =>
                                    {
                                        string error = $"EDDCanonn Error Initialize Patrols -> {description}: {ex}";
                                        System.Diagnostics.Debug.WriteLine(error);
                                    }
                                    ));
                            }
                            else if (type.Equals("json")) //Worker for json files.
                            {
                                tasks.Add(dataHandler.StartTaskAsync($"InitializePatrol -> JSON SubThread: {description}",
                                    (subToken) =>
                                    {
                                        CreatePatrolFromJson(url, description, subToken);
                                    },
                                    ex =>
                                    {
                                        string error = $"EDDCanonn Error Initialize Patrols -> {description}: {ex}";
                                        System.Diagnostics.Debug.WriteLine(error);
                                    }
                                ));
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"EDDCanonn Error processing record category: {ex}");
                        }
                    }
                },
                null,
                new Action( () =>   //We are still in the 'HeadThread' here. We forward this action as 'ContinueWith' -> ExecuteSynchronously.
                {
                    Task.WaitAll(tasks.ToArray()); //The 'HeadThread' must wait until its workers are all finished.
                    SafeBeginInvoke("Patrol-EnableUI", () =>
                    {
                        extComboBoxPatrol.Enabled = extComboBoxRange.Enabled = true;
                        extComboBoxPatrol.SelectedIndex = 0;
                        extComboBoxRange.SelectedIndex = 2;
                    });
                })
            );
        }


        private void CreatePatrolFromTSV(string url, string category, CancellationToken token)
        {
            try
            {
                //Initialize a 3D KdTree for patrol locations.
                KdTree<double, Patrol> kdT = new KdTree<double, Patrol>(3, new DoubleMath(), AddDuplicateBehavior.Update);

                //Fetch TSV data and parse it into a list of dictionaries.
                List<Dictionary<string, string>> records = DataUtil.ParseTsv(WebRequests.PerformGetRequest(url).response);

                foreach (Dictionary<string, string> record in records)
                {
                    token.ThrowIfCancellationRequested(); //We abort here if a cancellation was requested.

                    try
                    {
                        string patrolType = record.TryGetValue("Patrol", out string patrolValue) ? patrolValue :
                            record.TryGetValue("Type", out string typeValue) ? typeValue : string.Empty;

                        string system = record.TryGetValue("System", out string systemValue) ? systemValue : string.Empty;

                        if (system.HasChars() && patrolType.HasChars())
                        {
                            double x = record.TryGetValue("X", out string xstr) ? Convert.ToDouble(xstr, CultureInfo.InvariantCulture) : DataUtil.PositionFallback;
                            double y = record.TryGetValue("Y", out string ystr) ? Convert.ToDouble(ystr, CultureInfo.InvariantCulture) : DataUtil.PositionFallback;
                            double z = record.TryGetValue("Z", out string zstr) ? Convert.ToDouble(zstr, CultureInfo.InvariantCulture) : DataUtil.PositionFallback;

                            string instructions = record.TryGetValue("Instructions", out string instructionsValue) ? instructionsValue : "none";
                            string urlp = record.TryGetValue("Url", out string urlValue) ? urlValue : string.Empty;

                            //Construct a new Patrol object and insert it into the KdTree.
                            Patrol patrol = new Patrol(patrolType, category, system, x, y, z, instructions, urlp);
                            kdT.Add(new double[] { patrol.x, patrol.y, patrol.z }, patrol);
                        }
                        else
                        {
                            string error = $"EDDCanonn Error in record downloaded from {url} missing data";
                            System.Diagnostics.Debug.WriteLine(error);
                        }

                    }
                    catch (Exception ex)
                    {
                        string error = $"EDDCanonn Error processing record: {ex}";
                        System.Diagnostics.Debug.WriteLine(error);
                    }
                }

                //Store the completed KdTree in the patrols dictionary.
                patrols.Add(category, kdT);

                //Update the UI with the new category entry.
                SafeBeginInvoke("Patrol-Add TSV category", () =>
                {
                    extComboBoxPatrol.Items.Add(category);
                });

            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EDDCanonn Error in CreateFromTSV for category {category}: {ex}");
            }
        }

        private void CreatePatrolFromJson(string url, string category, CancellationToken token)
        {
            try
            {
                //Initialize a 3D KdTree for patrol locations.
                KdTree<double, Patrol> kdT = new KdTree<double, Patrol>(3, new DoubleMath(), AddDuplicateBehavior.Update);
                JArray jsonRecords = WebRequests.PerformGetRequest(url).response.JSONParse().Array();
                if (jsonRecords == null || jsonRecords.Count == 0)
                    return;

                foreach (JObject record in jsonRecords)
                {
                    token.ThrowIfCancellationRequested();//We abort here if a cancellation was requested.
                    try
                    {
                        if (record == null || record.Count == 0)
                            continue;

                        string system = record["system"].Str();

                        double x = record["x"].Double(DataUtil.PositionFallback);
                        double y = record["y"].Double(DataUtil.PositionFallback);
                        double z = record["z"].Double(DataUtil.PositionFallback);

                        string instructions = record["instructions"].Str("none");
                        string urlp = record["url"].Str();

                        //Construct a new Patrol object and insert it into the KdTree.
                        Patrol patrol = new Patrol(category, system, x, y, z, instructions, urlp);
                        kdT.Add(new double[] { patrol.x, patrol.y, patrol.z }, patrol);
                    }
                    catch (Exception ex)
                    {
                        string error = $"EDDCanonn Error processing JSON record: {ex}";
                        System.Diagnostics.Debug.WriteLine(error);
                    }
                }
                //Store the completed KdTree in the patrols dictionary.
                patrols.Add(category, kdT);

                //Update the UI with the new category entry.
                SafeBeginInvoke("Patrol-Add JSON category", () =>
                {
                    extComboBoxPatrol.Items.Add(category);
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EDDCanonn Error in CreateFromJson for category {category}: {ex}");
            }
        }

        private readonly object patrolLock = new object();

        // may be in thread.

        private void UpdatePatrols()
        {
            dataHandler.StartTaskAsync("UpdatePatrols",
                (token) =>
                {
                    while (systemData == null) // We have to wait until the system data has been loaded.
                    {
                        token.ThrowIfCancellationRequested();
                        Task.Delay(250, token).Wait();
                    }

                    lock (patrolLock)
                    {
                        string type = "";
                        double range = 0.0;
                        SystemData system = DeepCopySystemData();

                        SafeInvoke("UpdatePatrols-getuistate", () =>
                        {
                            type = extComboBoxPatrol.SelectedItem?.ToString() ?? "";
                            range = extComboBoxRange.HasChildren && DataUtil.PatrolRanges.Length > 0
                                ? (extComboBoxRange.SelectedIndex >= 0 && extComboBoxRange.SelectedIndex < DataUtil.PatrolRanges.Length
                                    ? DataUtil.PatrolRanges[extComboBoxRange.SelectedIndex]
                                    : DataUtil.PatrolRanges[0])
                                : -1;
                        });

                        if (string.IsNullOrEmpty(type) || range == -1)
                            return;

                        List<(string category, Patrol patrol, double distance)> patrolList = patrols.FindPatrolsInRange(type, system.X, system.Y, system.Z, range);

                        List<DataGridViewRow> result = new List<DataGridViewRow>();
                        foreach (var (category, patrol, distance) in patrolList)
                            result.Add(CanonnUtil.CreateDataGridViewRow(dataGridPatrol, new object[] { patrol.category, patrol.instructions, distance.ToString(), patrol.system, patrol.url }));

                        SafeBeginInvoke("UpdatePatrols Add Rows", () =>
                        {
                            dataGridPatrol.Rows.Clear();
                            dataGridPatrol.Rows.AddRange(result.ToArray());
                        });
                    }
                },
                null,
                new Action(
                    () => //We are still in the 'UpdatePatrolsThread' here. We forward this action as 'ContinueWith' -> ExecuteSynchronously.
                    {
                        SafeBeginInvoke("FinishUpdatePatrols", () =>
                        {
                            extComboBoxRange.Enabled = extComboBoxPatrol.Enabled = true;
                        });
                    })
            );
        }


        #region UI Patrol


        private void toolstrip_CopySystem_Click(object sender, EventArgs e)
        {
            if (dataGridPatrol.SelectedCells.Count == 0)
                return;

            int rowIndex = dataGridPatrol.SelectedCells[0].RowIndex;
            if (rowIndex < 0 || rowIndex >= dataGridPatrol.Rows.Count)
                return;

            DataGridViewRow selectedRow = dataGridPatrol.Rows[rowIndex];
            if (dataGridPatrol.Columns["SysName"] == null || selectedRow.Cells["SysName"] == null)
                return;

            object cellValue = selectedRow.Cells["SysName"].Value;
            if (cellValue == null)
                return;

            try
            {
                Clipboard.SetText(cellValue.ToString());
            }
            catch (Exception ex)
            {
                string error = $"EDDCanonn Clipboard error:: {ex}";
                System.Diagnostics.Debug.WriteLine(error);
            }
        }


        private void toolstrip_OpenURL_Click(object sender, EventArgs e)
        {
            if (dataGridPatrol.SelectedCells.Count == 0)
                return;

            int rowIndex = dataGridPatrol.SelectedCells[0].RowIndex;
            if (rowIndex < 0 || rowIndex >= dataGridPatrol.Rows.Count)
                return;

            DataGridViewRow selectedRow = dataGridPatrol.Rows[rowIndex];
            if (dataGridPatrol.Columns["PatrolUrl"] == null || selectedRow.Cells["PatrolUrl"] == null)
                return;

            object cellValue = selectedRow.Cells["PatrolUrl"].Value;
            if (cellValue == null)
                return;

            LinkUtil.OpenUrl(cellValue.ToString());
        }

        #endregion


    }
}
