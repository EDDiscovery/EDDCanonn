using EliteDangerousCore.DLL;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using TestHarness.Properties;

namespace CHash
{
    public partial class TestHarness : Form
    {
        EDDDLLManager DLLManager = new EDDDLLManager();
        string csharpappdata = @"..\..\..\EDDCanonn\bin\debug";

        string csconfig = "csdef";
        string winconfig = "winconfig";

        public TestHarness()
        {
            InitializeComponent();

            EDDDLLAssemblyFinder.AssemblyFindPaths.Add(csharpappdata);
            AppDomain.CurrentDomain.AssemblyResolve += EDDDLLAssemblyFinder.AssemblyResolve;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            buttonStart_Click(null, null);
         //   ButtonEDDCannon_Click(null, null);
        }

        private void Log(string l)
        {
            richTextBox1.AppendText(l + Environment.NewLine);
            richTextBox1.Select(richTextBox1.Text.Length, 1);
            richTextBox1.ScrollToCaret();
        }

    
        private void buttonStart_Click(object sender, EventArgs e)
        {
            if (DLLManager.Count == 0)
            {
                callbacks.ver = 3;
                callbacks.RequestHistory = DLLRequestHistory;
                callbacks.AddPanel = DLLAddPanel;
                callbacks.RequestSpanshDump = DLLRequestSpanshDump;
                callbacks.GetGMOs = DLLGetGMOs;

                string[] options = new string[] { EDDDLLInterfaces.EDDDLLIF.FLAG_HOSTNAME + "EDDiscovery",
                                              EDDDLLInterfaces.EDDDLLIF.FLAG_JOURNALVERSION + EDDDLLInterfaces.EDDDLLIF.JournalVersion,
                                              EDDDLLInterfaces.EDDDLLIF.FLAG_CALLBACKVERSION + EDDDLLInterfaces.EDDDLLIF.DLLCallBackVersion,
                                            };

                string eddcannonpath = Path.GetFullPath(Path.Combine(csharpappdata, "EDDCanonnPanel.dll"));

                DLLManager.SetDLLPermission(eddcannonpath, true);

                var r2 = DLLManager.Load(new string[] { csharpappdata }, new bool[] { false }, "20.0.0.99", options, callbacks, (name) => csconfig, (name, set) => { csconfig = set; });
                Log("CSDLL Loaded: " + r2.Item1);
                Log("CSDLL Failed: " + r2.Item2);
                Log("CSDLL Not Allowed: " + r2.Item3);

                buttonStart.Enabled = false;
            }
            else
                Log("Already loaded");
        }

        private void buttonStop_Click(object sender, EventArgs e)
        {
            DLLManager.UnLoad();
            Log("DLL UnLoad");
        }

        private void buttonRefresh_Click(object sender, EventArgs e)
        {
            EDDDLLInterfaces.EDDDLLIF.JournalEntry nje = MakeJE("Buddy", "Muang", 4481966019282, @"{""timestamp"":""2026-10-25T16:06:18Z"",""event"":""Friends"",""Status"":""Online"",""Name"":""Steve Greenwood""}");
            DLLManager.Refresh(nje.cmdrname, nje);
            Log("Refresh");
            panel?.HistoryChange(nje.indexno, nje.cmdrname, false, false);
        }

        private void buttonNewCommander_Click(object sender, EventArgs e)
        {
            EDDDLLInterfaces.EDDDLLIF.JournalEntry nje = MakeJE("Freddy", "Muang", 4481966019282, @"{""timestamp"":""2026-10-25T16:06:18Z"",""event"":""Friends"",""Status"":""Online"",""Name"":""Steve Greenwood""}");
            DLLManager.Refresh(nje.cmdrname, nje);
            Log("Refresh History New Commander ");
            panel?.HistoryChange(nje.indexno, nje.cmdrname, false, false);
        }

        private void buttonNewSystemMuang_Click(object sender, EventArgs e)
        {
            EDDDLLInterfaces.EDDDLLIF.JournalEntry nje = MakeJE("Buddy","Muang", 4481966019282,
            @"{""timestamp"":""2026-10-25T16:29:05Z"",""event"":""FSDJump"",""Taxi"":false,""Multicrew"":false,""StarSystem"":""Muang"",""SystemAddress"":4481966019282,
""StarPos"":[17.03125,-172.78125,-3.46875],""SystemAllegiance"":""Independent"",""SystemEconomy"":""$economy_Extraction;"",""SystemEconomy_Localised"":""Extraction"",
""SystemSecondEconomy"":""$economy_Industrial;"",""SystemSecondEconomy_Localised"":""Industrial"",""SystemGovernment"":""$government_Cooperative;"",
""SystemGovernment_Localised"":""Cooperative"",""SystemSecurity"":""$SYSTEM_SECURITY_high;"",""SystemSecurity_Localised"":""High Security"",""Population"":6260419,
""Body"":""Muang"",""BodyID"":0,""BodyType"":""Star"",""ControllingPower"":""Archon Delaine"",""Powers"":[""A. Lavigny-Duval"",""Archon Delaine"",""Denton Patreus""]
,""PowerplayState"":""Stronghold"",""PowerplayStateControlProgress"":0.264243,""PowerplayStateReinforcement"":1027,""PowerplayStateUndermining"":8784,
""JumpDist"":6.361,""FuelUsed"":0.317055,""FuelLevel"":62.602943,""Factions"":[{""Name"":""New Muang Defence Force"",""FactionState"":""None"",""Government"":""Dictatorship"",
""Influence"":0.067202,""Allegiance"":""Empire"",""Happiness"":""$Faction_HappinessBand2;"",""Happiness_Localised"":""Happy"",""MyReputation"":6.0792}
,{""Name"":""Muang Blue Creative Corporation"",""FactionState"":""None"",""Government"":""Corporate"",""Influence"":0.070211,""Allegiance"":""Empire"",
""Happiness"":""$Faction_HappinessBand2;"",""Happiness_Localised"":""Happy"",""MyReputation"":0.0},{""Name"":""Muang Constitution Party"",""FactionState"":""None"",
""Government"":""Dictatorship"",""Influence"":0.053159,""Allegiance"":""Independent"",""Happiness"":""$Faction_HappinessBand2;"",""Happiness_Localised"":""Happy"",
""MyReputation"":0.0},{""Name"":""Amsitia Holdings"",""FactionState"":""War"",""Government"":""Corporate"",""Influence"":0.135406,""Allegiance"":""Empire"",
""Happiness"":""$Faction_HappinessBand2;"",""Happiness_Localised"":""Happy"",""MyReputation"":0.0},{""Name"":""Independent Muang Progressive Party"",
""FactionState"":""None"",""Government"":""Democracy"",""Influence"":0.038114,""Allegiance"":""Independent"",""Happiness"":""$Faction_HappinessBand2;"",
""Happiness_Localised"":""Happy"",""MyReputation"":0.0},{""Name"":""The Winged Hussars"",""FactionState"":""Expansion"",""Government"":""Cooperative"",
""Influence"":0.625878,""Allegiance"":""Independent"",""Happiness"":""$Faction_HappinessBand2;"",""Happiness_Localised"":""Happy"",""MyReputation"":0.0,
""ActiveStates"":[{""State"":""Boom""},{""State"":""CivilLiberty""},{""State"":""Expansion""}]},{""Name"":""Muang Gold Posse"",""FactionState"":""None"",""Government"":""Anarchy"",
""Influence"":0.01003,""Allegiance"":""Independent"",""Happiness"":""$Faction_HappinessBand2;"",""Happiness_Localised"":""Happy"",""MyReputation"":0.0}
],""SystemFaction"":{""Name"":""The Winged Hussars"",""FactionState"":""Expansion""}}");

            SendJournal(nje);
        }


        private void buttonNewSystemSol_Click(object sender, EventArgs e)
        {
            EDDDLLInterfaces.EDDDLLIF.JournalEntry nje = MakeJE("Buddy", "Sol", 10477373803,
            @"{""timestamp"":""2024-12-05T14:51:05Z"",""event"":""FSDJump"",""Taxi"":false,""Multicrew"":false,""StarSystem"":""Sol"",""SystemAddress"":10477373803,""StarPos"":
[0.0,0.0,0.0],""SystemAllegiance"":""Federation"",""SystemEconomy"":""$economy_Service;"",""SystemEconomy_Localised"":""Service"",""SystemSecondEconomy"":""$economy_Refinery;"",
""SystemSecondEconomy_Localised"":""Refinery"",""SystemGovernment"":""$government_Democracy;"",""SystemGovernment_Localised"":""Democracy"",""SystemSecurity"":""$SYSTEM_SECURITY_high;"",
""SystemSecurity_Localised"":""High Security"",""Population"":19675804719,""Body"":""Sol"",""BodyID"":0,""BodyType"":""Star"",""ThargoidWar"":{""CurrentState"":""Thargoid_Stronghold"",
""NextStateSuccess"":"""",""NextStateFailure"":"""",""SuccessStateReached"":false,""WarProgress"":5E-06,""RemainingPorts"":0,""EstimatedRemainingTime"":""0 Days""}
,""JumpDist"":4.377,""FuelUsed"":0.0284,""FuelLevel"":29.362753,""Factions"":[{""Name"":""Federal Congress"",""FactionState"":""None"",""Government"":""Democracy"",
""Influence"":0.174651,""Allegiance"":""Federation"",""Happiness"":""$Faction_HappinessBand3;"",""Happiness_Localised"":""Content"",""MyReputation"":0.0}
,{""Name"":""Sol Workers' Party"",""FactionState"":""None"",""Government"":""Democracy"",""Influence"":0.309381,""Allegiance"":""Federation"",""Happiness"":""$Faction_HappinessBand3;"",
""Happiness_Localised"":""Content"",""MyReputation"":0.0},{""Name"":""Sol Constitution Party"",""FactionState"":""None"",""Government"":""Democracy"",""Influence"":0.103792,
""Allegiance"":""Federation"",""Happiness"":""$Faction_HappinessBand3;"",""Happiness_Localised"":""Content"",""MyReputation"":90.756699},{""Name"":""Mother Gaia"",
""FactionState"":""None"",""Government"":""Democracy"",""Influence"":0.299401,""Allegiance"":""Federation"",""Happiness"":""$Faction_HappinessBand3;"",
""Happiness_Localised"":""Content"",""MyReputation"":92.945297},{""Name"":""Sol Nationalists"",""FactionState"":""None"",""Government"":""Democracy"",""Influence"":0.102794,
""Allegiance"":""Federation"",""Happiness"":""$Faction_HappinessBand3;"",""Happiness_Localised"":""Content"",""MyReputation"":0.0},{""Name"":""Aegis Core"",
""FactionState"":""None"",""Government"":""Cooperative"",""Influence"":0.00998,""Allegiance"":""Independent"",""Happiness"":""$Faction_HappinessBand2;"",
""Happiness_Localised"":""Happy"",""MyReputation"":-1.98}],""SystemFaction"":{""Name"":""Mother Gaia""}}");

            SendJournal(nje);

        }


        void SendJournal(EDDDLLInterfaces.EDDDLLIF.JournalEntry nje)
        {
            DLLManager.NewUnfilteredJournalEntry(nje, false);
            DLLManager.NewJournalEntry(nje, false);
            if (panel != null)
            {
                panel.NewUnfilteredJournal(nje);
                panel.NewFilteredJournal(nje);
            }

            Log($"Send Journal Entry at {lastsystemname}");
        }


        private void buttonConfigcs_Click(object sender, EventArgs e)
        {
            Config("CSharpDLL", ref csconfig);
        }
        private void buttonConfigwin_Click(object sender, EventArgs e)
        {
            Config("Win64DLL", ref winconfig);

        }

        private void Config(string s, ref string istr)
        {
            var caller = DLLManager.FindCaller(s);
            if (caller != null)
            {
                if (caller.HasConfig())
                {
                    string res = caller.Config(istr, true);
                    richTextBox1.AppendText("Config ret:" + res + Environment.NewLine);
                    istr = res;
                }
                else
                    richTextBox1.AppendText("No config" + Environment.NewLine);
            }

        }

        private void ButtonEDDCannon_Click(object sender, EventArgs e)
        {
            if (paneltype != null)
            {
                panel = (EDDDLLInterfaces.EDDDLLIF.IEDDPanelExtension)Activator.CreateInstance(paneltype, null);
                Control pp = (Control)panel;
                pp.Dock = DockStyle.Fill;
                panelCanonn.Controls.Add(pp);

                string theme = @"{""Name"":""Elite Verdana Small Skinny Scroll"",""form"":""Black"",""button_back"":""#404040"",""button_back2"":""#262626"",""ButtonBackGradientDirection"":90.0,
""button_border"":""#606060"",""button_text"":""Orange"",""ImageButtonsHaveBorders"":false,""ImageButtonsHaveBackground"":false,""combobox_back"":""#404040"",
""combobox_back2"":""#262626"",""ComboBoxBackAndDropDownGradientDirection"":90.0,""combobox_border"":""#606060"",""combobox_text"":""Orange"",""combobox_sliderback"":""#202020"",
""combobox_sliderback2"":""#131313"",""ComboBoxDropDownSliderGradientDirection"":90.0,""combobox_scrollarrowback"":""Orange"",""combobox_scrollarrowback2"":""#996300"",
""combobox_scrollbuttonback"":""DarkOrange"",""combobox_scrollbuttonback2"":""#995400"",""ComboBoxDropDownScrollButtonGradientDirection"":90.0,
""combobox_scrollarrow"":""Orange"",""list_back"":""#404040"",""list_back2"":""#262626"",""ListBoxBackGradientDirection"":90.0,""list_border"":""#606060"",
""list_text"":""Orange"",""listbox_sliderback"":""#202020"",""listbox_sliderback2"":""#131313"",""ListBoxSliderGradientDirection"":90.0,""listbox_scrollarrowback"":""DarkOrange"",
""listbox_scrollarrowback2"":""#995400"",""listbox_scrollbuttonback"":""DarkOrange"",""listbox_scrollbuttonback2"":""#995400"",""ListBoxScrollButtonGradientDirection"":90.0,
""listbox_scrollarrow"":""Orange"",""grid_borderback"":""#B07300"",""grid_bordertext"":""Black"",""grid_cellbackground"":""#202020"",""grid_altcellbackground"":""#202020"",
""grid_celltext"":""Orange"",""grid_altcelltext"":""Orange"",""grid_borderlines"":""DarkOrange"",""grid_sliderback"":""#202020"",""grid_sliderback2"":""#131313"",
""GridSliderGradientDirection"":90.0,""grid_scrollarrowback"":""DarkOrange"",""grid_scrollarrowback2"":""#995400"",""grid_scrollbutton"":""DarkOrange"",
""grid_scrollbuttonback2"":""#995400"",""GridScrollButtonGradientDirection"":90.0,""grid_highlightback"":""#0A5A0A"",""grid_scrollarrow"":""Orange"",
""textbox_back"":""#202020"",""textbox_fore"":""Orange"",""textbox_highlight"":""Red"",""textbox_success"":""Green"",""textbox_border"":""#404040"",""textbox_border2"":""#262626"",
""textbox_sliderback"":""#202020"",""textbox_sliderback2"":""#131313"",""TextBlockSliderGradientDirection"":90.0,""textbox_scrollarrowback"":""DarkOrange"",
""textbox_scrollarrowback2"":""#995400"",""textbox_scrollbutton"":""DarkOrange"",""textbox_scrollbuttonback2"":""#995400"",""TextBlockScrollButtonGradientDirection"":90.0,
""textbox_scrollarrow"":""Orange"",""textbox_dropdownback"":""#404040"",""textbox_dropdownback2"":""#404040"",""TextBlockDropDownBackGradientDirection"":90.0,
""checkbox"":""Orange"",""checkbox_back"":""Orange"",""checkbox_back2"":""#996300"",""CheckBoxBackGradientDirection"":225.0,""checkbox_tick"":""#412121"",
""checkbox_buttontick"":""#404040"",""checkbox_buttontick2"":""#262626"",""CheckBoxButtonGradientDirection"":90.0,""checkbox_border"":""#606060"",""CheckBoxTickSize"":0.75,
""GroupBack"":[""Black"",""Black"",""Black"",""Black""],""GroupBoxGradientDirection"":90.0,""group_text"":""Orange"",""group_borderlines"":""#824700"",""group_borderlines2"":""#4E2B00"",
""TabStripBack"":[""Black"",""Black"",""Black"",""Black""],""TabStripGradientDirection"":0.0,""tabstrip_text"":""Orange"",""tabstrip_selected"":""#404040"",
""TabControlBack"":[""Black"",""Black"",""Black"",""Black""],""TabControlBackGradientDirection"":0.0,""tabcontrol_text"":""Orange"",""tabcontrol_buttonback"":""#404040"",
""tabcontrol_buttonback2"":""#262626"",""TabControlTabGradientDirection"":90.0,""tabcontrol_borderlines"":""DarkOrange"",""tabcontrol_borderlines2"":""#995400"",
""tabcontrol_pageback"":""Black"",""menu_back"":""Black"",""menu_fore"":""Orange"",""menu_dropdownfore"":""Yellow"",""menu_dropdownback"":""DarkOrange"",
""toolstrip_back"":""Black"",""toolstrip_border"":""DarkOrange"",""label"":""Orange"",""s_panel"":""Orange"",""Panel1"":[""Black"",""Black"",""Black"",""Black""]
,""Panel2"":[""#202020"",""#4C0000"",""#660000"",""#202020""],""Panel3"":[""#202020"",""#4C3200"",""#664200"",""#202020""],""Panel4"":[""#202020"",""#4C4C00"",
""#666600"",""#202020""],""Panel5"":[""Black"",""Black"",""Black"",""Black""],""Panel6"":[""Black"",""Black"",""Black"",""Black""],""Panel7"":[""Black"",""Black"",
""Black"",""Black""],""Panel8"":[""Black"",""Black"",""Black"",""Black""],""PanelGradientDirection"":[0.0,0.0,0.0,0.0,0.0,0.0,0.0,0.0],""transparentcolorkey"":""Green"",
""chart1"":""Green"",""chart2"":""Red"",""chart3"":""Blue"",""chart4"":""Orange"",""chart5"":""Purple"",""chart6"":""Aqua"",""chart7"":""Violet"",""chart8"":""Brown"",
""windowsframe"":false,""formopacity"":100.0,""fontname"":""Verdana"",""fontsize"":8.0,""FontStyle"":""Regular"",""buttonstyle"":""Gradient"",""textboxborderstyle"":""Colour"",
""SkinnyScrollBars"":true,""SkinnyScrollBarsHaveButtons"":false,""DialogFontScaling"":0.800000011920929,""MouseOverScaling"":1.2999999523162842,
""MouseSelectedScaling"":1.6000000238418579,""DisabledScaling"":0.5}";

                var callbacks = new EDDDLLInterfaces.EDDDLLIF.EDDPanelCallbacks();
                callbacks.ver = 1;
                callbacks.LoadGridLayout += (s,aux) => { };

                panel.Initialise(callbacks, 0, theme, "");
                panel.SetTransparency(false, Color.Black);
                panel.TransparencyModeChanged(false);
                panel.LoadLayout();
                panel.InitialDisplay();

                buttonEDDCanonn.Enabled = false;

            }
        }

        private void TestHarness_FormClosing(object sender, FormClosingEventArgs e)
        {
            panel?.Closing();
        }
    }
}
