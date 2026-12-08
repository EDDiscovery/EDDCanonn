using EDDCanonnPanel.Utility;
using QuickJSON;
using System;
using System.Net;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace EDDCanonnPanel
{
    partial class EDDCanonnUserControl 
    {
        private JArray News;
        private int NewsIndex = 0;

        private void InitializeNews()
        {
            System.Diagnostics.Debug.Assert(Application.MessageLoop);
            tableLayoutNews.Enabled = false;

            dataHandler.StartTaskAsync("InitialiseNews", () =>
                {
                    News = Base.WebRequests.PerformGetRequest(LinkUtil.CanonnNews).response.JSONParseArray();
                    System.Diagnostics.Trace.WriteLine($"EDDCanonn News Loaded");
                    NewsIndexChanged(0);
                }
            );
        }

        private void NewsIndexChanged(int n)
        {
            SafeBeginInvoke($"NewsIndexChanged {n}", () =>
            {
                if (News == null)
                {
                    System.Diagnostics.Debug.WriteLine($"EDDCanonn News No data");
                    textBoxNews.Text = "No News Service";
                    tableLayoutNews.Enabled = false;
                    return;
                }
                else if (News.Count < 1)
                {
                    System.Diagnostics.Debug.WriteLine($"EDDCanonn News No entries");
                    textBoxNews.Text = "No News";
                    tableLayoutNews.Enabled = false;
                    return;
                }

                if (n == 1 && NewsIndex + n >= News.Count)
                    NewsIndex = 0;
                else if (n == -1 && NewsIndex + n < 0)
                    NewsIndex = News.Count - 1;
                else
                    NewsIndex += n;

                textBoxNews.Clear();

                string decoded = News[NewsIndex]?["excerpt"]?["rendered"].Str("none");

                try
                {
                    decoded = Regex.Replace(WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Unescape(decoded)), "<.*?>", "");
                }
                catch (Exception ex)
                {
                    string error = $"EDDCanonn Error processing news text: {ex}";
                    System.Diagnostics.Debug.WriteLine(error);
                }

                textBoxNews.AppendText(decoded);
                labelNewsIndex.Text = "Page: " + (NewsIndex + 1);
                tableLayoutNews.Enabled = true;
            });
        }

        private void textBoxNews_Click(object sender, EventArgs e)
        {
            if (News != null && News.Count > 0)
                LinkUtil.OpenUrl(News[NewsIndex]?["link"].StrNull() ?? LinkUtil.CanonnWebPage);
        }

    }
}
