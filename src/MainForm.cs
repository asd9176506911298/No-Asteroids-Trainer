using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace NaTrainer
{
    class Item { public string Id, Text; public override string ToString() { return Text; } }

    // A user-assigned global hotkey. Nothing is bound by default.
    class HotkeySlot
    {
        public int Id; public string Name; public uint Vk, Mods; public FlatButton Btn, Clear; public Action Act;
        public string Label()
        {
            if (Vk == 0) return Strings.S("hk");
            var s = ""; if ((Mods & 2) != 0) s += "Ctrl+"; if ((Mods & 1) != 0) s += "Alt+"; if ((Mods & 4) != 0) s += "Shift+";
            return s + ((Keys)Vk).ToString();
        }
    }

    public class MainForm : Form
    {
        readonly TrainerCore core = new TrainerCore();
        readonly System.Windows.Forms.Timer poll = new System.Windows.Forms.Timer { Interval = 1500 };
        volatile bool busy, closing, wantOxy, wantThr, wantJet, wantCargo, wantSpeed, uiTimeInit, uiToolsLoaded;
        int fails;
        string diagBase = ""; DateTime busySince;
        readonly System.Windows.Forms.Timer beat = new System.Windows.Forms.Timer { Interval = 500 };
        double speedVal = 2.0;
        Label title, statusLbl, dot, info, noteLbl;
        TextBox diag;
        LinkLabel freeLink;
        const string RepoUrl = "https://github.com/asd9176506911298/No-Asteroids-Trainer";
        ComboBox lang, ore, toolSel;
        CardPanel cLive, cMoney, cTime, cUpg, cTools, cStats;
        Label lOxy, lThr, lJet, lCargo, lSpeed, lDay, lClock, lColon, lPower, lRate, lRadius, lReach;
        ToggleSwitch tOxy, tThr, tJet, tCargo, tSpeed;
        NumericUpDown nSpeed, money, oreAmt, nDay, nHour, nMin, sPower, sRate, sRadius, sReach;
        FlatButton bSet, bAdd, bDay, bTime, bSkills, bToolUps, bGear, bGun, bAllTools, bApply, bResetOne, bResetAll, bReload, bDev;
        Label lDev;
        readonly List<FlatButton> toolBtns = new List<FlatButton>();
        readonly List<HotkeySlot> slots = new List<HotkeySlot>();
        HotkeySlot capturing;
        readonly Dictionary<string, double[]> toolVals = new Dictionary<string, double[]>();
        string lastError = ""; bool connected;
        static readonly string[] ToolIds = { "pickaxe", "hammer", "drill", "laser", "plasma", "swarm", "lance", "slicer" };
        static readonly string[] OreKeys = { "iron:6", "nickel:14", "titanium:15", "gold:7", "ice:5", "crystal:8", "plasmite:9", "neutronium:10", "darkMatter:11", "antimatter:12", "strange:16" };

        const int WM_HOTKEY = 0x0312;
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);

        static string CfgPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NaTrainer", "settings.ini"); } }

        public MainForm()
        {
            Strings.Detect();
            var saved = ReadSetting("lang"); if (saved != null && Strings.Known(saved)) Strings.Lang = saved;   // remember the user's choice
            Text = "No Asteroids Trainer"; ClientSize = new Size(900, 772); AutoScroll = true; MinimumSize = Size; MaximizeBox = false;
            FormBorderStyle = FormBorderStyle.FixedSingle; BackColor = Theme.Bg; ForeColor = Theme.Text; Font = new Font("Segoe UI", 9.5f);
            DoubleBuffered = true;

            title = new Label { Text = "No Asteroids Trainer", Font = new Font("Segoe UI Semibold", 15f), AutoSize = true, Location = new Point(18, 14), ForeColor = Theme.Text };
            lang = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170, DropDownWidth = 220, MaxDropDownItems = 16, Location = new Point(716, 18), FlatStyle = FlatStyle.Flat, BackColor = Theme.Card, ForeColor = Theme.Text };
            lang.Items.AddRange(Strings.Names); lang.SelectedIndex = Strings.Idx();
            lang.SelectedIndexChanged += delegate { Strings.Lang = Strings.Codes[lang.SelectedIndex]; ApplyText(); SaveSettings(); };
            dot = new Label { Text = "●", AutoSize = true, Location = new Point(18, 52), ForeColor = Theme.Bad };
            statusLbl = new Label { AutoSize = true, Location = new Point(38, 52), ForeColor = Theme.Muted };
            info = new Label { AutoSize = false, Width = 440, Height = 20, Location = new Point(446, 52), TextAlign = ContentAlignment.MiddleRight, ForeColor = Theme.Muted };

            // ---- left column ----
            cLive = new CardPanel { Location = new Point(14, 84), Size = new Size(420, 232) };
            lOxy = Row(cLive, 40); lThr = Row(cLive, 70); lJet = Row(cLive, 100); lCargo = Row(cLive, 130); lSpeed = Row(cLive, 160);
            tOxy = Toggle(cLive, 40); tThr = Toggle(cLive, 70); tJet = Toggle(cLive, 100); tCargo = Toggle(cLive, 130); tSpeed = Toggle(cLive, 160);
            nSpeed = Num(cLive, 134, 158, 70, 0.1M, 10M, 2M, 2); nSpeed.Increment = 0.25M;
            AddSlot(cLive, 1, "oxygen", 248, 38, delegate { tOxy.Checked = !tOxy.Checked; });
            AddSlot(cLive, 2, "throw", 248, 68, delegate { tThr.Checked = !tThr.Checked; });
            AddSlot(cLive, 5, "jet", 248, 98, delegate { tJet.Checked = !tJet.Checked; });
            AddSlot(cLive, 6, "cargo", 248, 128, delegate { tCargo.Checked = !tCargo.Checked; });
            AddSlot(cLive, 3, "speed", 248, 158, delegate { tSpeed.Checked = !tSpeed.Checked; });
            lDev = Row(cLive, 190);
            AddSlot(cLive, 4, "devtools", 248, 188, delegate { OpenDev(); });
            bDev = new FlatButton { Width = 48, Location = new Point(358, 188), Font = new Font("Segoe UI", 8.5f) }; cLive.Controls.Add(bDev);
            bDev.Click += delegate { OpenDev(); };

            cMoney = new CardPanel { Location = new Point(14, 328), Size = new Size(420, 124) };
            money = Num(cMoney, 14, 40, 190, 0, 1000000000000M, 100000M, 0); money.ThousandsSeparator = true;
            bSet = new FlatButton { Primary = true, Width = 96, Location = new Point(214, 38) }; cMoney.Controls.Add(bSet);
            ore = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(14, 82), Width = 140, FlatStyle = FlatStyle.Flat, BackColor = Theme.Bg, ForeColor = Theme.Text };
            oreAmt = Num(cMoney, 162, 82, 120, 1, 1000000000M, 100M, 0); oreAmt.ThousandsSeparator = true;
            bAdd = new FlatButton { Width = 96, Location = new Point(292, 80) };
            cMoney.Controls.AddRange(new Control[] { ore, bAdd });
            bSet.Click += delegate { Do("setCredits", (double)money.Value); };
            bAdd.Click += delegate { var k = OreKeys[Math.Max(0, ore.SelectedIndex)]; Do("addOre", int.Parse(k.Split(':')[1]), (double)oreAmt.Value); };

            cTime = new CardPanel { Location = new Point(14, 464), Size = new Size(420, 124) };
            lDay = Row(cTime, 40); lClock = Row(cTime, 82); lColon = new Label { Text = ":", AutoSize = true, ForeColor = Theme.Text, BackColor = Theme.Card };
            nDay = Num(cTime, 84, 38, 90, 1, 9999M, 1M, 0);
            bDay = new FlatButton { Width = 120, Location = new Point(184, 36) }; cTime.Controls.Add(bDay);
            nHour = Num(cTime, 84, 80, 56, 0, 23M, 7M, 0); lColon.Location = new Point(144, 84); cTime.Controls.Add(lColon);
            nMin = Num(cTime, 160, 80, 56, 0, 59M, 0M, 0);
            bTime = new FlatButton { Width = 120, Location = new Point(228, 78) }; cTime.Controls.Add(bTime);
            bDay.Click += delegate { Do("setDay", (double)nDay.Value); };
            bTime.Click += delegate { Do("setClock", (double)nHour.Value, (double)nMin.Value); };

            cUpg = new CardPanel { Location = new Point(14, 600), Size = new Size(420, 124) };
            bSkills = Btn(cUpg, 14, 40, TrainerCore.MaxSkills); bToolUps = Btn(cUpg, 218, 40, TrainerCore.MaxToolUps);
            bGear = Btn(cUpg, 14, 80, TrainerCore.MaxGear); bGun = Btn(cUpg, 218, 80, TrainerCore.MaxGun);

            // ---- right column ----
            cTools = new CardPanel { Location = new Point(450, 84), Size = new Size(436, 232) };
            for (int i = 0; i < ToolIds.Length; i++)
            {
                var id = ToolIds[i];
                var b = new FlatButton { Width = 194, Location = new Point(14 + (i % 2) * 214, 40 + (i / 2) * 36), Tag = id };
                b.Click += delegate { Do("unlockTools", (object)new[] { id }); };
                cTools.Controls.Add(b); toolBtns.Add(b);
            }
            bAllTools = new FlatButton { Primary = true, Width = 408, Location = new Point(14, 188) }; cTools.Controls.Add(bAllTools);
            bAllTools.Click += delegate { Do("unlockTools", (object)TrainerCore.AllTools); };

            cStats = new CardPanel { Location = new Point(450, 328), Size = new Size(436, 210) };
            toolSel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(14, 40), Width = 200, FlatStyle = FlatStyle.Flat, BackColor = Theme.Bg, ForeColor = Theme.Text };
            bReload = new FlatButton { Width = 120, Location = new Point(226, 38) };
            lPower = Row(cStats, 86); lRate = new Label { AutoSize = true, ForeColor = Theme.Text, BackColor = Theme.Card, Location = new Point(224, 88) };
            lRadius = Row(cStats, 122); lReach = new Label { AutoSize = true, ForeColor = Theme.Text, BackColor = Theme.Card, Location = new Point(224, 124) };
            sPower = Num(cStats, 84, 82, 110, 0, 1000M, 1M, 2); sRate = Num(cStats, 294, 82, 110, 0, 1000M, 1M, 2);
            sRadius = Num(cStats, 84, 118, 110, 0, 1000M, 1M, 2); sReach = Num(cStats, 294, 118, 110, 0, 1000M, 1M, 2);
            foreach (var n in new[] { sPower, sRate, sRadius, sReach }) n.Increment = 0.1M;
            bApply = new FlatButton { Primary = true, Width = 128, Location = new Point(14, 162) };
            bResetOne = new FlatButton { Width = 132, Location = new Point(150, 162) };
            bResetAll = new FlatButton { Width = 132, Location = new Point(290, 162) };
            cStats.Controls.AddRange(new Control[] { toolSel, bReload, lRate, lReach, bApply, bResetOne, bResetAll });
            toolSel.SelectedIndexChanged += delegate { FillStats(); };
            bReload.Click += delegate { LoadTools(); };
            bApply.Click += delegate
            {
                var it = toolSel.SelectedItem as Item; if (it == null) return;
                var vals = new Dictionary<string, object> { { "power", (double)sPower.Value }, { "rate", (double)sRate.Value }, { "radius", (double)sRadius.Value }, { "reach", (double)sReach.Value } };
                Do("tools.set", () => LoadTools(), it.Id, vals);
            };
            bResetOne.Click += delegate { var it = toolSel.SelectedItem as Item; if (it != null) Do("tools.reset", () => LoadTools(), it.Id); };
            bResetAll.Click += delegate { Do("tools.reset", () => LoadTools()); };

            noteLbl = new Label { Location = new Point(450, 552), Size = new Size(436, 56), ForeColor = Theme.Muted };
            diag = new TextBox { Location = new Point(450, 612), Size = new Size(436, 70), Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Theme.Card, ForeColor = Theme.Muted, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 8.5f) };
            freeLink = new LinkLabel { UseMnemonic = false, AutoSize = true, MaximumSize = new Size(864, 0), Location = new Point(18, 738), ForeColor = Theme.Muted, LinkColor = Theme.Accent, ActiveLinkColor = Color.White, VisitedLinkColor = Theme.Accent, LinkBehavior = LinkBehavior.HoverUnderline };
            freeLink.LinkClicked += delegate { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(RepoUrl) { UseShellExecute = true }); } catch (Exception) { } };
            Controls.AddRange(new Control[] { title, lang, dot, statusLbl, info, cLive, cMoney, cTime, cUpg, cTools, cStats, noteLbl, diag, freeLink });

            tOxy.CheckedChanged += delegate { wantOxy = tOxy.Checked; Do("flag", "oxygen", tOxy.Checked); };
            tThr.CheckedChanged += delegate { wantThr = tThr.Checked; Do("flag", "charges", tThr.Checked); };
            tJet.CheckedChanged += delegate { wantJet = tJet.Checked; Do("flag", "jet", tJet.Checked); };
            tCargo.CheckedChanged += delegate { wantCargo = tCargo.Checked; Do("flag", "cargo", tCargo.Checked); };
            tSpeed.CheckedChanged += delegate { wantSpeed = tSpeed.Checked; Do("speed", tSpeed.Checked ? speedVal : 1.0); };
            nSpeed.ValueChanged += delegate { speedVal = (double)nSpeed.Value; if (tSpeed.Checked) Do("speed", speedVal); };

            LoadHotkeys(); ApplyText(); SetStatus(false);
            poll.Tick += delegate { Poll(); }; poll.Start();
            beat.Tick += delegate
            {
                if (closing) return;
                double age = (DateTime.Now - core.StageAt).TotalSeconds;
                if (busy && (DateTime.Now - busySince).TotalSeconds > 25) { core.ForceReset(); busy = false; }   // a hung attempt: abort it and start over
                diag.Text = diagBase + "\r\n[" + DateTime.Now.ToString("HH:mm:ss") + "] stage=" + core.Stage + " (" + (int)age + "s)" + (busy ? " busy " + (int)(DateTime.Now - busySince).TotalSeconds + "s" : "");
            };
            beat.Start();
        }

        // ---------- small UI helpers ----------
        Label Row(Control p, int y) { var l = new Label { AutoSize = true, Location = new Point(14, y + 2), ForeColor = Theme.Text, BackColor = Theme.Card }; p.Controls.Add(l); return l; }
        ToggleSwitch Toggle(Control p, int y) { var t = new ToggleSwitch { Location = new Point(420 - 14 - 42, y), BackColor = Theme.Card }; p.Controls.Add(t); return t; }
        NumericUpDown Num(Control p, int x, int y, int w, decimal min, decimal max, decimal val, int dec)
        {
            var n = new NumericUpDown { Minimum = min, Maximum = max, Value = val, DecimalPlaces = dec, Width = w, Location = new Point(x, y), BackColor = Theme.Bg, ForeColor = Theme.Text, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 10f) };
            p.Controls.Add(n); return n;
        }
        FlatButton Btn(Control p, int x, int y, Dictionary<string, object> table)
        {
            var b = new FlatButton { Width = 188, Location = new Point(x, y) }; p.Controls.Add(b);
            b.Click += delegate { Do("maxAll", table); }; return b;
        }
        void AddSlot(Control p, int id, string name, int x, int y, Action act)
        {
            var s = new HotkeySlot { Id = id, Name = name, Act = act };
            s.Btn = new FlatButton { Width = 78, Location = new Point(x, y), Font = new Font("Segoe UI", 8.5f) }; p.Controls.Add(s.Btn);
            s.Clear = new FlatButton { Width = 24, Location = new Point(x + 82, y), Text = "×" }; p.Controls.Add(s.Clear);
            s.Btn.Click += delegate { StartCapture(s); };
            s.Btn.MouseUp += delegate (object o, MouseEventArgs me) { if (me.Button == MouseButtons.Right) ClearSlot(s); };
            s.Clear.Click += delegate { ClearSlot(s); };
            slots.Add(s);
        }

        void ApplyText()
        {
            cLive.Title = Strings.S("live"); cMoney.Title = Strings.S("money"); cTime.Title = Strings.S("time"); cUpg.Title = Strings.S("upg");
            cTools.Title = Strings.S("tools"); cStats.Title = Strings.S("toolStats");
            lOxy.Text = Strings.S("oxygen"); lThr.Text = Strings.S("throw"); lSpeed.Text = Strings.S("speed"); lJet.Text = Strings.S("jet"); lCargo.Text = Strings.S("cargo");
            bSet.Text = Strings.S("set"); bAdd.Text = Strings.S("add"); lDay.Text = Strings.S("day"); lClock.Text = Strings.S("clock");
            bDay.Text = Strings.S("setDay"); bTime.Text = Strings.S("setTime");
            bSkills.Text = Strings.S("skills"); bToolUps.Text = Strings.S("toolups"); bGear.Text = Strings.S("gear"); bGun.Text = Strings.S("gun");
            bAllTools.Text = Strings.S("allTools");
            foreach (var b in toolBtns) b.Text = "+ " + Strings.Game("tool." + (string)b.Tag + ".name");
            lPower.Text = Strings.S("power"); lRate.Text = Strings.S("rate"); lRadius.Text = Strings.S("radius"); lReach.Text = Strings.S("reach");
            bApply.Text = Strings.S("apply"); bResetOne.Text = Strings.S("resetOne"); bResetAll.Text = Strings.S("resetAll"); bReload.Text = Strings.S("reload");
            lDev.Text = Strings.S("devtools"); bDev.Text = Strings.S("open");
            noteLbl.Text = Strings.S("note");
            { var ft = Strings.S("free") + " "; freeLink.Text = ft + RepoUrl; freeLink.Links.Clear(); freeLink.Links.Add(ft.Length, RepoUrl.Length, RepoUrl); }
            int sel = ore.SelectedIndex; ore.Items.Clear();
            foreach (var k in OreKeys) ore.Items.Add(Strings.Game("mat." + k.Split(':')[0]));
            ore.SelectedIndex = sel >= 0 ? sel : 0;
            int ts = toolSel.SelectedIndex; toolSel.Items.Clear();
            foreach (var id in ToolIds) toolSel.Items.Add(new Item { Id = id, Text = Strings.Game("tool." + id + ".name") });
            toolSel.SelectedIndex = ts >= 0 ? ts : 0;
            foreach (var s in slots) s.Btn.Text = s == capturing ? Strings.S("hkPress") : s.Label();
            foreach (var c in new Control[] { cLive, cMoney, cTime, cUpg, cTools, cStats }) c.Invalidate();
            SetStatus(connected);
        }

        void SetStatus(bool ok)
        {
            connected = ok; dot.ForeColor = ok ? Theme.Good : Theme.Bad;
            if (ok) statusLbl.Text = Strings.S("on");
            else if (lastError == "game-not-running") statusLbl.Text = Strings.S("waiting");
            else if (lastError.IndexOf("not found (", StringComparison.Ordinal) >= 0 || lastError.StartsWith("scanning", StringComparison.Ordinal)) statusLbl.Text = Strings.S("loadsave");
            else if (lastError == "" || fails <= 6 || lastError.IndexOf("no game window", StringComparison.Ordinal) >= 0 || lastError.StartsWith("scanning", StringComparison.Ordinal)) statusLbl.Text = Strings.S("connecting");   // the game needs a moment after start
            else statusLbl.Text = Strings.S("err") + Shorten(lastError);
            if (!ok) info.Text = "";
            foreach (Control c in new Control[] { cLive, cMoney, cTime, cUpg, cTools, cStats }) c.Enabled = ok;
            if (!ok) { uiTimeInit = false; uiToolsLoaded = false; }
        }
        static string Shorten(string s) { s = s.Replace("\r", " ").Replace("\n", " "); return s.Length > 60 ? s.Substring(0, 60) + "…" : s; }

        // ---------- connection loop ----------
        void Poll()
        {
            if (busy || closing) return; busy = true; busySince = DateTime.Now;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (core.Ready && !core.PidAlive()) core.Ready = false;   // the game was closed: drop the old session
                    if (!core.Ready) { lastError = core.Connect() ?? ""; }
                    GameStatus st = core.Ready ? core.Status() : null;
                    if (st != null && !st.Ok) lastError = st.Error ?? "status failed";
                    if (st != null && st.Ok) fails = 0; else if (lastError != "game-not-running") fails++; else fails = 0;
                    if (st != null && st.Ok)
                    {   // the page may have been reloaded: re-apply what the user switched on
                        if (wantOxy && !st.Oxygen) core.Run("flag", "oxygen", true);
                        if (wantThr && !st.Charges) core.Run("flag", "charges", true);
                        if (wantJet && !st.Jet) core.Run("flag", "jet", true);
                        if (wantCargo && !st.Cargo) core.Run("flag", "cargo", true);
                        if (wantSpeed && Math.Abs(st.Speed - speedVal) > 0.001) core.Run("speed", speedVal);
                    }
                    string d = DateTime.Now.ToString("HH:mm:ss") + "  pid=" + core.Pid + "  ready=" + core.Ready + "  error=" + lastError + (st != null && st.Ok ? "  phase=" + st.Phase + " rev=" + st.Rev : "") + (st != null && st.Ok && (wantJet || wantCargo) ? "\r\nfound: " + (st.Found == "" ? "(none) run keys: " + st.RunKeys : st.Found) : "");
                    if (closing) return;
                    BeginInvoke((Action)(delegate
                    {
                        bool ok = st != null && st.Ok;
                        poll.Interval = ok ? 1500 : 600;   // reconnect quickly, relax once connected
                        if (!ok) core.Ready = false;
                        SetStatus(ok); diagBase = d; diag.Text = d;
                        if (ok)
                        {
                            double mins = (420 + st.Elapsed / 25.0 * 60.0) % 1440.0;
                            info.Text = string.Format(Strings.S("dayFmt"), st.Day) + string.Format("  {0:00}:{1:00}", (int)(mins / 60), (int)(mins % 60)) + "  ·  $" + st.Credits.ToString("N0");
                            if (!uiTimeInit) { uiTimeInit = true; Clamp(nDay, st.Day); Clamp(nHour, (int)(mins / 60)); Clamp(nMin, (int)(mins % 60)); }
                            if (!uiToolsLoaded) { uiToolsLoaded = true; LoadTools(); }
                        }
                    }));
                }
                catch (Exception) { }
                finally { busy = false; }
            });
        }
        static void Clamp(NumericUpDown n, double v) { n.Value = Math.Max(n.Minimum, Math.Min(n.Maximum, (decimal)v)); }

        // ---------- actions ----------
        void Do(string op, params object[] args) { Do(op, null, args); }
        void Do(string op, Action after, params object[] args)
        {
            if (!core.Ready) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                var r = core.Run(op, args);
                object ok; r.TryGetValue("ok", out ok);
                bool good = ok is bool && (bool)ok;
                string msg = good ? Strings.S("done") : Strings.S("failed") + (r.ContainsKey("err") ? r["err"] : "?");
                if (good && (op == "maxAll" || op == "unlockTools") && r.ContainsKey("v") && Convert.ToInt32(r["v"]) <= 0) msg = Strings.S("nochange");
                if (good && op == "addOre" && r.ContainsKey("v") && Convert.ToInt32(r["v"]) < 0) msg = Strings.S("nochange");
                if (closing) return;
                try { BeginInvoke((Action)(delegate { info.Text = msg; if (good && after != null) after(); })); } catch (Exception) { }
            });
        }

        void LoadTools()
        {
            if (!core.Ready) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Dictionary<string, object> r = null; object ok = null;
                for (int t = 0; t < 40 && !closing; t++)      // the tool table is found in the background; wait for it
                {
                    r = core.Run("tools.list");
                    if (r.TryGetValue("ok", out ok) && ok is bool && (bool)ok) break;
                    object er; if (!r.TryGetValue("err", out er) || !(er is string) || !((string)er).StartsWith("scanning", StringComparison.Ordinal)) break;
                    Thread.Sleep(500);
                }
                if (r == null || !r.TryGetValue("ok", out ok) || !(ok is bool) || !(bool)ok) { uiToolsLoaded = false; return; }
                var arr = r["v"] as object[]; if (arr == null) { var al = r["v"] as ArrayList; if (al != null) arr = al.ToArray(); }
                if (arr == null) return;
                var map = new Dictionary<string, double[]>();
                foreach (var o in arr)
                {
                    var d = o as Dictionary<string, object>; if (d == null) continue;
                    map[(string)d["id"]] = new[] { Num0(d, "power"), Num0(d, "rate"), Num0(d, "radius"), Num0(d, "reach") };
                }
                if (closing) return;
                try { BeginInvoke((Action)(delegate { toolVals.Clear(); foreach (var kv in map) toolVals[kv.Key] = kv.Value; FillStats(); })); } catch (Exception) { }
            });
        }
        static double Num0(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v != null ? Convert.ToDouble(v) : 0; }
        void FillStats()
        {
            var it = toolSel.SelectedItem as Item; double[] v;
            if (it == null || !toolVals.TryGetValue(it.Id, out v)) return;
            Clamp(sPower, v[0]); Clamp(sRate, v[1]); Clamp(sRadius, v[2]); Clamp(sReach, v[3]);
        }

        // ---------- hotkeys (user-assigned, none by default) ----------
        static string ReadSetting(string key)
        {
            try
            {
                if (!File.Exists(CfgPath)) return null;
                foreach (var line in File.ReadAllLines(CfgPath))
                {
                    int i = line.IndexOf('=');
                    if (i > 0 && line.Substring(0, i).Trim() == key) return line.Substring(i + 1).Trim();
                }
            }
            catch (Exception) { }
            return null;
        }

        void LoadHotkeys()
        {
            try
            {
                if (!File.Exists(CfgPath)) return;
                foreach (var line in File.ReadAllLines(CfgPath))
                {
                    var p = line.Split('=', ',');
                    if (p.Length != 3) continue;
                    foreach (var s in slots) if (s.Name == p[0].Trim()) { uint.TryParse(p[1], out s.Vk); uint.TryParse(p[2], out s.Mods); }
                }
            }
            catch (Exception) { }
        }
        void SaveHotkeys() { SaveSettings(); }
        void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(CfgPath));
                var l = new List<string>(); l.Add("lang=" + Strings.Lang);
                foreach (var s in slots) l.Add(s.Name + "=" + s.Vk + "," + s.Mods);
                File.WriteAllLines(CfgPath, l.ToArray());
            }
            catch (Exception) { }
        }
        void ClearSlot(HotkeySlot s)
        {
            if (capturing == s) capturing = null;
            s.Vk = 0; s.Mods = 0; Register(s); SaveHotkeys(); s.Btn.Text = s.Label();
        }
        void OpenDev()
        {
            if (!core.Ready) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                var r = core.OpenDevTools();
                if (!closing) try { BeginInvoke((Action)(delegate { info.Text = r == "ok" ? Strings.S("done") : Strings.S("failed") + r; })); } catch (Exception) { }
            });
        }
        void StartCapture(HotkeySlot s)
        {
            if (capturing != null) capturing.Btn.Text = capturing.Label();
            capturing = s; s.Btn.Text = Strings.S("hkPress"); Focus();
        }
        void Register(HotkeySlot s)
        {
            try { UnregisterHotKey(Handle, s.Id); if (s.Vk != 0 && !RegisterHotKey(Handle, s.Id, s.Mods, s.Vk)) s.Btn.Text = Strings.S("hkTaken"); else s.Btn.Text = s.Label(); }
            catch (Exception) { s.Btn.Text = s.Label(); }
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (capturing != null)
            {
                var s = capturing; var key = keyData & Keys.KeyCode; var mod = keyData & Keys.Modifiers;
                if (key == Keys.Escape) { capturing = null; s.Btn.Text = s.Label(); return true; }
                if (key == Keys.Back || key == Keys.Delete) { s.Vk = 0; s.Mods = 0; capturing = null; Register(s); SaveHotkeys(); return true; }
                if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu || key == Keys.None) return true;
                s.Vk = (uint)key; s.Mods = (uint)(((mod & Keys.Alt) != 0 ? 1 : 0) | ((mod & Keys.Control) != 0 ? 2 : 0) | ((mod & Keys.Shift) != 0 ? 4 : 0));
                capturing = null; Register(s); SaveHotkeys(); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); foreach (var s in slots) Register(s); }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && connected) { int id = m.WParam.ToInt32(); foreach (var s in slots) if (s.Id == id && s.Act != null) s.Act(); }
            base.WndProc(ref m);
        }

        // ---------- closing: hide at once, clean up in the background, never hang ----------
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (closing) { base.OnFormClosing(e); return; }
            closing = true; e.Cancel = true; poll.Stop(); Hide();
            try { foreach (var s in slots) UnregisterHotKey(Handle, s.Id); } catch (Exception) { }
            var t = new Thread(delegate ()
            {
                try { var w = new Thread(delegate () { try { core.Disconnect(); } catch (Exception) { } }); w.IsBackground = true; w.Start(); w.Join(2500); } catch (Exception) { }
                Environment.Exit(0);
            });
            t.IsBackground = true; t.Start();
        }
    }

    static class Program
    {
        [STAThread] static void Main()
        {
            bool created; var mtx = new Mutex(true, "NaTrainer.single", out created);
            if (!created) return;
            GC.KeepAlive(mtx);
            Application.EnableVisualStyles(); Application.Run(new MainForm());
        }
    }
}
