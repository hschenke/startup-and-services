using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace StartupAndServices
{
    internal sealed class StartupPanel : Panel
    {
        private static readonly Color BgDark = Color.FromArgb(24, 26, 32);
        private static readonly Color CardBg = Color.FromArgb(34, 38, 46);
        private static readonly Color RowAltBg = Color.FromArgb(29, 33, 40);
        private static readonly Color BorderCol = Color.FromArgb(55, 62, 74);
        private static readonly Color TextMain = Color.FromArgb(238, 241, 246);
        private static readonly Color TextMuted = Color.FromArgb(156, 165, 180);
        private static readonly Color GreenText = Color.FromArgb(86, 211, 100);
        private static readonly Color RedText = Color.FromArgb(248, 113, 113);
        private static readonly Color MineText = Color.FromArgb(242, 198, 96);
        private static readonly Color BlueBg = Color.FromArgb(47, 129, 247);
        private static readonly Color RedBtnBg = Color.FromArgb(172, 56, 56);
        private static readonly Font StatusFont = new Font("Segoe UI Semibold", 8.6f);

        private readonly Action<StartupItem> _onToggle;
        private readonly Action<string> _onStatus;
        private readonly List<StartupItem> _allItems = new List<StartupItem>();
        private readonly ComboBox _filterBox;
        private readonly ComboBox _ownerFilterBox;
        private readonly TextBox _searchBox;
        private readonly Label _summaryLabel;
        private readonly DataGridView _grid;

        public StartupPanel(Action<StartupItem> onToggle, Action<string> onStatus)
        {
            _onToggle = onToggle;
            _onStatus = onStatus;
            BackColor = BgDark;
            Dock = DockStyle.Fill;

            var toolbar = BuildToolbar(out _filterBox, out _ownerFilterBox, out _searchBox, out _summaryLabel);
            _grid = BuildGrid();

            Controls.Add(_grid);
            Controls.Add(toolbar);
        }

        public void SetItems(List<StartupItem> items)
        {
            _allItems.Clear();
            if (items != null) { _allItems.AddRange(items); }
            ApplyFilter();
        }

        private Panel BuildToolbar(
            out ComboBox filterBox,
            out ComboBox ownerFilterBox,
            out TextBox searchBox,
            out Label summaryLabel)
        {
            var bar = new Panel { Dock = DockStyle.Top, Height = 38, Width = 888, BackColor = BgDark };

            filterBox = CreateFilterCombo(0, 128, new object[] { "All", "Registry", "Startup Folder", "Scheduled Task" });
            ownerFilterBox = CreateFilterCombo(136, 106, new object[] { "All Owners", "Mine", "Other" });

            var searchLabel = new Label
            {
                Text = "Search:",
                Location = new Point(250, 8),
                AutoSize = true,
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.8f)
            };

            searchBox = new TextBox
            {
                Location = new Point(302, 6),
                Size = new Size(190, 24),
                BackColor = CardBg,
                ForeColor = TextMain,
                BorderStyle = BorderStyle.FixedSingle
            };
            searchBox.TextChanged += delegate { ApplyFilter(); };

            summaryLabel = new Label
            {
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(200, 24),
                Location = new Point(bar.Width - 200, 6),
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.8f)
            };

            bar.Controls.AddRange(new Control[] { filterBox, ownerFilterBox, searchLabel, searchBox, summaryLabel });
            return bar;
        }

        private ComboBox CreateFilterCombo(int left, int width, object[] items)
        {
            var combo = new ComboBox
            {
                Location = new Point(left, 5),
                Size = new Size(width, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = CardBg,
                ForeColor = TextMain,
                FlatStyle = FlatStyle.Flat
            };
            combo.Items.AddRange(items);
            combo.SelectedIndex = 0;
            combo.SelectedIndexChanged += delegate { ApplyFilter(); };
            return combo;
        }

        private DataGridView BuildGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = CardBg,
                GridColor = BorderCol,
                BorderStyle = BorderStyle.FixedSingle,
                AutoGenerateColumns = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 30,
                RowTemplate = { Height = 28 },
                EnableHeadersVisualStyles = false,
                ShowCellToolTips = true,
                ContextMenuStrip = BuildContextMenu()
            };
            EnableDoubleBuffering(grid);
            ApplyGridColors(grid);
            AddColumns(grid);
            grid.CellFormatting += HandleCellFormatting;
            grid.CellContentClick += HandleCellContentClick;
            grid.CellDoubleClick += HandleCellDoubleClick;
            grid.CellMouseDown += HandleCellMouseDown;
            grid.KeyDown += HandleGridKeyDown;
            return grid;
        }

        private ContextMenuStrip BuildContextMenu()
        {
            var menu = new ContextMenuStrip { BackColor = CardBg, ForeColor = TextMain };
            var copyCmd = new ToolStripMenuItem("Copy Command") { ForeColor = TextMain };
            copyCmd.Click += delegate { CopySelectedCommand(); };
            var copyName = new ToolStripMenuItem("Copy Name") { ForeColor = TextMain };
            copyName.Click += delegate { CopySelectedName(); };
            menu.Items.Add(copyCmd);
            menu.Items.Add(copyName);
            return menu;
        }

        private static void ApplyGridColors(DataGridView grid)
        {
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(42, 47, 58);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = TextMain;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 8.8f);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(42, 47, 58);
            grid.DefaultCellStyle.BackColor = CardBg;
            grid.DefaultCellStyle.ForeColor = TextMain;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(52, 68, 94);
            grid.DefaultCellStyle.SelectionForeColor = Color.White;
            grid.AlternatingRowsDefaultCellStyle.BackColor = RowAltBg;
        }

        private static void AddColumns(DataGridView grid)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "Status", Width = 74, ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ItemName", HeaderText = "Name", Width = 170, ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Owner", HeaderText = "Owner", Width = 90, ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Risk", HeaderText = "Risk", Width = 68, ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Source", HeaderText = "Source", Width = 104, ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Command", HeaderText = "Command", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 140, ReadOnly = true });
            grid.Columns.Add(new DataGridViewButtonColumn { Name = "Action", HeaderText = "Action", Width = 76, FlatStyle = FlatStyle.Flat });
        }

        private void ApplyFilter()
        {
            string category = _filterBox.SelectedItem == null ? "All" : _filterBox.SelectedItem.ToString();
            string ownerFilter = _ownerFilterBox.SelectedItem == null ? "All Owners" : _ownerFilterBox.SelectedItem.ToString();
            string query = (_searchBox.Text ?? string.Empty).Trim();
            int enabledCount = 0;

            _grid.SuspendLayout();
            _grid.Rows.Clear();
            foreach (StartupItem item in _allItems)
            {
                if (category != "All" && !string.Equals(item.Category, category, StringComparison.Ordinal)) { continue; }
                if (ownerFilter == "Mine" && !item.IsMine) { continue; }
                if (ownerFilter == "Other" && item.IsMine) { continue; }
                if (!MatchesQuery(item, query)) { continue; }

                int idx = _grid.Rows.Add(
                    item.IsEnabled ? "Enabled" : "Disabled",
                    item.Name,
                    item.OwnerLabel,
                    item.RiskLevel,
                    item.SourceLabel,
                    item.Command,
                    item.IsEnabled ? "Disable" : "Enable");
                DataGridViewRow row = _grid.Rows[idx];
                row.Tag = item;
                foreach (DataGridViewCell cell in row.Cells)
                {
                    cell.ToolTipText = item.TooltipText;
                }
                if (item.IsEnabled) { enabledCount++; }
            }
            _grid.ResumeLayout();
            _summaryLabel.Text = _grid.Rows.Count + " items (" + enabledCount + " enabled)";
        }

        private static bool MatchesQuery(StartupItem item, string query)
        {
            if (query.Length == 0) { return true; }
            return item.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                || item.OwnerLabel.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                || item.RiskLevel.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                || item.Command.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                || item.SourceLabel.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void HandleCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _grid.Rows.Count) { return; }
            var item = _grid.Rows[e.RowIndex].Tag as StartupItem;
            if (item == null) { return; }
            string colName = _grid.Columns[e.ColumnIndex].Name;
            if (colName == "Status")
            {
                e.CellStyle.ForeColor = item.IsEnabled ? GreenText : RedText;
                e.CellStyle.Font = StatusFont;
            }
            else if (colName == "Owner")
            {
                if (item.IsMine)
                {
                    e.CellStyle.ForeColor = MineText;
                    e.CellStyle.Font = StatusFont;
                }
                else
                {
                    e.CellStyle.ForeColor = TextMuted;
                }
            }
            else if (colName == "Risk")
            {
                e.CellStyle.Font = StatusFont;
                if (string.Equals(item.RiskLevel, "High", StringComparison.OrdinalIgnoreCase)) { e.CellStyle.ForeColor = RedText; }
                else if (string.Equals(item.RiskLevel, "Medium", StringComparison.OrdinalIgnoreCase)) { e.CellStyle.ForeColor = MineText; }
                else { e.CellStyle.ForeColor = GreenText; }
            }
            else if (colName == "Action")
            {
                e.CellStyle.BackColor = item.IsEnabled ? RedBtnBg : BlueBg;
                e.CellStyle.ForeColor = Color.White;
            }
        }

        private void HandleCellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || _grid.Columns[e.ColumnIndex].Name != "Action") { return; }
            TriggerRowToggle(e.RowIndex);
        }

        private void HandleCellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) { return; }
            string colName = _grid.Columns[e.ColumnIndex].Name;
            if (colName == "Action") { return; }
            if (colName == "Command")
            {
                CopyCommand(_grid.Rows[e.RowIndex].Tag as StartupItem);
                return;
            }
            TriggerRowToggle(e.RowIndex);
        }

        private void HandleCellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right || e.RowIndex < 0) { return; }
            _grid.ClearSelection();
            _grid.Rows[e.RowIndex].Selected = true;
        }

        private void HandleGridKeyDown(object sender, KeyEventArgs e)
        {
            if (!e.Control || e.KeyCode != Keys.C) { return; }
            CopySelectedCommand();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        private StartupItem GetSelectedItem()
        {
            if (_grid.SelectedRows.Count == 0) { return null; }
            return _grid.SelectedRows[0].Tag as StartupItem;
        }

        private void CopySelectedCommand()
        {
            CopyCommand(GetSelectedItem());
        }

        private void CopyCommand(StartupItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.Command)) { return; }
            try
            {
                Clipboard.SetText(item.Command);
                if (_onStatus != null) { _onStatus("Copied command for '" + item.Name + "'."); }
            }
            catch (ExternalException ex)
            {
                if (_onStatus != null) { _onStatus("Clipboard error: " + ex.Message); }
            }
        }

        private void CopySelectedName()
        {
            StartupItem item = GetSelectedItem();
            if (item == null || string.IsNullOrEmpty(item.Name)) { return; }
            try
            {
                Clipboard.SetText(item.Name);
                if (_onStatus != null) { _onStatus("Copied name for '" + item.Name + "'."); }
            }
            catch (ExternalException ex)
            {
                if (_onStatus != null) { _onStatus("Clipboard error: " + ex.Message); }
            }
        }

        private void TriggerRowToggle(int rowIndex)
        {
            var item = _grid.Rows[rowIndex].Tag as StartupItem;
            if (item != null && _onToggle != null) { _onToggle(item); }
        }

        private static void EnableDoubleBuffering(Control control)
        {
            PropertyInfo prop = typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
            if (prop != null) { prop.SetValue(control, true, null); }
        }
    }
}
