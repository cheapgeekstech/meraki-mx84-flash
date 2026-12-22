// Talks to the MeshCentral agent already installed on this PC, over its local pipe.
// No password, key or network access: the agent passes the request to the server.
// Written for C# 5 so the compiler built into Windows can build it.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace CheapGeeks.Support
{
    public enum RequestKind { Chat, Screen }

    public enum HandoffState
    {
        NoAgent,        // agent missing, stopped, or belongs to another provider
        ServerOffline,  // agent running but not connected to the server
        Ready,
        Waiting,        // request sent, nobody has picked it up yet
        PickedUp,       // technician dismissed the request in MeshCentral
        ScreenActive    // a technician is connected to this screen
    }

    public sealed class SupportHandoff : IDisposable
    {
        const int MaxPacket = 8192;     // the agent drops the pipe above this
        public const int MaxMessage = 500;

        readonly object gate = new object();
        readonly string appId, expectedHost;
        readonly Func<IEnumerable<Stream>> candidates;
        readonly JavaScriptSerializer json = new JavaScriptSerializer();
        readonly ManualResetEvent stop = new ManualResetEvent(false);
        Stream pipe;
        bool serverUp, screenOn, pickedUp;
        string pending;

        // Raised on a background thread.
        public event Action<HandoffState> StateChanged;
        HandoffState last = HandoffState.NoAgent;

        // expectedHost: your MeshCentral host name. Empty accepts any agent.
        public SupportHandoff(string appId, string expectedHost, Func<IEnumerable<Stream>> candidates)
        {
            this.appId = appId;
            this.expectedHost = (expectedHost ?? "").Trim();
            this.candidates = candidates ?? WindowsPipes;
            var t = new Thread(Run);
            t.IsBackground = true;
            t.Start();
        }

        public HandoffState State { get { lock (gate) return Compute(); } }

        HandoffState Compute()
        {
            if (pipe == null) return HandoffState.NoAgent;
            if (!serverUp) return HandoffState.ServerOffline;
            if (screenOn) return HandoffState.ScreenActive;
            if (pending != null) return HandoffState.Waiting;
            return pickedUp ? HandoffState.PickedUp : HandoffState.Ready;
        }

        // Returns false if it could not be handed to the agent, so the caller can show the phone number.
        public bool Request(RequestKind kind, string name, string message)
        {
            string text = (kind == RequestKind.Chat ? "[CHAT] " : "[SCREEN] ") + Clean(name, 60) + ": " + Clean(message, MaxMessage);
            bool ok;
            lock (gate)
            {
                if (pipe == null || !serverUp) return false;
                pickedUp = false;
                pending = text;
                ok = Send("requesthelp", text);
                if (!ok) pending = null;
            }
            Notify();
            return ok;
        }

        public void Cancel()
        {
            lock (gate) { pending = null; pickedUp = false; Send("cancelhelp", null); }
            Notify();
        }

        public void Dispose()
        {
            stop.Set();
            lock (gate)
            {
                if (pending != null) Send("cancelhelp", null);
                pending = null;
                if (pipe != null) pipe.Dispose();
            }
        }

        // One line, no control characters or markup: this is shown in the technician's browser.
        static string Clean(string s, int max)
        {
            var b = new StringBuilder();
            foreach (char c in s ?? "")
            {
                if (b.Length >= max) break;
                b.Append(char.IsControl(c) || c == '<' || c == '>' ? ' ' : c);
            }
            return b.ToString().Trim();
        }

        void Notify()
        {
            HandoffState s;
            lock (gate) { s = Compute(); if (s == last) return; last = s; }
            var h = StateChanged;
            if (h != null) h(s);
        }

        void Run()
        {
            while (!stop.WaitOne(0))
            {
                foreach (Stream s in candidates())
                {
                    try { Session(s); } catch (Exception) { }
                    lock (gate) { pipe = null; serverUp = false; screenOn = false; }
                    try { s.Dispose(); } catch (Exception) { }
                    if (stop.WaitOne(0)) return;
                    Notify();
                }
                stop.WaitOne(3000);
            }
        }

        void Session(Stream s)
        {
            Write(s, "register", appId);
            Write(s, "sessions", null);   // is someone already connected?
            while (true)
            {
                byte[] head = ReadExact(s, 4);
                int len = BitConverter.ToInt32(head, 0) - 4;
                if (len < 0 || len > 1 << 20) return;
                var m = json.DeserializeObject(Encoding.UTF8.GetString(ReadExact(s, len))) as Dictionary<string, object>;
                if (m == null) continue;
                object cmd;
                m.TryGetValue("cmd", out cmd);
                switch (cmd as string)
                {
                    case "serverstate":
                        object v, url;
                        m.TryGetValue("value", out v);
                        m.TryGetValue("url", out url);
                        bool up = v != null && Convert.ToInt32(v) != 0;
                        // Never send a client's message through some other provider's agent.
                        if (up && expectedHost != "" && !HostMatches(url as string)) return;
                        lock (gate)
                        {
                            pipe = s;
                            bool was = serverUp;
                            serverUp = up;
                            // The server forgets open requests when the agent drops, so repeat ours.
                            if (up && !was && pending != null) Send("requesthelp", pending);
                        }
                        break;
                    case "sessions":
                        object all;
                        m.TryGetValue("sessions", out all);
                        var d = all as Dictionary<string, object>;
                        object desk = null;
                        // The agent names this "desktop" here, though it tells the server "kvm".
                        if (d != null) d.TryGetValue("desktop", out desk);
                        var k = desk as ICollection;
                        lock (gate)
                        {
                            bool on = k != null && k.Count > 0;
                            if (on && !screenOn && pending != null && pending.StartsWith("[SCREEN]"))
                            {
                                pending = null;
                                Send("cancelhelp", null);   // answered: clear the flag for the technician
                            }
                            if (!on && screenOn) pickedUp = false;
                            screenOn = on;
                        }
                        break;
                    case "cancelhelp":  // technician pressed Dismiss
                        lock (gate)
                        {
                            if (pending != null) pickedUp = true;
                            pending = null;
                            Send("cancelhelp", null);
                        }
                        break;
                }
                Notify();
            }
        }

        bool HostMatches(string url)
        {
            Uri u;
            return url != null && Uri.TryCreate(url, UriKind.Absolute, out u)
                && string.Equals(u.Host, expectedHost, StringComparison.OrdinalIgnoreCase);
        }

        bool Send(string cmd, string value)
        {
            if (pipe == null) return false;
            try { Write(pipe, cmd, value); return true; } catch (Exception) { return false; }
        }

        void Write(Stream s, string cmd, string value)
        {
            var o = new Dictionary<string, object>();
            o["cmd"] = cmd;
            if (value != null) o["value"] = value;
            byte[] body = Encoding.UTF8.GetBytes(json.Serialize(o));
            if (body.Length + 4 > MaxPacket) throw new InvalidOperationException("Message too long");
            var packet = new byte[body.Length + 4];
            BitConverter.GetBytes(packet.Length).CopyTo(packet, 0);
            body.CopyTo(packet, 4);
            s.Write(packet, 0, packet.Length);
            s.Flush();
        }

        static byte[] ReadExact(Stream s, int n)
        {
            var b = new byte[n];
            for (int i = 0; i < n; )
            {
                int r = s.Read(b, i, n - i);
                if (r <= 0) throw new EndOfStreamException();
                i += r;
            }
            return b;
        }

        // Every MeshCentral agent registers its node ID under this key; the pipe is named after it.
        static IEnumerable<Stream> WindowsPipes()
        {
            foreach (string id in NodeIds())
            {
                Stream s = null;
                try
                {
                    var p = new NamedPipeClientStream(".", id + "-DAIPC", PipeDirection.InOut,
                        PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
                    try { p.Connect(500); s = p; } catch (Exception) { p.Dispose(); }
                }
                catch (Exception) { }
                if (s != null) yield return s;
            }
        }

        static List<string> NodeIds()
        {
            var found = new List<string>();
            foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using (var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    using (var root = hklm.OpenSubKey(@"SOFTWARE\Open Source"))
                    {
                        if (root == null) continue;
                        foreach (string name in root.GetSubKeyNames())
                            using (var k = root.OpenSubKey(name))
                            {
                                var v = k == null ? null : k.GetValue("NodeId") as string;
                                if (string.IsNullOrEmpty(v)) continue;
                                string id = BitConverter.ToString(Convert.FromBase64String(
                                    v.Replace('@', '+').Replace('$', '/'))).Replace("-", "");
                                if (!found.Contains(id)) found.Add(id);
                            }
                    }
                }
                catch (Exception) { }
            }
            return found;
        }
    }
}
