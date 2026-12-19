using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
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
        private static readonly Color BlueBg = Color.FromArgb(47, 129, 247);
        private static readonly Font StatusFont = new Font("Segoe UI Semibold", 8.6f);

        private readonly Action<StartupItem> _onToggle;
        private readonly List<StartupItem> _allItems = new List<StartupItem>();
        private readonly ComboBox _filterBox;
        private readonly TextBox _searchBox;
        private readonly Label _summaryLabel;
        private readonly DataGridView _grid;

        public StartupPanel(Action<StartupItem> onToggle)
        {
            _onToggle = onToggle;
            BackColor = BgDark;
            Dock = DockStyle.Fill;

            var toolbar = BuildToolbar(out _filterBox, out _searchBox, out _summaryLabel);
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

        private Panel BuildToolbar(out ComboBox filterBox, out TextBox searchBox, out Label summaryLabel)
        {
            var bar = new Panel { Dock = DockStyle.Top, Height = 38, Width = 748, BackColor = BgDark };

            filterBox = new ComboBox
            {
                Location = new Point(0, 5),
                Size = new Size(140, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = CardBg,
                ForeColor = TextMain,
                FlatStyle = FlatStyle.Flat
            };
            filterBox.Items.AddRange(new object[] { "All", "Registry", "Startup Folder", "Scheduled Task" });
            filterBox.SelectedIndex = 0;
            filterBox.SelectedIndexChanged += delegate { ApplyFilter(); };

            var searchLabel = new Label
            {
                Text = "Search:",
                Location = new Point(152, 8),
                AutoSize = true,
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.8f)
            };

            searchBox = new TextBox
            {
                Location = new Point(206, 6),
                Size = new Size(220, 24),
                BackColor = CardBg,
                ForeColor = TextMain,
                BorderStyle = BorderStyle.FixedSingle
            };
            searchBox.TextChanged += delegate { ApplyFilter(); };

            summaryLabel = new Label
            {
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(260, 24),
                Location = new Point(bar.Width - 260, 6),
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.8f)
            };

            bar.Controls.AddRange(new Control[] { filterBox, searchLabel, searchBox, summaryLabel });
            return bar;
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
                ShowCellToolTips = true
            };
            EnableDoubleBuffering(grid);
            ApplyGridColors(grid);
            AddColumns(grid);
            grid.CellFormatting += HandleCellFormatting;
            grid.CellContentClick += HandleCellContentClick;
            grid.CellDoubleClick += HandleCellDoubleClick;
            return grid;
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
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "Status", Width = 78, ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ItemName", HeaderText = "Name", Width = 180, ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Source", HeaderText = "Source", Width = 110, ReadOnly = true });
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Command", HeaderText = "Command", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 140, ReadOnly = true });
            grid.Columns.Add(new DataGridViewButtonColumn { Name = "Action", HeaderText = "Action", Width = 76, FlatStyle = FlatStyle.Flat });
        }

        private void ApplyFilter()
        {
            string category = _filterBox.SelectedItem == null ? "All" : _filterBox.SelectedItem.ToString();
            string query = (_searchBox.Text ?? string.Empty).Trim();
            int enabledCount = 0;

            _grid.SuspendLayout();
            _grid.Rows.Clear();
            foreach (StartupItem item in _allItems)
            {
                if (category != "All" && !string.Equals(item.Category, category, StringComparison.Ordinal)) { continue; }
                if (!MatchesQuery(item, query)) { continue; }
                int idx = _grid.Rows.Add(
                    item.IsEnabled ? "Enabled" : "Disabled",
                    item.Name,
                    item.SourceLabel,
                    item.Command,
                    item.IsEnabled ? "Disable" : "Enable");
                DataGridViewRow row = _grid.Rows[idx];
                row.Tag = item;
                row.Cells["Command"].ToolTipText = item.Command;
                if (item.IsEnabled) { enabledCount++; }
            }
            _grid.ResumeLayout();
            _summaryLabel.Text = _grid.Rows.Count + " items (" + enabledCount + " enabled)";
        }

        private static bool MatchesQuery(StartupItem item, string query)
        {
            if (query.Length == 0) { return true; }
            return item.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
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
            else if (colName == "Action")
            {
                e.CellStyle.BackColor = item.IsEnabled ? Color.FromArgb(62, 68, 82) : BlueBg;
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
            if (e.RowIndex < 0 || _grid.Columns[e.ColumnIndex].Name == "Action") { return; }
            TriggerRowToggle(e.RowIndex);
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
