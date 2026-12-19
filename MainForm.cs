using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace StartupAndServices
{
    internal sealed class CardRow
    {
        public Label Badge;
        public Label Detail;
        public Button ActionButton;
    }

    internal sealed class MainForm : Form
    {
        private const string AppVersion = "0.3.2";
        private static readonly Color BgDark = Color.FromArgb(24, 26, 32);
        private static readonly Color CardBg = Color.FromArgb(34, 38, 46);
        private static readonly Color BorderCol = Color.FromArgb(55, 62, 74);
        private static readonly Color TextMain = Color.FromArgb(238, 241, 246);
        private static readonly Color TextMuted = Color.FromArgb(156, 165, 180);
        private static readonly Color GreenCol = Color.FromArgb(46, 160, 67);
        private static readonly Color RedCol = Color.FromArgb(196, 67, 67);
        private static readonly Color BlueCol = Color.FromArgb(47, 129, 247);
        private static readonly Color BlueBorderCol = Color.FromArgb(78, 152, 255);
        private static readonly Color RedBtnCol = Color.FromArgb(182, 56, 56);
        private static readonly Color RedBtnBorderCol = Color.FromArgb(212, 82, 82);
        private static readonly Color AmberBtnCol = Color.FromArgb(202, 118, 22);
        private static readonly Color AmberBtnBorderCol = Color.FromArgb(230, 146, 48);

        private Button _servicesTabBtn;
        private Button _startupTabBtn;
        private Panel _servicesPanel;
        private StartupPanel _startupPanel;
        private CardRow _pcMgrCard;
        private CardRow _crossDeviceCard;
        private CardRow _powerCard;
        private Label _statusLabel;
        private ToggleStatus _pcMgrState;
        private ToggleStatus _crossState;
        private ToggleStatus _powerState;
        private Rectangle _normalBounds;

        public MainForm()
        {
            InitializeWindow();
            BuildLayout();
            SelectTab(true);
            RefreshAll("Ready.");
        }

        private void InitializeWindow()
        {
            Text = "Startup & Services (v" + AppVersion + ")";
            ClientSize = new Size(920, 540);
            MinimumSize = new Size(760, 460);
            MaximizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = TextMain;
            Font = new Font("Segoe UI", 9.5f);

            Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (appIcon != null) { Icon = appIcon; }

            WindowStateStore.Restore(this);
            _normalBounds = Bounds;
            Move += delegate { CaptureNormalBounds(); };
            ResizeEnd += delegate { CaptureNormalBounds(); };
            FormClosing += delegate { WindowStateStore.Save(this, _normalBounds); };
        }

        private void CaptureNormalBounds()
        {
            if (WindowState == FormWindowState.Normal) { _normalBounds = Bounds; }
        }

        private void BuildLayout()
        {
            Panel header = BuildHeader();
            var content = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 4, 16, 8),
                Size = new Size(ClientSize.Width, ClientSize.Height - header.Height - 28),
                BackColor = BgDark
            };
            _servicesPanel = BuildServicesPanel(content.ClientSize.Width - 32);
            _startupPanel = new StartupPanel(ToggleStartupItem, delegate(string msg) { SetStatus(msg, false); });
            content.Controls.Add(_startupPanel);
            content.Controls.Add(_servicesPanel);

            _statusLabel = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 28,
                Padding = new Padding(16, 0, 16, 4),
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.8f)
            };

            Controls.Add(content);
            Controls.Add(_statusLabel);
            Controls.Add(header);
        }

        private Panel BuildHeader()
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 56, Width = ClientSize.Width, BackColor = BgDark };
            var title = new Label
            {
                Text = "Startup & Services (v" + AppVersion + ")",
                Location = new Point(16, 14),
                Size = new Size(255, 28),
                Font = new Font("Segoe UI Semibold", 12.2f)
            };

            _servicesTabBtn = CreateTabButton("Services & Power", 280, delegate { SelectTab(true); });
            _startupTabBtn = CreateTabButton("Startup Apps", 420, delegate { SelectTab(false); });

            var refreshBtn = new Button
            {
                Text = "Refresh",
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(header.Width - 118, 13),
                Size = new Size(102, 30)
            };
            StyleButton(refreshBtn, CardBg, BorderCol);
            refreshBtn.Click += delegate { RefreshAll("Status refreshed."); };

            header.Controls.AddRange(new Control[] { title, _servicesTabBtn, _startupTabBtn, refreshBtn });
            return header;
        }

        private Button CreateTabButton(string text, int left, EventHandler onClick)
        {
            var btn = new Button { Text = text, Location = new Point(left, 13), Size = new Size(132, 30) };
            StyleButton(btn, CardBg, BorderCol);
            btn.Click += onClick;
            return btn;
        }

        private Panel BuildServicesPanel(int initialWidth)
        {
            var panel = new Panel { Dock = DockStyle.Fill, Width = initialWidth, BackColor = BgDark };
            _pcMgrCard = AddCard(panel, 8, "Microsoft PC Manager", "PCManager Service Store", delegate { TogglePcManager(); });
            _crossDeviceCard = AddCard(panel, 94, "Phone Link / CrossDevice", "CrossDeviceService & PhoneExperienceHost", delegate { ToggleCrossDevice(); });
            _powerCard = AddCard(panel, 180, "Power Plan", "Balanced vs. High Performance", delegate { TogglePowerPlan(); });
            return panel;
        }

        private CardRow AddCard(Panel host, int top, string titleText, string subText, EventHandler onClick)
        {
            var panel = new Panel
            {
                Location = new Point(0, top),
                Size = new Size(host.Width, 74),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = CardBg
            };
            panel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(BorderCol)) { e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1); }
            };

            var title = new Label { Text = titleText, Location = new Point(14, 10), Size = new Size(320, 22), Font = new Font("Segoe UI Semibold", 10.2f), ForeColor = TextMain };
            var detail = new Label { Text = subText, Location = new Point(14, 36), Size = new Size(420, 24), Font = new Font("Segoe UI", 8.5f), ForeColor = TextMuted };
            var badge = new Label { Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(panel.Width - 224, 23), Size = new Size(92, 26), TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI Semibold", 8.5f), ForeColor = Color.White };
            var btn = new Button { Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(panel.Width - 122, 20), Size = new Size(108, 32) };
            btn.Click += onClick;

            panel.Controls.AddRange(new Control[] { title, detail, badge, btn });
            host.Controls.Add(panel);
            return new CardRow { Badge = badge, Detail = detail, ActionButton = btn };
        }

        private void SelectTab(bool showServices)
        {
            _servicesPanel.Visible = showServices;
            _startupPanel.Visible = !showServices;
            StyleButton(_servicesTabBtn, showServices ? BlueCol : CardBg, showServices ? BlueBorderCol : BorderCol);
            StyleButton(_startupTabBtn, showServices ? CardBg : BlueCol, showServices ? BorderCol : BlueBorderCol);
        }

        private void RefreshAll(string statusMessage)
        {
            try
            {
                _pcMgrState = ServiceHelper.GetPcManagerStatus();
                _crossState = ServiceHelper.GetCrossDeviceStatus();
                _powerState = ServiceHelper.GetPowerPlanStatus();
                ApplyCardState(_pcMgrCard, _pcMgrState, _pcMgrState.IsActive, "Turn Off", "Turn On", RedBtnCol, RedBtnBorderCol);
                ApplyCardState(_crossDeviceCard, _crossState, _crossState.IsActive, "Turn Off", "Turn On", RedBtnCol, RedBtnBorderCol);
                ApplyCardState(_powerCard, _powerState, _powerState.IsEnabled, "Set High Perf", "Set Balanced", AmberBtnCol, AmberBtnBorderCol);

                List<StartupItem> items = StartupManager.LoadAll();
                _startupPanel.SetItems(items);
                _startupTabBtn.Text = "Startup Apps (" + items.Count + ")";
                SetStatus(statusMessage, false);
            }
            catch (Exception ex)
            {
                SetStatus("Read error: " + ex.Message, true);
            }
        }

        private void ApplyCardState(
            CardRow card,
            ToggleStatus st,
            bool isActive,
            string disableText,
            string enableText,
            Color activeBg,
            Color activeBorder)
        {
            card.Badge.Text = st.Badge;
            card.Badge.BackColor = st.IsRunning ? GreenCol : (st.IsEnabled ? BlueCol : RedCol);
            card.Detail.Text = st.Detail;
            card.ActionButton.Text = isActive ? disableText : enableText;
            StyleButton(card.ActionButton, isActive ? activeBg : BlueCol, isActive ? activeBorder : BlueBorderCol);
        }

        private void TogglePcManager()
        {
            RunToggle(delegate { return ServiceHelper.SetPcManagerEnabled(!_pcMgrState.IsActive); });
        }

        private void ToggleCrossDevice()
        {
            RunToggle(delegate { return ServiceHelper.SetCrossDeviceEnabled(!_crossState.IsActive); });
        }

        private void TogglePowerPlan()
        {
            RunToggle(delegate { return ServiceHelper.SetBalancedPowerPlan(!_powerState.IsEnabled); });
        }

        private void ToggleStartupItem(StartupItem item)
        {
            RunToggle(delegate { return StartupManager.SetEnabled(item, !item.IsEnabled); });
        }

        private void RunToggle(Func<string> action)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                string msg = action();
                RefreshAll(msg);
            }
            catch (Exception ex)
            {
                SetStatus("Error: " + ex.Message, true);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private static void StyleButton(Button btn, Color bg, Color border)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = border;
            btn.FlatAppearance.MouseOverBackColor = Lighten(bg, 22);
            btn.BackColor = bg;
            btn.ForeColor = TextMain;
            btn.Cursor = Cursors.Hand;
        }

        private static Color Lighten(Color c, int amount)
        {
            return Color.FromArgb(
                c.A,
                Math.Min(255, c.R + amount),
                Math.Min(255, c.G + amount),
                Math.Min(255, c.B + amount));
        }

        private void SetStatus(string text, bool isError)
        {
            _statusLabel.Text = text;
            _statusLabel.ForeColor = isError ? Color.FromArgb(248, 113, 113) : TextMuted;
        }
    }
}
