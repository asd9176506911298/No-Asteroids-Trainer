// UI-independent trainer logic: find the game, open its inspector, load the in-memory agent, run operations.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;

namespace NaTrainer
{
    public class GameStatus
    {
        public bool Ok; public string Error;
        public double Credits; public double Day; public string Phase; public double Rev; public double Elapsed; public double Speed = 1;
        public bool Oxygen, Charges, Jet, Cargo; public string Found = "", RunKeys = "";
    }

    public class TrainerCore
    {
        readonly InspectorClient cli = new InspectorClient();
        readonly object gate = new object();
        public int Pid; public bool Ready;
        public volatile string Stage = "idle"; public DateTime StageAt = DateTime.Now;
        void St(string s) { Stage = s; StageAt = DateTime.Now; }
        /// <summary>Called by the UI watchdog when a connection attempt hangs: abort the socket so blocked calls fail.</summary>
        public void ForceReset() { Ready = false; try { cli.Dispose(); } catch (Exception) { } }
        public int[] Ports = { 9229, 9230, 9231, 9232 };
        public bool SkipEnable;            // tests: inspector is already open

        static string LoadAgent()
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var s = asm.GetManifestResourceStream("agent.js")) { if (s != null) using (var r = new StreamReader(s)) return r.ReadToEnd(); }
            return File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "agent.js"));
        }

        /// <summary>Connect to the running game. Returns null on success, otherwise a short reason.</summary>
        public string Connect()
        {
            lock (gate)
            {
                if (Ready && cli.Connected) return null;
                Ready = false;
                if (!SkipEnable)
                {
                    St("find-game");
                    Pid = Native.FindMainPid();
                    if (Pid == 0) return "game-not-running";
                }
                string url = null; bool foreign = false;
                for (int i = 0; i < 60 && url == null; i++)
                {
                    if (i == 0) url = FindOwn(ref foreign);
                    else
                    {
                        if ((i == 1 || i % 15 == 0) && !SkipEnable) { St("enable-inspector"); var err = Native.EnableInspector(Pid); if (err != null) return err; }
                        Thread.Sleep(200); url = FindOwn(ref foreign);
                    }
                    if (i == 0 && url != null) break;
                }
                if (url == null) return foreign ? "port-busy: another program is using the debug port 9229 (close it, e.g. another trainer / node / VS Code debugger)" : "inspector-not-found";
                try
                {
                    St("connect-agent");
                    cli.Connect(url);
                    try { cli.Send("Runtime.enable", null, 4000); } catch (Exception) { }
                    string last = null;
                    for (int i = 0; i < 12; i++)       // right after the inspector opens the main context may not exist yet
                    {
                        try { cli.Eval(LoadAgent(), 8000); last = null; break; }
                        catch (Exception ex)
                        {
                            last = Msg(ex);
                            if (last.IndexOf("Cannot find context", StringComparison.Ordinal) < 0 && last.IndexOf("no game window", StringComparison.Ordinal) < 0) break;
                            Thread.Sleep(500);
                        }
                    }
                    if (last != null) { cli.Dispose(); return last; }
                }
                catch (Exception e) { cli.Dispose(); return Msg(e); }
                Ready = true; St("connected"); return null;
            }
        }

        /// <summary>Find an inspector that belongs to the GAME process (another program may own 9229).</summary>
        string FindOwn(ref bool foreign)
        {
            St("find-inspector");
            foreach (var p in Ports)
            {
                var u = InspectorClient.FindTarget(p);
                if (u == null) continue;
                if (Pid == 0) return u;
                try
                {
                    cli.Connect(u);
                    var got = cli.Eval("String(process.pid)", 4000);
                    cli.Dispose();
                    int gp; if (got != null && int.TryParse(got.Trim('"'), out gp) && gp == Pid) return u;
                    foreign = true;
                }
                catch (Exception) { try { cli.Dispose(); } catch (Exception) { } }
            }
            return null;
        }

        /// <summary>Run a named operation in the game; returns the raw JSON of its value (or null + error).</summary>
        public Dictionary<string, object> Run(string op, params object[] args)
        {
            lock (gate)
            {
                if (!Ready || !cli.Connected) { Ready = false; return Fail("not-connected"); }
                try
                {
                    St("run:" + op);
                    var expr = "globalThis[Symbol.for('na.trainer')].run(" + InspectorClient.Json(op) + "," + InspectorClient.Json(args) + ")";
                    var s = cli.Eval(expr, 15000);
                    var d = new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(s) as Dictionary<string, object>;
                    return d ?? Fail("bad-reply");
                }
                catch (Exception e) { Ready = false; return Fail(Msg(e)); }
            }
        }

        static string Msg(Exception e)
        {
            var ae = e as AggregateException;
            while (ae != null && ae.InnerException != null) { e = ae.InnerException; ae = e as AggregateException; }
            return e is OperationCanceledException ? "timeout" : e.Message;
        }

        public bool PidAlive()
        {
            if (Pid == 0) return true;
            try { var p = System.Diagnostics.Process.GetProcessById(Pid); return !p.HasExited; } catch (Exception) { return false; }
        }

        public string OpenDevTools()
        {
            lock (gate)
            {
                if (!Ready || !cli.Connected) return "not-connected";
                try { return cli.Eval("globalThis[Symbol.for('na.trainer')].devtools()", 5000); } catch (Exception e) { return Msg(e); }
            }
        }

        static Dictionary<string, object> Fail(string m) { return new Dictionary<string, object> { { "ok", false }, { "err", m } }; }

        public GameStatus Status()
        {
            var d = Run("status");
            var st = new GameStatus();
            object ok; if (!d.TryGetValue("ok", out ok) || !(ok is bool) || !(bool)ok) { st.Error = d.ContainsKey("err") ? d["err"] as string : "?"; return st; }
            var v = d["v"] as Dictionary<string, object>; st.Ok = true;
            if (v == null) return st;
            st.Credits = Num(v, "credits"); st.Day = Num(v, "day"); st.Rev = Num(v, "rev"); st.Elapsed = Num(v, "elapsed"); st.Speed = v.ContainsKey("speed") ? Num(v, "speed") : 1;
            object ph; st.Phase = v.TryGetValue("phase", out ph) && ph != null ? ph.ToString() : "";
            object fo; if (v.TryGetValue("found", out fo) && fo != null) st.Found = fo.ToString();
            if (v.TryGetValue("runKeys", out fo) && fo != null) st.RunKeys = fo.ToString();
            object fl; if (v.TryGetValue("flags", out fl) && fl is Dictionary<string, object>)
            {
                var f = (Dictionary<string, object>)fl; object a;
                st.Oxygen = f.TryGetValue("oxygen", out a) && a is bool && (bool)a;
                st.Charges = f.TryGetValue("charges", out a) && a is bool && (bool)a;
                st.Jet = f.TryGetValue("jet", out a) && a is bool && (bool)a;
                st.Cargo = f.TryGetValue("cargo", out a) && a is bool && (bool)a;
            }
            return st;
        }

        static double Num(Dictionary<string, object> d, string k) { object o; if (d.TryGetValue(k, out o) && o != null) { try { return Convert.ToDouble(o); } catch (Exception) { } } return 0; }

        public void Disconnect()
        {
            lock (gate)
            {
                try { if (Ready && cli.Connected) cli.Eval("globalThis[Symbol.for('na.trainer')]&&globalThis[Symbol.for('na.trainer')].detach()", 5000); } catch (Exception) { }
                Ready = false; cli.Dispose();
            }
        }

        // Max values per field (same table as the web save editor).
        public static readonly Dictionary<string, object> MaxSkills = new Dictionary<string, object> {
            {"skills.air",12},{"skills.cargo",16},{"skills.compact",6},{"skills.jet",12},{"skills.legs",10},{"skills.yield",20},{"skills.buyers",10},{"skills.luck",20},
            {"skills.tether",4},{"skills.scan",6},{"skills.lamp",3},{"skills.phones",1},{"skills.nav",1},{"skills.hop",1}};
        public static readonly Dictionary<string, object> MaxToolUps = new Dictionary<string, object> {
            {"toolUps.power",20},{"toolUps.rate",20},{"toolUps.radius",20}};
        public static readonly Dictionary<string, object> MaxGear = new Dictionary<string, object> {
            {"gear.shaped",6},{"gear.rig",3},{"gear.quake",4},{"gear.singularity",3},{"gear.beacon",3},{"charges",12},{"chargeUps.blast",10},{"chargeUps.stock",3}};
        public static readonly Dictionary<string, object> MaxGun = new Dictionary<string, object> {
            {"gunUps.caliber",10},{"gunUps.power",10},{"gunUps.rate",10},{"gunUps.hold",10},{"slotsOpen",6}};
        public static readonly string[] AllTools = { "pickaxe", "hammer", "drill", "laser", "plasma", "swarm", "lance", "slicer" };
    }
}
