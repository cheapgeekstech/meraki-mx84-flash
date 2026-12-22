// CgtSupport.exe [--chat | --screen] [--name "..."] [--message "..."] [--send]
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace CheapGeeks.Support
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool first;
            using (var mutex = new Mutex(true, @"Local\CgtSupport", out first))
            using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\CgtSupportShow"))
            {
                if (!first) { show.Set(); return; }     // already open: bring it forward
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new SupportWindow(new Options(args), show));
            }
        }
    }

    sealed class Options
    {
        public RequestKind Kind = RequestKind.Chat;
        public string Name = Environment.UserName, Message = "", Server = "", Company = "Cheap Geeks Technology", Phone = "";
        public bool SendNow;

        public Options(string[] args)
        {
            string ini = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CgtSupport.ini");
            if (File.Exists(ini))
                foreach (string line in File.ReadAllLines(ini))
                {
                    int i = line.IndexOf('=');
                    if (i < 1 || line.TrimStart().StartsWith(";")) continue;
                    string v = line.Substring(i + 1).Trim();
                    switch (line.Substring(0, i).Trim().ToLowerInvariant())
                    {
                        case "server": Server = v; break;
                        case "company": Company = v; break;
                        case "phone": Phone = v; break;
                    }
                }
            for (int i = 0; i < args.Length; i++)
                switch (args[i].ToLowerInvariant())
                {
                    case "--chat": Kind = RequestKind.Chat; break;
                    case "--screen": Kind = RequestKind.Screen; break;
                    case "--send": SendNow = true; break;
                    case "--name": if (++i < args.Length) Name = args[i]; break;
                    case "--message": if (++i < args.Length) Message = args[i]; break;
                }
        }
    }

    // Bridge design tokens, Night.
    static class Ink
    {
        public static readonly Color Hull = ColorTranslator.FromHtml("#120a24"), Deck = ColorTranslator.FromHtml("#1d1238"),
            Nebula1 = ColorTranslator.FromHtml("#3d1d7a"), Nebula2 = ColorTranslator.FromHtml("#571d63"),
            Edge1 = ColorTranslator.FromHtml("#8f68e0"), Edge2 = ColorTranslator.FromHtml("#5f42a6"), Edge3 = ColorTranslator.FromHtml("#3f2b75"),
            Beam = ColorTranslator.FromHtml("#ccabff"), Text = ColorTranslator.FromHtml("#f3eeff"), Muted = ColorTranslator.FromHtml("#c4b6e6");
    }

    sealed class SupportWindow : Form
    {
        readonly Options opt;
        readonly SupportHandoff link;
        readonly TextBox name = new TextBox(), message = new TextBox();
        readonly Button chat = new Button(), screen = new Button(), cancel = new Button();
        readonly Label status = new Label();
        readonly NotifyIcon tray = new NotifyIcon();
        readonly Rectangle card = new Rectangle(20, 84, 376, 352);
        RequestKind asked;
        bool sendWhenReady, sendFailed, quitting;

        public SupportWindow(Options o, EventWaitHandle show)
        {
            opt = o;
            asked = o.Kind;
            sendWhenReady = o.SendNow;
            Text = o.Company + " support";
            ClientSize = new Size(424, 484);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ink.Hull;
            ForeColor = Ink.Text;
            Font = new Font("Segoe UI", 10f);
            DoubleBuffered = true;

            AddLabel("Your name", 100);
            Field(name, 122, 28, 60, o.Name);
            AddLabel("What do you need help with?", 160);
            message.Multiline = true;
            Field(message, 182, 84, SupportHandoff.MaxMessage, o.Message);

            status.SetBounds(card.X + 20, 274, card.Width - 40, 66);
            status.BackColor = Ink.Deck;
            status.AccessibleRole = AccessibleRole.StatusBar;
            Controls.Add(status);

            // One filled button: whichever the puck asked for.
            bool c = o.Kind == RequestKind.Chat;
            Style(chat, "Ask for a chat", c ? 344 : 388, c);
            Style(screen, "Ask us to view my screen", c ? 388 : 344, !c);
            Style(cancel, "Cancel request", 344, false);
            chat.Click += delegate { Ask(RequestKind.Chat); };
            screen.Click += delegate { Ask(RequestKind.Screen); };
            cancel.Click += delegate { link.Cancel(); };

            var phone = new Label();
            phone.SetBounds(20, 448, 384, 24);
            phone.BackColor = Color.Transparent;
            phone.ForeColor = Ink.Muted;
            phone.Text = o.Phone == "" ? "" : "Rather talk? Call or text " + o.Phone;
            Controls.Add(phone);

            using (var b = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(b))
            using (var fill = new SolidBrush(Ink.Beam))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillEllipse(fill, 2, 2, 28, 28);
                Icon = Icon.FromHandle(b.GetHicon());
            }
            tray.Icon = Icon;
            tray.Text = "Support request open";
            tray.MouseClick += delegate { Reveal(); };

            IntPtr h = Handle;   // create it now, so background updates have somewhere to go
            link = new SupportHandoff("Support puck (" + Environment.UserName + ")", o.Server, null);
            link.StateChanged += delegate { Post(Render); };
            var t = new Thread(delegate() { while (show.WaitOne()) Post(Reveal); });
            t.IsBackground = true;
            t.Start();
            Render();
        }

        void Post(Action a) { try { BeginInvoke(a); } catch (InvalidOperationException) { } }

        void AddLabel(string text, int y)
        {
            var l = new Label();
            l.Text = text;
            l.SetBounds(card.X + 20, y, card.Width - 40, 22);
            l.BackColor = Ink.Deck;
            Controls.Add(l);
        }

        void Field(TextBox t, int y, int height, int max, string text)
        {
            t.SetBounds(card.X + 20, y, card.Width - 40, height);
            t.MaxLength = max;
            t.Text = text;
            t.BackColor = Ink.Hull;
            t.ForeColor = Ink.Text;
            t.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(t);
        }

        void Style(Button b, string text, int y, bool filled)
        {
            b.Text = text;
            b.SetBounds(card.X + 20, y, card.Width - 40, 36);
            b.FlatStyle = FlatStyle.Flat;
            b.UseVisualStyleBackColor = false;
            b.FlatAppearance.BorderColor = Ink.Edge1;
            b.BackColor = filled ? Ink.Beam : Ink.Deck;
            b.ForeColor = filled ? Ink.Hull : Ink.Text;
            Controls.Add(b);
        }

        void Ask(RequestKind kind)
        {
            if (message.Text.Trim() == "")
            {
                status.Text = "Tell us briefly what's wrong, then press the button again.";
                message.Focus();
                return;
            }
            asked = kind;
            sendFailed = !link.Request(kind, name.Text, message.Text);
            Render();
        }

        void Render()
        {
            HandoffState s = link.State;
            if (s == HandoffState.Ready && sendWhenReady)
            {
                sendWhenReady = false;
                if (message.Text.Trim() != "") { Ask(opt.Kind); return; }
            }
            bool idle = s != HandoffState.Waiting && s != HandoffState.ScreenActive;
            chat.Visible = screen.Visible = idle;
            chat.Enabled = screen.Enabled = s == HandoffState.Ready || s == HandoffState.PickedUp;
            cancel.Visible = s == HandoffState.Waiting;
            name.ReadOnly = message.ReadOnly = !idle;
            string call = opt.Phone == "" ? "Please contact us directly." : "Please call or text " + opt.Phone + ".";
            switch (s)
            {
                case HandoffState.NoAgent:
                    status.Text = "This PC isn't connected to our support system. " + call; break;
                case HandoffState.ServerOffline:
                    status.Text = "We can't reach support right now. Check your internet connection. " + call; break;
                case HandoffState.Waiting:
                    status.Text = asked == RequestKind.Chat
                        ? "Request sent. When a technician joins, the chat opens in your web browser."
                        : "Request sent. Save your work and close anything private. A technician will connect to your screen."; break;
                case HandoffState.PickedUp:
                    status.Text = "A technician has seen your request."; break;
                case HandoffState.ScreenActive:
                    status.Text = "A technician is connected to your screen."; break;
                default:
                    status.Text = sendFailed ? "That didn't send. " + call : ""; break;
            }
            tray.Text = s == HandoffState.ScreenActive ? "Technician connected to your screen" : "Support request open";
            if (!Visible && s != HandoffState.Waiting) Reveal();
        }

        void Reveal()
        {
            tray.Visible = false;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        // Closing while a request is open keeps it alive in the tray, or the technician could not answer it.
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            HandoffState s = link.State;
            if (e.CloseReason == CloseReason.UserClosing && !quitting && s == HandoffState.Waiting)
            {
                e.Cancel = true;
                tray.Visible = true;
                Hide();
                tray.ShowBalloonTip(5000, opt.Company, "Your request is still open. Click here to see or cancel it.", ToolTipIcon.Info);
                return;
            }
            quitting = true;
            tray.Visible = false;
            link.Dispose();
            base.OnFormClosing(e);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Ink.Hull);
            Glow(g, Ink.Nebula1, new Rectangle(140, -220, 480, 440));
            Glow(g, Ink.Nebula2, new Rectangle(-220, 260, 480, 440));
            var rnd = new Random(7);
            using (var star = new SolidBrush(Color.FromArgb(120, Ink.Text)))
                for (int i = 0; i < 26; i++) g.FillEllipse(star, rnd.Next(424), rnd.Next(484), 1.6f, 1.6f);
            Slab(g, 9, Ink.Edge3); Slab(g, 6, Ink.Edge2); Slab(g, 3, Ink.Edge1); Slab(g, 0, Ink.Deck);
            using (var big = new Font("Segoe UI Semibold", 15f))
            using (var small = new Font("Segoe UI", 10f))
            {
                TextRenderer.DrawText(g, opt.Company, big, new Point(16, 14), Ink.Text);
                TextRenderer.DrawText(g, "How can we help?", small, new Point(17, 46), Ink.Muted);
            }
        }

        static void Glow(Graphics g, Color c, Rectangle r)
        {
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(r);
                using (var b = new PathGradientBrush(path))
                {
                    b.CenterColor = c;
                    b.SurroundColors = new[] { Color.FromArgb(0, c) };
                    g.FillPath(b, path);
                }
            }
        }

        void Slab(Graphics g, int off, Color c)
        {
            const int R = 44;
            Rectangle r = card;
            r.Offset(off, -off);
            using (var p = new GraphicsPath())
            using (var b = new SolidBrush(c))
            {
                p.AddLine(r.Left, r.Bottom, r.Left, r.Top);
                p.AddArc(r.Right - R, r.Top, R, R, 270, 90);
                p.AddLine(r.Right, r.Bottom, r.Left, r.Bottom);
                p.CloseFigure();
                g.FillPath(b, p);
            }
        }
    }
}
