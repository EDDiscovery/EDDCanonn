using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CHash
{
    public partial class TestHarness 
    {
        public EDDDLLInterfaces.EDDDLLIF.EDDCallBacks callbacks = new EDDDLLInterfaces.EDDDLLIF.EDDCallBacks();

        public bool DLLRequestHistory(long index, bool isjid, out EDDDLLInterfaces.EDDDLLIF.JournalEntry f)
        {
            EDDDLLInterfaces.EDDDLLIF.JournalEntry nje = MakeJE("Buddy", lastsystemname, lastsystemaddr, @"{""timestamp"":""2026-10-25T16:06:18Z"",""event"":""Friends"",""Status"":""Online"",""Name"":""Steve Greenwood""}");
            nje.indexno = (int)index;
            f = nje;

            if (checkBoxHistoryReady.Checked)
            {

                richTextBox1.Text += "Request history " + index + " " + isjid + Environment.NewLine;
                return true;
            }
            else
            {
                richTextBox1.Text += "Request history " + index + " Not ready" + Environment.NewLine;
                return false;
            }
        }

        Type paneltype = null;
        string panelid = null;
        EDDDLLInterfaces.EDDDLLIF.IEDDPanelExtension panel;

        public void DLLAddPanel(string id, Type paneltype, string wintitle, string refname, string description, System.Drawing.Image img)
        {
            System.Diagnostics.Debug.WriteLine($"DLL wanted to add panel {id} {paneltype} {wintitle} {refname} {description}");
            this.paneltype = paneltype;
            this.panelid = id;
        }


    }
}
