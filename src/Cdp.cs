// Minimal DevTools-protocol client over WebSocket (Node inspector of the game's main process).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace NaTrainer
{
    public class InspectorClient : IDisposable
    {
        ClientWebSocket ws;
        int nextId;
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 200 };

        public static string Json(object o) { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(o); }

        /// <summary>Returns the webSocketDebuggerUrl of the first inspector target on this port, or null.</summary>
        public static string FindTarget(int port)
        {
            try
            {
                // quick check that something listens on the port at all (a closed port must not cost seconds)
                using (var tc = new System.Net.Sockets.TcpClient())
                {
                    var ar = tc.BeginConnect("127.0.0.1", port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(300) || !tc.Connected) return null;
                }
                var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + "/json/list");
                req.Timeout = 1500; req.Proxy = null;
                using (var resp = req.GetResponse())
                using (var rd = new StreamReader(resp.GetResponseStream()))
                {
                    var arr = new JavaScriptSerializer().DeserializeObject(rd.ReadToEnd()) as object[];
                    if (arr == null || arr.Length == 0) return null;
                    var d = arr[0] as Dictionary<string, object>;
                    object u; if (d != null && d.TryGetValue("webSocketDebuggerUrl", out u)) return u as string;
                }
            }
            catch (Exception) { }
            return null;
        }

        public void Connect(string url)
        {
            Dispose();
            ws = new ClientWebSocket();
            if (!ws.ConnectAsync(new Uri(url), CancellationToken.None).Wait(5000))
                throw new Exception("WebSocket connect timeout");
        }

        public bool Connected { get { return ws != null && ws.State == WebSocketState.Open; } }

        public Dictionary<string, object> Send(string method, object parameters, int timeoutMs)
        {
            if (!Connected) throw new Exception("not connected");
            int id = Interlocked.Increment(ref nextId);
            var msg = new Dictionary<string, object> { { "id", id }, { "method", method }, { "params", parameters ?? new Dictionary<string, object>() } };
            var bytes = Encoding.UTF8.GetBytes(json.Serialize(msg));
            var cts = new CancellationTokenSource(timeoutMs);
            var sock = ws;
            // hard watchdog: if the game dies, a pending receive may never return; aborting the socket forces it to fail
            var guard = new Timer(delegate { try { sock.Abort(); } catch (Exception) { } }, null, timeoutMs + 1500, Timeout.Infinite);
            try
            {
            ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cts.Token).Wait(cts.Token);
            var buf = new byte[65536];
            while (true)
            {
                var ms = new MemoryStream();
                WebSocketReceiveResult r;
                do
                {
                    r = ws.ReceiveAsync(new ArraySegment<byte>(buf), cts.Token).Result;
                    if (r.MessageType == WebSocketMessageType.Close) throw new Exception("inspector closed");
                    ms.Write(buf, 0, r.Count);
                } while (!r.EndOfMessage);
                var d = json.DeserializeObject(Encoding.UTF8.GetString(ms.ToArray())) as Dictionary<string, object>;
                object rid;
                if (d != null && d.TryGetValue("id", out rid) && Convert.ToInt32(rid) == id) return d;
            }
            }
            finally { guard.Dispose(); }
        }

        /// <summary>Runtime.evaluate in the game's main process; returns the string value of the expression.</summary>
        public string Eval(string expression, int timeoutMs)
        {
            var p = new Dictionary<string, object> { { "expression", expression }, { "awaitPromise", true }, { "returnByValue", true } };
            var d = Send("Runtime.evaluate", p, timeoutMs);
            object err; if (d.TryGetValue("error", out err)) throw new Exception(Json(err));
            var res = (Dictionary<string, object>)d["result"];
            object ex;
            if (res.TryGetValue("exceptionDetails", out ex)) throw new Exception("JS error: " + Json(ex));
            var rr = (Dictionary<string, object>)res["result"];
            object v; return rr.TryGetValue("value", out v) && v != null ? v.ToString() : null;
        }

        public void Dispose()
        {
            if (ws != null) { try { ws.Abort(); } catch (Exception) { } ws.Dispose(); ws = null; }
        }
    }
}
