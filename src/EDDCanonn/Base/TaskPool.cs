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
    public class TaskPool
    {
        #region Threading

        // a job which can be cancelled
        public Task StartTaskAsync(string name, Action<CancellationToken> job, Action<Exception> errorCallback = null, Action finalAction = null)
        {
            CancellationToken effectiveToken = cancellationtoken.Token;
            return StartTask(() => job(effectiveToken), name, effectiveToken, finalAction, errorCallback);
        }
        
        // a job which must complete
        public Task StartTaskAsync(string name, Action job, Action<Exception> errorCallback = null, Action finalAction = null)
        {
            CancellationToken effectiveToken = cancellationtoken.Token;
            return StartTask(job, name, effectiveToken, finalAction, errorCallback);
        }

        private Task StartTask(Action job, string name, CancellationToken token, Action finalAction = null, Action<Exception> errorCallback = null)
        {
            lock (tasklist)
            {
                if (_isClosing)
                    return Task.CompletedTask;

                int taskcount = tasklist.Count;

                Task task = Task.Run(() =>
                {
                    try
                    {
                        System.Diagnostics.Debug.WriteLine($"EDDCanonn Task {taskcount}:{name} start");
                        if (token.IsCancellationRequested)
                            return;

                        job.Invoke();
                        System.Diagnostics.Debug.WriteLine($"EDDCanonn Task {taskcount}:{name} end ");
                    }
                    catch (OperationCanceledException)
                    {
                        System.Diagnostics.Trace.WriteLine($"EDDCanonn Task {taskcount}:{name} Cancelled ");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Trace.WriteLine($"EDDCanonn Task {taskcount}:{name} Exception {ex}");
                        errorCallback?.Invoke(ex);
                    }
                }, token);

                task.ContinueWith(t =>
                {
                    try
                    {
                        if (finalAction != null)
                        {
                            System.Diagnostics.Debug.WriteLine($"EDDCanonn Task {taskcount}:{name} Final action");
                            finalAction.Invoke();
                            System.Diagnostics.Debug.WriteLine($"EDDCanonn Task {taskcount}:{name} Final action complete");
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Trace.WriteLine($"EDDCanonn Task {taskcount}:{name} Final Exception {ex}");
                    }

                    lock (tasklist)
                    {
                        tasklist.Remove(t);
                        System.Diagnostics.Debug.WriteLine($"EDDCanonn Task {taskcount}:{name} Remove from list {tasklist.Count}");
                    }
                }, TaskContinuationOptions.ExecuteSynchronously);

                tasklist.Add(task);
                System.Diagnostics.Debug.WriteLine($"EDDCanonn Task {taskcount}:{name} Add to list now {tasklist.Count}");

                return task;
            }
        }


        public void Closing()
        {
            lock (tasklist)
            {
                _isClosing = true;
                System.Diagnostics.Trace.WriteLine("EDDCannon Task request cancel all tasks");
                cancellationtoken.Cancel();
            }

            try
            {
                Task.WaitAll(tasklist.Where(t => !t.IsCanceled && !t.IsCompleted).ToArray(), 5000);
            }
            catch (AggregateException ex)
            {
                foreach (Exception inner in ex.InnerExceptions)
                {
                    if (inner is TaskCanceledException)
                        System.Diagnostics.Debug.WriteLine($"EDDCanonn Task was cancelled");
                    else
                        System.Diagnostics.Trace.WriteLine($"EDDCanonn Task Error in closing {inner.Message}");
                }
            }
            System.Diagnostics.Trace.WriteLine("EDDCannon Task closed all tasks");
        }
        #endregion

        private bool _isClosing = false;
        private readonly List<Task> tasklist = new List<Task>();
        private CancellationTokenSource cancellationtoken = new CancellationTokenSource();

    }
}
