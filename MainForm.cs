using System;
using System.Drawing;
using System.Windows.Forms;

namespace ServiceToggle
{
    internal sealed class CardRow
    {
        public Label Badge;
        public Label Detail;
        public Button ActionButton;
    }

    internal sealed class MainForm : Form
    {
        private static readonly Color BgDark = Color.FromArgb(24, 26, 32);
        private static readonly Color CardBg = Color.FromArgb(34, 38, 46);
        private static readonly Color BorderCol = Color.FromArgb(55, 62, 74);
        private static readonly Color TextMain = Color.FromArgb(238, 241, 246);
        private static readonly Color TextMuted = Color.FromArgb(156, 165, 180);
        private static readonly Color GreenCol = Color.FromArgb(46, 160, 67);
        private static readonly Color RedCol = Color.FromArgb(196, 67, 67);
        private static readonly Color BlueCol = Color.FromArgb(47, 129, 247);

        private CardRow _pcMgrCard;
        private CardRow _crossDeviceCard;
        private CardRow _powerCard;
        private Label _statusLabel;
        private ToggleStatus _pcMgrState;
        private ToggleStatus _crossState;
        private ToggleStatus _powerState;

        public MainForm()
        {
            InitializeWindow();
            BuildContent();
            RefreshAll("Ready.");
        }

        private void InitializeWindow()
        {
            Text = "Service Toggle";
            ClientSize = new Size(560, 360);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = TextMain;
            Font = new Font("Segoe UI", 9.5f);
        }

        private void BuildContent()
        {
            AddHeader();
            _pcMgrCard = AddCard(62, "Microsoft PC Manager", "PCManager Service Store", delegate { TogglePcManager(); });
            _crossDeviceCard = AddCard(148, "Phone Link / CrossDevice", "CrossDeviceService & PhoneExperienceHost", delegate { ToggleCrossDevice(); });
            _powerCard = AddCard(234, "Power Plan", "Balanced vs. High Performance", delegate { TogglePowerPlan(); });

            _statusLabel = new Label();
            _statusLabel.Location = new Point(16, 322);
            _statusLabel.Size = new Size(528, 26);
            _statusLabel.ForeColor = TextMuted;
            _statusLabel.Font = new Font("Segoe UI", 8.8f);
            Controls.Add(_statusLabel);
        }

        private void AddHeader()
        {
            var title = new Label();
            title.Text = "Service Toggle";
            title.Location = new Point(16, 16);
            title.Size = new Size(390, 28);
            title.Font = new Font("Segoe UI Semibold", 12.5f);
            Controls.Add(title);

            var refreshBtn = new Button();
            refreshBtn.Text = "Refresh";
            refreshBtn.Location = new Point(436, 15);
            refreshBtn.Size = new Size(108, 30);
            StyleButton(refreshBtn, CardBg);
            refreshBtn.Click += delegate { RefreshAll("Status refreshed."); };
            Controls.Add(refreshBtn);
        }

        private CardRow AddCard(int top, string titleText, string subText, EventHandler onClick)
        {
            var panel = new Panel();
            panel.Location = new Point(16, top);
            panel.Size = new Size(528, 74);
            panel.BackColor = CardBg;
            panel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(BorderCol)) { e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1); }
            };

            var title = new Label { Text = titleText, Location = new Point(14, 10), Size = new Size(265, 22), Font = new Font("Segoe UI Semibold", 10.2f), ForeColor = TextMain };
            var detail = new Label { Text = subText, Location = new Point(14, 36), Size = new Size(280, 24), Font = new Font("Segoe UI", 8.5f), ForeColor = TextMuted };
            var badge = new Label { Location = new Point(304, 23), Size = new Size(90, 26), TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI Semibold", 8.5f), ForeColor = Color.White };
            var btn = new Button { Location = new Point(406, 20), Size = new Size(108, 32) };
            btn.Click += onClick;

            panel.Controls.AddRange(new Control[] { title, detail, badge, btn });
            Controls.Add(panel);
            return new CardRow { Badge = badge, Detail = detail, ActionButton = btn };
        }

        private void RefreshAll(string statusMessage)
        {
            try
            {
                _pcMgrState = ServiceHelper.GetPcManagerStatus();
                _crossState = ServiceHelper.GetCrossDeviceStatus();
                _powerState = ServiceHelper.GetPowerPlanStatus();
                ApplyCardState(_pcMgrCard, _pcMgrState, "Turn Off", "Turn On");
                ApplyCardState(_crossDeviceCard, _crossState, "Turn Off", "Turn On");
                ApplyCardState(_powerCard, _powerState, "Set High Perf", "Set Balanced");
                SetStatus(statusMessage, false);
            }
            catch (Exception ex)
            {
                SetStatus("Read error: " + ex.Message, true);
            }
        }

        private void ApplyCardState(CardRow card, ToggleStatus st, string disableText, string enableText)
        {
            card.Badge.Text = st.Badge;
            card.Badge.BackColor = st.IsRunning ? GreenCol : (st.IsEnabled ? BlueCol : RedCol);
            card.Detail.Text = st.Detail;
            card.ActionButton.Text = st.IsEnabled ? disableText : enableText;
            StyleButton(card.ActionButton, st.IsEnabled ? Color.FromArgb(62, 68, 82) : BlueCol);
        }

        private void TogglePcManager()
        {
            RunToggle(delegate { return ServiceHelper.SetPcManagerEnabled(!_pcMgrState.IsEnabled); });
        }

        private void ToggleCrossDevice()
        {
            RunToggle(delegate { return ServiceHelper.SetCrossDeviceEnabled(!_crossState.IsEnabled); });
        }

        private void TogglePowerPlan()
        {
            RunToggle(delegate { return ServiceHelper.SetBalancedPowerPlan(!_powerState.IsEnabled); });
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

        private void StyleButton(Button btn, Color bg)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = BorderCol;
            btn.BackColor = bg;
            btn.ForeColor = TextMain;
            btn.Cursor = Cursors.Hand;
        }

        private void SetStatus(string text, bool isError)
        {
            _statusLabel.Text = text;
            _statusLabel.ForeColor = isError ? Color.FromArgb(248, 113, 113) : TextMuted;
        }
    }
}
