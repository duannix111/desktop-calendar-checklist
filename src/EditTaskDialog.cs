using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace DesktopCalendarTodo
{
    public class ThemePalette
    {
        public bool IsDark;
        public Color CardBaseColor;
        public Brush CardBorder;
        public Brush TextPrimary;
        public Brush TextSecondary;
        public Brush TextMuted;
        public Brush Accent;
        public Brush AccentHover;
        public Brush AccentSoftBg;
        public Brush RoutineBadgeBg;
        public Brush RoutineBadgeFg;
        public Brush TodayBadgeBg;
        public Brush CellHoverBg;
        public Brush ItemBg;
        public Brush ItemHoverBg;
        public Brush InputBg;
        public Brush UrgentBrush;
        public Brush ImportantBrush;
        public Brush NormalBrush;
        public Brush DoneBrush;

        public static ThemePalette Create(bool dark)
        {
            ThemePalette p = new ThemePalette();
            p.IsDark = dark;
            p.UrgentBrush = BrushFromHex("#F87171");
            p.ImportantBrush = BrushFromHex("#FBBF24");
            p.NormalBrush = BrushFromHex("#60A5FA");
            p.DoneBrush = BrushFromHex("#34D399");

            if (dark)
            {
                // 暖炭灰（与浅色纸张同一色相，避免冷蓝色调割裂）
                p.CardBaseColor = Color.FromRgb(33, 31, 28);
                p.CardBorder = BrushFromHex("#3D3934");
                p.TextPrimary = BrushFromHex("#EDE7DB");
                p.TextSecondary = BrushFromHex("#A39A8C");
                p.TextMuted = BrushFromHex("#6E675D");
                p.Accent = BrushFromHex("#E0885F");
                p.AccentHover = BrushFromHex("#EBA07D");
                p.AccentSoftBg = BrushFromHex("#2BE0885F");
                p.RoutineBadgeBg = BrushFromHex("#00000000");
                p.RoutineBadgeFg = BrushFromHex("#A39A8C");
                p.TodayBadgeBg = BrushFromHex("#E0885F");
                p.CellHoverBg = BrushFromHex("#14FFFFFF");
                p.ItemBg = BrushFromHex("#00000000");
                p.ItemHoverBg = BrushFromHex("#0EFFFFFF");
                p.InputBg = BrushFromHex("#FF2A2724");
                p.DoneBrush = BrushFromHex("#8FB085");
                p.UrgentBrush = BrushFromHex("#E06A5A");
                p.ImportantBrush = BrushFromHex("#E2AE52");
                p.NormalBrush = BrushFromHex("#7D766C");
            }
            else
            {
                // 护眼浅黄色（暖米黄纸张质感，低蓝光易阅读）
                p.CardBaseColor = Color.FromRgb(250, 246, 236);
                p.CardBorder = BrushFromHex("#E4DBC8");
                p.TextPrimary = BrushFromHex("#2E2A24");
                p.TextSecondary = BrushFromHex("#857A6C");
                p.TextMuted = BrushFromHex("#BAB0A0");
                p.Accent = BrushFromHex("#B5563A");
                p.AccentHover = BrushFromHex("#9C4730");
                p.AccentSoftBg = BrushFromHex("#1CB5563A");
                p.RoutineBadgeBg = BrushFromHex("#00000000");
                p.RoutineBadgeFg = BrushFromHex("#857A6C");
                p.TodayBadgeBg = BrushFromHex("#B5563A");
                p.CellHoverBg = BrushFromHex("#0F5A4630");
                p.ItemBg = BrushFromHex("#00FFFFFF");
                p.ItemHoverBg = BrushFromHex("#0B5A4630");
                p.InputBg = BrushFromHex("#FFFFFDF8");
                p.DoneBrush = BrushFromHex("#8AA67F");
                p.UrgentBrush = BrushFromHex("#C9473A");
                p.ImportantBrush = BrushFromHex("#D69A32");
                p.NormalBrush = BrushFromHex("#B7AE9F");
            }
            return p;
        }

        public static SolidColorBrush BrushFromHex(string hex)
        {
            SolidColorBrush b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
            b.Freeze();
            return b;
        }
    }

    internal static class DialogUiHelper
    {
        public static Border CreateDialogShell(ThemePalette palette, out Grid rootGrid)
        {
            Color bgCol = Color.FromArgb(255, palette.CardBaseColor.R, palette.CardBaseColor.G, palette.CardBaseColor.B);
            Border outer = new Border
            {
                CornerRadius = new CornerRadius(14),
                Background = new SolidColorBrush(bgCol),
                BorderBrush = palette.CardBorder,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(18, 14, 18, 16),
                Margin = new Thickness(8)
            };
            outer.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 16,
                ShadowDepth = 4,
                Opacity = 0.35,
                Color = Colors.Black
            };

            rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            outer.Child = rootGrid;
            return outer;
        }

        public static TextBlock CreateLabel(string text, ThemePalette p)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 12,
                Foreground = p.TextSecondary
            };
        }

        public static TextBox CreateTextBox(string text, ThemePalette p)
        {
            return new TextBox
            {
                Text = text ?? "",
                FontSize = 13,
                Height = 30,
                Padding = new Thickness(8, 0, 8, 0),
                VerticalContentAlignment = VerticalAlignment.Center,
                Foreground = p.TextPrimary,
                CaretBrush = p.TextPrimary,
                Background = p.InputBg,
                BorderBrush = p.CardBorder,
                BorderThickness = new Thickness(1)
            };
        }

        public static Button CreatePillButton(string text, Brush fg, Brush bg, double w, double h)
        {
            Button b = new Button
            {
                Height = h,
                Cursor = Cursors.Hand,
                Background = bg,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(10, 0, 10, 0)
            };
            if (!double.IsNaN(w)) b.Width = w;
            string xaml = @"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
    <Border x:Name='bd' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
            CornerRadius='7' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'>
        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
    </Border>
    <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='bd' Property='Opacity' Value='0.85'/>
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>";
            b.Template = (ControlTemplate)XamlReader.Parse(xaml);
            b.Content = new TextBlock
            {
                Text = text,
                Foreground = fg,
                FontSize = 12.5,
                FontWeight = FontWeights.Medium
            };
            return b;
        }

        public static bool ValidateTimeString(string raw, out string normalized)
        {
            normalized = (raw ?? "").Trim()
                .Replace("：", ":")
                .Replace("～", "-")
                .Replace("~", "-")
                .Replace("—", "-")
                .Replace("－", "-");
            if (string.IsNullOrEmpty(normalized)) return true;

            // 支持单点时间 "14:30" 或持续时段 "14:30-16:00"
            Regex rxRange = new Regex(@"^([01]?\d|2[0-3]):([0-5]\d)\s*-\s*([01]?\d|2[0-3]):([0-5]\d)$");
            Match mr = rxRange.Match(normalized);
            if (mr.Success)
            {
                string s = int.Parse(mr.Groups[1].Value).ToString("D2") + ":" + mr.Groups[2].Value;
                string e = int.Parse(mr.Groups[3].Value).ToString("D2") + ":" + mr.Groups[4].Value;
                normalized = s + "-" + e;
                return true;
            }

            Regex rx = new Regex(@"^([01]?\d|2[0-3]):([0-5]\d)$");
            Match m = rx.Match(normalized);
            if (!m.Success) return false;
            normalized = int.Parse(m.Groups[1].Value).ToString("D2") + ":" + m.Groups[2].Value;
            return true;
        }
    }

    /// <summary>
    /// 功能1弹窗：新建 / 编辑【周期日常任务】（每天、隔一天/每N天、工作日、周末、每周指定星期几、每月几号）
    /// </summary>
    public class RoutineEditDialog : Window
    {
        private readonly RoutineRule _rule;
        private readonly ThemePalette _palette;
        private readonly bool _isNew;

        private TextBox _txtTitle;
        private string _selectedRuleType;
        private Button[] _ruleTypeBtns;
        private readonly string[] _ruleTypeCodes = { "daily", "interval", "workdays", "weekends", "weekly", "monthly" };
        private readonly string[] _ruleTypeNames = { "每天", "隔一天/每N天", "工作日", "周末", "每周几", "每月几号" };

        private StackPanel _panelInterval;
        private TextBox _txtIntervalDays;
        private TextBox _txtStartDate;
        private TextBox _txtDurationDays;
        private TextBlock _lblDurationPreview;

        private StackPanel _panelWeekly;
        private bool[] _weekSelected = new bool[8]; // 1..7
        private Button[] _weekDayBtns = new Button[8];

        private StackPanel _panelMonthly;
        private TextBox _txtMonthDay;

        private TextBox _txtTime;
        private ComboBox _cmbPriority;
        private CheckBox _chkEnabled;
        private TextBox _txtNote;

        public bool Saved { get; private set; }
        public bool Deleted { get; private set; }

        public RoutineEditDialog(RoutineRule rule, ThemePalette palette, Window owner, bool isNew)
        {
            _rule = rule;
            _palette = palette;
            _isNew = isNew;
            _selectedRuleType = string.IsNullOrEmpty(rule.RuleType) ? "daily" : rule.RuleType;

            if (rule.WeekDays != null)
            {
                foreach (int d in rule.WeekDays)
                {
                    if (d >= 1 && d <= 7) _weekSelected[d] = true;
                }
            }
            if (!_weekSelected.Skip(1).Any(x => x)) _weekSelected[1] = true;

            Title = isNew ? "新增周期日常任务" : "编辑周期日常任务";
            Width = 415;
            Height = 560;
            WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
            if (owner != null && owner.IsVisible) Owner = owner;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            FontFamily = new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");

            Grid root;
            Border shell = DialogUiHelper.CreateDialogShell(palette, out root);

            // Header
            DockPanel header = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            header.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) DragMove();
            };
            Button btnClose = DialogUiHelper.CreatePillButton("✕", palette.TextSecondary, Brushes.Transparent, 28, 26);
            btnClose.Click += delegate { Close(); };
            DockPanel.SetDock(btnClose, Dock.Right);
            header.Children.Add(btnClose);
            header.Children.Add(new TextBlock
            {
                Text = isNew ? "新增周期任务" : "编辑周期任务",
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = palette.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            // Form
            StackPanel form = new StackPanel();
            form.Children.Add(DialogUiHelper.CreateLabel("日常任务内容", palette));
            _txtTitle = DialogUiHelper.CreateTextBox(rule.Title, palette);
            _txtTitle.Margin = new Thickness(0, 4, 0, 10);
            form.Children.Add(_txtTitle);

            form.Children.Add(DialogUiHelper.CreateLabel("重复规律", palette));
            UniformGrid typeGrid = new UniformGrid { Columns = 3, Rows = 2, Margin = new Thickness(0, 4, 0, 8) };
            _ruleTypeBtns = new Button[_ruleTypeCodes.Length];
            for (int i = 0; i < _ruleTypeCodes.Length; i++)
            {
                int idx = i;
                Button b = DialogUiHelper.CreatePillButton(_ruleTypeNames[i], palette.TextPrimary, palette.CellHoverBg, double.NaN, 29);
                b.Margin = new Thickness(2);
                b.Click += delegate
                {
                    _selectedRuleType = _ruleTypeCodes[idx];
                    RefreshRuleSubPanels();
                };
                _ruleTypeBtns[i] = b;
                typeGrid.Children.Add(b);
            }
            form.Children.Add(typeGrid);

            // Dynamic Sub-Panel 1: Interval (隔一天 / 每N天)
            _panelInterval = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            WrapPanel intRow = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            intRow.Children.Add(new TextBlock { Text = "每隔 ", Foreground = palette.TextPrimary, VerticalAlignment = VerticalAlignment.Center, FontSize = 12.5 });
            _txtIntervalDays = DialogUiHelper.CreateTextBox(Math.Max(2, rule.IntervalDays).ToString(), palette);
            _txtIntervalDays.Width = 46;
            _txtIntervalDays.TextAlignment = TextAlignment.Center;
            intRow.Children.Add(_txtIntervalDays);
            intRow.Children.Add(new TextBlock { Text = " 天进行一次（填 2 即隔一天）", Foreground = palette.TextSecondary, VerticalAlignment = VerticalAlignment.Center, FontSize = 12 });
            _panelInterval.Children.Add(intRow);
            form.Children.Add(_panelInterval);

            // Dynamic Sub-Panel 2: Weekly (周一..周日 可单选或多选)
            _panelWeekly = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            _panelWeekly.Children.Add(DialogUiHelper.CreateLabel("点击选择星期几（可单选如“周一”，也可多选）：", palette));
            UniformGrid wkGrid = new UniformGrid { Columns = 7, Margin = new Thickness(0, 4, 0, 0) };
            string[] wkLabels = { "", "一", "二", "三", "四", "五", "六", "日" };
            for (int d = 1; d <= 7; d++)
            {
                int dayNum = d;
                Button wb = DialogUiHelper.CreatePillButton("周" + wkLabels[d], palette.TextPrimary, palette.CellHoverBg, double.NaN, 28);
                wb.Margin = new Thickness(1.5, 0, 1.5, 0);
                wb.Padding = new Thickness(2, 0, 2, 0);
                wb.Click += delegate
                {
                    _weekSelected[dayNum] = !_weekSelected[dayNum];
                    RefreshWeekdayButtons();
                };
                _weekDayBtns[d] = wb;
                wkGrid.Children.Add(wb);
            }
            _panelWeekly.Children.Add(wkGrid);
            form.Children.Add(_panelWeekly);

            // Dynamic Sub-Panel 3: Monthly (每月几号)
            _panelMonthly = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            _panelMonthly.Children.Add(new TextBlock { Text = "每月第 ", Foreground = palette.TextPrimary, VerticalAlignment = VerticalAlignment.Center, FontSize = 12.5 });
            _txtMonthDay = DialogUiHelper.CreateTextBox(Math.Max(1, Math.Min(31, rule.MonthDay)).ToString(), palette);
            _txtMonthDay.Width = 52;
            _txtMonthDay.TextAlignment = TextAlignment.Center;
            _panelMonthly.Children.Add(_txtMonthDay);
            _panelMonthly.Children.Add(new TextBlock { Text = " 号执行 (1~31)", Foreground = palette.TextSecondary, VerticalAlignment = VerticalAlignment.Center, FontSize = 12 });
            form.Children.Add(_panelMonthly);

            // 通用：开始日期 + 持续时间（天数自己填，留空或0表示长期有效）
            Grid rowDur = new Grid { Margin = new Thickness(0, 2, 0, 4) };
            rowDur.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rowDur.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            rowDur.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel spStart = new StackPanel();
            spStart.Children.Add(DialogUiHelper.CreateLabel("开始日期 (YYYY-MM-DD)", palette));
            _txtStartDate = DialogUiHelper.CreateTextBox(string.IsNullOrEmpty(rule.StartDate) ? DateTime.Today.ToString("yyyy-MM-dd") : rule.StartDate, palette);
            _txtStartDate.Margin = new Thickness(0, 4, 0, 0);
            spStart.Children.Add(_txtStartDate);
            Grid.SetColumn(spStart, 0);
            rowDur.Children.Add(spStart);

            StackPanel spDur = new StackPanel();
            spDur.Children.Add(DialogUiHelper.CreateLabel("持续天数（自己填，留空=长期）", palette));
            int initDurDays = rule.DurationDays;
            if (initDurDays <= 0 && !string.IsNullOrEmpty(rule.EndDate))
            {
                DateTime s0, e0;
                if (DateTime.TryParse(rule.StartDate, out s0) && DateTime.TryParse(rule.EndDate, out e0) && e0 >= s0)
                {
                    initDurDays = (e0.Date - s0.Date).Days + 1;
                }
            }
            _txtDurationDays = DialogUiHelper.CreateTextBox(initDurDays > 0 ? initDurDays.ToString() : "", palette);
            _txtDurationDays.Margin = new Thickness(0, 4, 0, 0);
            spDur.Children.Add(_txtDurationDays);
            Grid.SetColumn(spDur, 2);
            rowDur.Children.Add(spDur);
            form.Children.Add(rowDur);

            DockPanel durHelperRow = new DockPanel { Margin = new Thickness(0, 2, 0, 8) };
            _lblDurationPreview = new TextBlock
            {
                FontSize = 11.5,
                Foreground = palette.Accent,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(_lblDurationPreview, Dock.Right);
            durHelperRow.Children.Add(_lblDurationPreview);

            WrapPanel durChips = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            AddRoutineDurChip(durChips, "长期", 0);
            AddRoutineDurChip(durChips, "7天", 7);
            AddRoutineDurChip(durChips, "14天", 14);
            AddRoutineDurChip(durChips, "30天", 30);
            durHelperRow.Children.Add(durChips);
            form.Children.Add(durHelperRow);

            _txtStartDate.TextChanged += delegate { UpdateDurationPreview(); };
            _txtDurationDays.TextChanged += delegate { UpdateDurationPreview(); };

            // Time + Priority Row
            Grid rowTimePri = new Grid { Margin = new Thickness(0, 2, 0, 8) };
            rowTimePri.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
            rowTimePri.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            rowTimePri.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel spTime = new StackPanel();
            spTime.Children.Add(DialogUiHelper.CreateLabel("时间/时段（如 09:00 或 09:00-10:30）", palette));
            _txtTime = DialogUiHelper.CreateTextBox(rule.Time, palette);
            _txtTime.Margin = new Thickness(0, 4, 0, 0);
            spTime.Children.Add(_txtTime);
            Grid.SetColumn(spTime, 0);
            rowTimePri.Children.Add(spTime);

            StackPanel spPri = new StackPanel();
            spPri.Children.Add(DialogUiHelper.CreateLabel("重要程度", palette));
            _cmbPriority = new ComboBox
            {
                Margin = new Thickness(0, 4, 0, 0),
                Height = 30,
                FontSize = 12.5,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _cmbPriority.Items.Add("普通");
            _cmbPriority.Items.Add("重要");
            _cmbPriority.Items.Add("紧急");
            _cmbPriority.SelectedIndex = Math.Max(0, Math.Min(2, rule.Priority));
            spPri.Children.Add(_cmbPriority);
            Grid.SetColumn(spPri, 2);
            rowTimePri.Children.Add(spPri);
            form.Children.Add(rowTimePri);

            // Note + Enabled
            form.Children.Add(DialogUiHelper.CreateLabel("备注说明（可选）", palette));
            _txtNote = DialogUiHelper.CreateTextBox(rule.Note, palette);
            _txtNote.Margin = new Thickness(0, 4, 0, 8);
            form.Children.Add(_txtNote);

            _chkEnabled = new CheckBox
            {
                Content = "启用该日常任务（取消勾选可暂时停用而不删除）",
                IsChecked = rule.Enabled,
                Foreground = palette.TextSecondary,
                FontSize = 12
            };
            form.Children.Add(_chkEnabled);

            Grid.SetRow(form, 1);
            root.Children.Add(form);

            // Footer
            DockPanel footer = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
            if (!isNew)
            {
                Button btnDel = DialogUiHelper.CreatePillButton("删除规律", palette.UrgentBrush, Brushes.Transparent, 76, 32);
                btnDel.Click += delegate
                {
                    if (MessageBox.Show(this, "确定彻底删除这条周期日常规律吗？", "确认删除", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        Deleted = true;
                        Close();
                    }
                };
                DockPanel.SetDock(btnDel, Dock.Left);
                footer.Children.Add(btnDel);
            }

            StackPanel rightBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button btnCancel = DialogUiHelper.CreatePillButton("取消", palette.TextSecondary, palette.CellHoverBg, 68, 32);
            btnCancel.Margin = new Thickness(0, 0, 8, 0);
            btnCancel.Click += delegate { Close(); };

            Button btnSave = DialogUiHelper.CreatePillButton("保存日常", Brushes.White, palette.Accent, 86, 32);
            btnSave.Click += delegate { SaveAndClose(); };

            rightBtns.Children.Add(btnCancel);
            rightBtns.Children.Add(btnSave);
            footer.Children.Add(rightBtns);

            Grid.SetRow(footer, 2);
            root.Children.Add(footer);

            Content = shell;
            RefreshRuleSubPanels();
            RefreshWeekdayButtons();
            UpdateDurationPreview();

            Loaded += delegate { _txtTitle.Focus(); _txtTitle.SelectAll(); };
            KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); };
        }

        private void AddRoutineDurChip(Panel host, string label, int days)
        {
            Button chip = DialogUiHelper.CreatePillButton(label, _palette.TextSecondary, _palette.CellHoverBg, double.NaN, 22);
            chip.Margin = new Thickness(0, 0, 4, 0);
            chip.Padding = new Thickness(7, 0, 7, 0);
            chip.Click += delegate
            {
                _txtDurationDays.Text = days <= 0 ? "" : days.ToString();
            };
            host.Children.Add(chip);
        }

        private void UpdateDurationPreview()
        {
            if (_lblDurationPreview == null) return;
            string rawDur = (_txtDurationDays.Text ?? "").Trim();
            if (string.IsNullOrEmpty(rawDur) || rawDur == "0")
            {
                _lblDurationPreview.Text = "长期有效";
                return;
            }
            int d;
            DateTime sdt;
            if (int.TryParse(rawDur, out d) && d > 0 && DateTime.TryParse((_txtStartDate.Text ?? "").Trim(), out sdt))
            {
                DateTime edt = sdt.AddDays(d - 1);
                _lblDurationPreview.Text = string.Format("至 {0:MM-dd}（共{1}天）", edt, d);
            }
            else
            {
                _lblDurationPreview.Text = "请输入正整数天数";
            }
        }

        private void RefreshRuleSubPanels()
        {
            for (int i = 0; i < _ruleTypeCodes.Length; i++)
            {
                bool active = (_ruleTypeCodes[i] == _selectedRuleType);
                _ruleTypeBtns[i].Background = active ? _palette.Accent : _palette.CellHoverBg;
                TextBlock tb = _ruleTypeBtns[i].Content as TextBlock;
                if (tb != null) tb.Foreground = active ? Brushes.White : _palette.TextPrimary;
            }

            _panelInterval.Visibility = (_selectedRuleType == "interval") ? Visibility.Visible : Visibility.Collapsed;
            _panelWeekly.Visibility = (_selectedRuleType == "weekly") ? Visibility.Visible : Visibility.Collapsed;
            _panelMonthly.Visibility = (_selectedRuleType == "monthly") ? Visibility.Visible : Visibility.Collapsed;
        }

        private void RefreshWeekdayButtons()
        {
            for (int d = 1; d <= 7; d++)
            {
                bool active = _weekSelected[d];
                _weekDayBtns[d].Background = active ? _palette.Accent : _palette.CellHoverBg;
                TextBlock tb = _weekDayBtns[d].Content as TextBlock;
                if (tb != null) tb.Foreground = active ? Brushes.White : _palette.TextPrimary;
            }
        }

        private void SaveAndClose()
        {
            string title = (_txtTitle.Text ?? "").Trim();
            if (string.IsNullOrEmpty(title))
            {
                MessageBox.Show(this, "请填写日常任务内容。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string normTime;
            if (!DialogUiHelper.ValidateTimeString(_txtTime.Text, out normTime))
            {
                MessageBox.Show(this, "时间格式请填 HH:mm（如 08:30）或时间段（如 08:30-10:00），留空表示不提醒。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            DateTime startDt;
            if (!DateTime.TryParse((_txtStartDate.Text ?? "").Trim(), out startDt))
            {
                MessageBox.Show(this, "请输入有效的开始日期，格式如 2026-12-08。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            int durDays = 0;
            string rawDur = (_txtDurationDays.Text ?? "").Trim();
            if (!string.IsNullOrEmpty(rawDur))
            {
                if (!int.TryParse(rawDur, out durDays) || durDays < 0 || durDays > 3650)
                {
                    MessageBox.Show(this, "持续天数请填写正整数（或留空 / 填 0 表示长期有效）。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }

            if (_selectedRuleType == "interval")
            {
                int step;
                if (!int.TryParse((_txtIntervalDays.Text ?? "").Trim(), out step) || step < 2 || step > 365)
                {
                    MessageBox.Show(this, "间隔天数请输入 2 ~ 365 之间的整数（隔一天请填 2）。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                _rule.IntervalDays = step;
            }
            else if (_selectedRuleType == "weekly")
            {
                List<int> days = new List<int>();
                for (int d = 1; d <= 7; d++)
                {
                    if (_weekSelected[d]) days.Add(d);
                }
                if (days.Count == 0)
                {
                    MessageBox.Show(this, "请至少选择一个星期几（例如周一）。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                _rule.WeekDays = days;
            }
            else if (_selectedRuleType == "monthly")
            {
                int md;
                if (!int.TryParse((_txtMonthDay.Text ?? "").Trim(), out md) || md < 1 || md > 31)
                {
                    MessageBox.Show(this, "每月几号请输入 1 ~ 31 之间的数字。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                _rule.MonthDay = md;
            }

            _rule.Title = title;
            _rule.RuleType = _selectedRuleType;
            _rule.StartDate = startDt.ToString("yyyy-MM-dd");
            _rule.DurationDays = durDays;
            _rule.EndDate = durDays > 0 ? startDt.AddDays(durDays - 1).ToString("yyyy-MM-dd") : "";
            if (_rule.Time != normTime) _rule.LastRemindedDate = "";
            _rule.Time = normTime;
            _rule.Priority = _cmbPriority.SelectedIndex;
            _rule.Note = (_txtNote.Text ?? "").Trim();
            _rule.Enabled = (_chkEnabled.IsChecked == true);

            Saved = true;
            Close();
        }
    }

    /// <summary>
    /// 功能2弹窗：新建 / 编辑【临时写入某天要干的工作】
    /// </summary>
    public class TempTaskEditDialog : Window
    {
        private readonly TempTask _task;
        private readonly ThemePalette _palette;

        private TextBox _txtTitle;
        private DatePicker _datePicker;
        private TextBox _txtDurationDays;
        private TextBlock _lblTempDurPreview;
        private TextBox _txtTime;
        private ComboBox _cmbPriority;
        private TextBox _txtNote;

        public bool Saved { get; private set; }
        public bool Deleted { get; private set; }

        public TempTaskEditDialog(TempTask task, ThemePalette palette, Window owner, bool isNew)
        {
            _task = task;
            _palette = palette;

            Title = isNew ? "写入某天临时任务" : "编辑临时任务";
            Width = 395;
            Height = 475;
            WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
            if (owner != null && owner.IsVisible) Owner = owner;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            FontFamily = new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");

            Grid root;
            Border shell = DialogUiHelper.CreateDialogShell(palette, out root);

            // Header
            DockPanel header = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            header.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) DragMove();
            };
            Button btnClose = DialogUiHelper.CreatePillButton("✕", palette.TextSecondary, Brushes.Transparent, 28, 26);
            btnClose.Click += delegate { Close(); };
            DockPanel.SetDock(btnClose, Dock.Right);
            header.Children.Add(btnClose);
            header.Children.Add(new TextBlock
            {
                Text = isNew ? "新增某天任务" : "编辑某天任务",
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = palette.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            // Form
            StackPanel form = new StackPanel();
            form.Children.Add(DialogUiHelper.CreateLabel("要干的工作内容", palette));
            _txtTitle = DialogUiHelper.CreateTextBox(task.Title, palette);
            _txtTitle.Margin = new Thickness(0, 4, 0, 10);
            form.Children.Add(_txtTitle);

            form.Children.Add(DialogUiHelper.CreateLabel("安排在哪一天执行", palette));
            DateTime initDate;
            if (!DateTime.TryParse(task.Date, out initDate)) initDate = DateTime.Today;

            _datePicker = new DatePicker
            {
                SelectedDate = initDate,
                Height = 30,
                Margin = new Thickness(0, 4, 0, 6),
                FontSize = 12.5,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            form.Children.Add(_datePicker);

            // Quick date shortcuts
            WrapPanel quickDates = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            AddQuickDateChip(quickDates, "今天", DateTime.Today);
            AddQuickDateChip(quickDates, "明天", DateTime.Today.AddDays(1));
            AddQuickDateChip(quickDates, "后天", DateTime.Today.AddDays(2));
            int daysUntilNextMon = ((int)DayOfWeek.Monday - (int)DateTime.Today.DayOfWeek + 7) % 7;
            if (daysUntilNextMon == 0) daysUntilNextMon = 7;
            AddQuickDateChip(quickDates, "下周一", DateTime.Today.AddDays(daysUntilNextMon));
            AddQuickDateChip(quickDates, "一周后", DateTime.Today.AddDays(7));
            form.Children.Add(quickDates);

            // 持续天数（自己填，默认1天；>1天则连续几天都出现在清单和日历里）
            Grid rowDur = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            rowDur.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            rowDur.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            rowDur.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel spDurInput = new StackPanel();
            spDurInput.Children.Add(DialogUiHelper.CreateLabel("持续天数（自己填）", palette));
            _txtDurationDays = DialogUiHelper.CreateTextBox(Math.Max(1, task.DurationDays).ToString(), palette);
            _txtDurationDays.Margin = new Thickness(0, 4, 0, 0);
            _txtDurationDays.TextAlignment = TextAlignment.Center;
            spDurInput.Children.Add(_txtDurationDays);
            Grid.SetColumn(spDurInput, 0);
            rowDur.Children.Add(spDurInput);

            StackPanel spDurChips = new StackPanel();
            _lblTempDurPreview = new TextBlock
            {
                FontSize = 11.5,
                Foreground = palette.Accent,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            spDurChips.Children.Add(_lblTempDurPreview);
            WrapPanel durChips = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            AddTempDurChip(durChips, "1天", 1);
            AddTempDurChip(durChips, "3天", 3);
            AddTempDurChip(durChips, "5天", 5);
            AddTempDurChip(durChips, "7天", 7);
            spDurChips.Children.Add(durChips);
            Grid.SetColumn(spDurChips, 2);
            rowDur.Children.Add(spDurChips);
            form.Children.Add(rowDur);

            _datePicker.SelectedDateChanged += delegate { UpdateTempDurPreview(); };
            _txtDurationDays.TextChanged += delegate { UpdateTempDurPreview(); };

            Grid rowTimePri = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            rowTimePri.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });
            rowTimePri.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            rowTimePri.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel spTime = new StackPanel();
            spTime.Children.Add(DialogUiHelper.CreateLabel("时间/时段（如 14:30 或 14:30-16:00）", palette));
            _txtTime = DialogUiHelper.CreateTextBox(task.Time, palette);
            _txtTime.Margin = new Thickness(0, 4, 0, 0);
            spTime.Children.Add(_txtTime);
            Grid.SetColumn(spTime, 0);
            rowTimePri.Children.Add(spTime);

            StackPanel spPri = new StackPanel();
            spPri.Children.Add(DialogUiHelper.CreateLabel("重要程度", palette));
            _cmbPriority = new ComboBox
            {
                Margin = new Thickness(0, 4, 0, 0),
                Height = 30,
                FontSize = 12.5,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _cmbPriority.Items.Add("普通");
            _cmbPriority.Items.Add("重要");
            _cmbPriority.Items.Add("紧急");
            _cmbPriority.SelectedIndex = Math.Max(0, Math.Min(2, task.Priority));
            spPri.Children.Add(_cmbPriority);
            Grid.SetColumn(spPri, 2);
            rowTimePri.Children.Add(spPri);
            form.Children.Add(rowTimePri);

            form.Children.Add(DialogUiHelper.CreateLabel("备注说明（可选）", palette));
            _txtNote = DialogUiHelper.CreateTextBox(task.Note, palette);
            _txtNote.Margin = new Thickness(0, 4, 0, 0);
            form.Children.Add(_txtNote);

            Grid.SetRow(form, 1);
            root.Children.Add(form);

            // Footer
            DockPanel footer = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
            if (!isNew)
            {
                Button btnDel = DialogUiHelper.CreatePillButton("删除任务", palette.UrgentBrush, Brushes.Transparent, 76, 32);
                btnDel.Click += delegate
                {
                    if (MessageBox.Show(this, "确定删除这条任务吗？（注：如果只是做完了，建议点击清单里的[划去]按钮保留记录）", "确认删除", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        Deleted = true;
                        Close();
                    }
                };
                DockPanel.SetDock(btnDel, Dock.Left);
                footer.Children.Add(btnDel);
            }

            StackPanel rightBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button btnCancel = DialogUiHelper.CreatePillButton("取消", palette.TextSecondary, palette.CellHoverBg, 68, 32);
            btnCancel.Margin = new Thickness(0, 0, 8, 0);
            btnCancel.Click += delegate { Close(); };

            Button btnSave = DialogUiHelper.CreatePillButton("保存任务", Brushes.White, palette.Accent, 86, 32);
            btnSave.Click += delegate { SaveAndClose(); };

            rightBtns.Children.Add(btnCancel);
            rightBtns.Children.Add(btnSave);
            footer.Children.Add(rightBtns);

            Grid.SetRow(footer, 2);
            root.Children.Add(footer);

            Content = shell;
            UpdateTempDurPreview();
            Loaded += delegate { _txtTitle.Focus(); _txtTitle.SelectAll(); };
            KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); };
        }

        private void AddTempDurChip(Panel host, string label, int days)
        {
            Button chip = DialogUiHelper.CreatePillButton(label, _palette.TextSecondary, _palette.CellHoverBg, double.NaN, 26);
            chip.Margin = new Thickness(0, 0, 5, 0);
            chip.Padding = new Thickness(8, 0, 8, 0);
            chip.Click += delegate { _txtDurationDays.Text = days.ToString(); };
            host.Children.Add(chip);
        }

        private void UpdateTempDurPreview()
        {
            if (_lblTempDurPreview == null) return;
            int d;
            if (!int.TryParse((_txtDurationDays.Text ?? "").Trim(), out d) || d < 1)
            {
                _lblTempDurPreview.Text = "请输入 >=1 的天数";
                return;
            }
            if (d == 1)
            {
                _lblTempDurPreview.Text = "仅当天 1 天";
                return;
            }
            DateTime s = _datePicker.SelectedDate ?? DateTime.Today;
            DateTime e = s.AddDays(d - 1);
            _lblTempDurPreview.Text = string.Format("连续 {0} 天（至 {1:MM-dd}）", d, e);
        }

        private void AddQuickDateChip(Panel host, string text, DateTime target)
        {
            Button chip = DialogUiHelper.CreatePillButton(text, _palette.TextSecondary, _palette.CellHoverBg, double.NaN, 23);
            chip.Margin = new Thickness(0, 0, 5, 0);
            chip.Click += delegate { _datePicker.SelectedDate = target; };
            host.Children.Add(chip);
        }

        private void SaveAndClose()
        {
            string title = (_txtTitle.Text ?? "").Trim();
            if (string.IsNullOrEmpty(title))
            {
                MessageBox.Show(this, "请填写要干的工作内容。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (_datePicker.SelectedDate == null)
            {
                MessageBox.Show(this, "请选择执行日期。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            int durDays;
            if (!int.TryParse((_txtDurationDays.Text ?? "").Trim(), out durDays) || durDays < 1 || durDays > 365)
            {
                MessageBox.Show(this, "持续天数请输入 1 ~ 365 之间的整数。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            string normTime;
            if (!DialogUiHelper.ValidateTimeString(_txtTime.Text, out normTime))
            {
                MessageBox.Show(this, "时间格式请填 HH:mm（如 14:30）或时间段（如 14:30-16:00），留空表示不提醒。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            _task.Title = title;
            _task.Date = _datePicker.SelectedDate.Value.ToString("yyyy-MM-dd");
            _task.DurationDays = durDays;
            if (_task.Time != normTime) _task.RemindedDate = "";
            _task.Time = normTime;
            _task.Priority = _cmbPriority.SelectedIndex;
            _task.Note = (_txtNote.Text ?? "").Trim();

            Saved = true;
            Close();
        }
    }
}
