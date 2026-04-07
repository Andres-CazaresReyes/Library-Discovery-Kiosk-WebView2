using Microsoft.Web.WebView2.WinForms;
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PrimoKioskWebView
{
    public partial class Form1 : Form
    {
        private const string HOME_URL =
            "https://mnpals-msumk.primo.exlibrisgroup.com/discovery/search?vid=01MNPALS_MSUMK:MSUMK&lang=en";

        private const int BAR_HEIGHT = 56;

        private const int IDLE_MS = 90_000;
        private const int COUNTDOWN_MS = 30_000;

        private static readonly Color NAV_PURPLE = ColorTranslator.FromHtml("#49306e");

        private readonly System.Windows.Forms.Timer idleTimer = new System.Windows.Forms.Timer();

        private TableLayoutPanel layout = null!;
        private Panel topBar = null!;
        private Panel webHost = null!;
        private Panel blackout = null!;

        private WebView2 webView = null!;

        private Button btnBack = null!;
        private Button btnForward = null!;
        private Button btnNewSearch = null!;
        private Label lblCountdown = null!;

        private bool isResetting = false;

        public Form1()
        {
            InitializeComponent();

            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            UpdateStyles();

            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            TopMost = true;
            KeyPreview = true;

     
            BackColor = NAV_PURPLE;

            BuildLayout();
            BuildTopBar();
            BuildWebHost();

            idleTimer.Interval = 250;
            idleTimer.Tick += (_, _) => CheckIdleAndCountdown();
            idleTimer.Start();
        }

        private void BuildLayout()
        {
            layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = NAV_PURPLE,
                ColumnCount = 1,
                RowCount = 2
            };

            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, BAR_HEIGHT));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Controls.Add(layout);
        }

        private void BuildTopBar()
        {
            topBar = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = NAV_PURPLE,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            btnBack = MakeButton("◀");
            btnBack.Left = 10;
            btnBack.Enabled = false;
            btnBack.Click += (_, _) =>
            {
                if (webView?.CoreWebView2 != null && webView.CoreWebView2.CanGoBack)
                    webView.CoreWebView2.GoBack();
            };

            btnForward = MakeButton("▶");
            btnForward.Left = btnBack.Right + 10;
            btnForward.Enabled = false;
            btnForward.Click += (_, _) =>
            {
                if (webView?.CoreWebView2 != null && webView.CoreWebView2.CanGoForward)
                    webView.CoreWebView2.GoForward();
            };

            btnNewSearch = MakeButton("New Search");
            btnNewSearch.Width = 240;
            btnNewSearch.Left = btnForward.Right + 14;
            btnNewSearch.Click += async (_, _) => await ResetToHomeNoHistoryAsync();

            lblCountdown = new Label
            {
                AutoSize = true,
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Text = "",
                Visible = false
            };

            topBar.Controls.Add(btnBack);
            topBar.Controls.Add(btnForward);
            topBar.Controls.Add(btnNewSearch);
            topBar.Controls.Add(lblCountdown);

            topBar.Resize += (_, _) => PositionCountdownLabel();

            layout.Controls.Add(topBar, 0, 0);
        }

        private void BuildWebHost()
        {
            webHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            blackout = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Visible = false
            };

            webHost.Controls.Add(blackout);
            blackout.BringToFront();

            layout.Controls.Add(webHost, 0, 1);
        }

        private void PositionCountdownLabel()
        {
            if (lblCountdown == null) return;

            int paddingRight = 18;
            int y = (BAR_HEIGHT - lblCountdown.Height) / 2;

            lblCountdown.Location = new Point(
                Math.Max(0, topBar.Width - lblCountdown.Width - paddingRight),
                y
            );
            lblCountdown.BringToFront();
        }

        private Button MakeButton(string text)
        {
            var btn = new Button
            {
                Text = text,
                Width = 58,
                Height = 40,
                Top = (BAR_HEIGHT - 40) / 2,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.Black,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            btn.FlatAppearance.BorderSize = 0;
            btn.MouseEnter += (_, _) => btn.BackColor = Color.FromArgb(230, 230, 230);
            btn.MouseLeave += (_, _) => btn.BackColor = Color.White;

            return btn;
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            await CreateWebViewAsync();
            await ResetToHomeNoHistoryAsync();
        }

        private async Task CreateWebViewAsync()
        {
            if (webView != null)
            {
                try { webHost.Controls.Remove(webView); } catch { }
                try { webView.Dispose(); } catch { }
            }

            webView = new WebView2
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            webHost.Controls.Add(webView);
            webView.BringToFront();
            blackout.BringToFront();

            await webView.EnsureCoreWebView2Async();

            var settings = webView.CoreWebView2.Settings;
            settings.AreDefaultContextMenusEnabled = false;
            settings.AreDevToolsEnabled = false;
            settings.IsZoomControlEnabled = false;
            settings.IsStatusBarEnabled = false;

            webView.CoreWebView2.NewWindowRequested += (s, args) =>
            {
                try
                {
                    var uri = new Uri(args.Uri);
                    var host = uri.Host.ToLowerInvariant();

                    bool allow =
                        host == "script.google.com" ||
                        host.EndsWith(".script.google.com") ||
                        host == "accounts.google.com" ||
                        host.EndsWith(".google.com");

                    if (allow)
                    {
                        args.Handled = true;
                        webView.CoreWebView2.Navigate(args.Uri);
                        return;
                    }

                    args.Handled = true;
                }
                catch
                {
                    args.Handled = true;
                }
            };

            webView.CoreWebView2.HistoryChanged += (_, __) => UpdateNavButtons();
            webView.CoreWebView2.NavigationCompleted += (_, __) => UpdateNavButtons();

            try { webView.DefaultBackgroundColor = Color.White; } catch { }

            UpdateNavButtons();
        }

        private void UpdateNavButtons()
        {
            if (webView?.CoreWebView2 == null) return;

            btnBack.Enabled = webView.CoreWebView2.CanGoBack;
            btnForward.Enabled = webView.CoreWebView2.CanGoForward;
        }

        private async Task ResetToHomeNoHistoryAsync()
        {
            if (isResetting) return;

            isResetting = true;
            idleTimer.Stop();

            try
            {
                HideCountdown();

                blackout.Visible = true;
                blackout.BringToFront();

                await CreateWebViewAsync();
                await NavigateAndWaitAsync(HOME_URL);

                btnBack.Enabled = false;
                btnForward.Enabled = false;

                try
                {
                    Activate();
                    webView.Focus();
                }
                catch { }
            }
            finally
            {
                blackout.Visible = false;
                isResetting = false;
                idleTimer.Start();
            }
        }

        private Task NavigateAndWaitAsync(string url)
        {
            if (webView?.CoreWebView2 == null)
                return Task.CompletedTask;

            var tcs = new TaskCompletionSource<bool>();

            void Handler(object? s, Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs e)
            {
                webView.CoreWebView2.NavigationCompleted -= Handler;
                tcs.TrySetResult(true);
            }

            webView.CoreWebView2.NavigationCompleted += Handler;
            webView.CoreWebView2.Navigate(url);

            return tcs.Task;
        }

        private void CheckIdleAndCountdown()
        {
            if (isResetting) return;
            if (webView?.CoreWebView2 == null) return;

            uint idleMs = GetSystemIdleMilliseconds();

            if (string.Equals(webView.CoreWebView2.Source, HOME_URL, StringComparison.OrdinalIgnoreCase))
            {
                HideCountdown();
                return;
            }

            int remaining = (int)IDLE_MS - (int)idleMs;

            if (remaining <= COUNTDOWN_MS && remaining > 0)
            {
                int seconds = (int)Math.Ceiling(remaining / 1000.0);
                ShowCountdown(seconds);
            }
            else
            {
                HideCountdown();
            }

            if (idleMs >= IDLE_MS)
            {
                _ = ResetToHomeNoHistoryAsync();
            }
        }

        private void ShowCountdown(int seconds)
        {
            lblCountdown.Text = $"Resetting in {seconds}...";
            lblCountdown.Visible = true;
            PositionCountdownLabel();
        }

        private void HideCountdown()
        {
            lblCountdown.Visible = false;
            lblCountdown.Text = "";
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                _ = ResetToHomeNoHistoryAsync();
                return true;
            }

            if (keyData == (Keys.Alt | Keys.F4))
                return true;

            return base.ProcessCmdKey(ref msg, keyData);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        private static uint GetSystemIdleMilliseconds()
        {
            LASTINPUTINFO lii = new LASTINPUTINFO();
            lii.cbSize = (uint)Marshal.SizeOf(lii);

            if (!GetLastInputInfo(ref lii))
                return 0;

            uint tickCount = (uint)Environment.TickCount;
            return tickCount - lii.dwTime;
        }
    }
}
