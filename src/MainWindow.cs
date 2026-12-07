using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace DesktopCalendarTodo
{
    public class MainWindow : Window
    {
        private AppData _data;
        private ThemePalette _palette;

        private DateTime _displayMonth;
        private DateTime _selectedDate;
        private DateTime _knownToday;
        private int _activeTab;       // 0=当日清单, 1=将来任务, 2=日常规律, 3=遗留未完
        private int _quickModeIndex;  // 0=某天临时, 1=每天, 2=隔一天, 3=工作日, 4=周末, 5=每周一
        private int _newTaskPriority; // 0, 1, 2
        private bool _settingsExpanded;
        private bool _isExiting;

        private readonly string[] _quickModeLabels = { "临时", "每天", "隔一天", "工作日", "周末", "每周一" };

        // UI Elements
        private Border _mainCard;
        private TextBlock _lblClock;
        private TextBlock _lblDateLine;
        private TextBlock _lblLunarHeader;
        private Button _btnPinMode;
        private Button _btnTheme;
        private Button _btnGear;
        private Button _btnLock;
        private Button _btnHide;

        private Border _settingsStrip;
        private Slider _opacitySlider;
        private TextBlock _lblOpacityVal;
        private Button _btnToggleCal;
        private Button _btnClickThrough;
        private Button _btnAutoStart;

        private Border _clickThroughBanner;

        private ColumnDefinition _leftPageCol;
        private ColumnDefinition _rightPageCol;
        private Border _headerDivider;
        private Grid _leftPageHost;
        private Grid _rightPageHost;
        private Border _splitterLine;
        private Button _btnToggleLeftPage;
        private TextBlock _lblRightTip;
        private Border _rightMiniCard;
        private Grid _rightMiniPanel;
        private TextBlock _lblRightMiniTitle;
        private Button _btnRightMiniAdd;
        private StackPanel _rightMiniList;

        private StackPanel _calendarSection;
        private TextBlock _lblMonthTitle;
        private Button _btnPrevMonth;
        private Button _btnNextMonth;
        private Button _btnGoToday;
        private Grid _weekdayHeaderGrid;
        private UniformGrid _daysGrid;
        private DayCellRefs[] _dayCells;

        private Button[] _tabButtons;
        private TextBlock _lblSectionSummary;
        private Button _btnPostponeOverdue;

        private ScrollViewer _taskScroll;
        private StackPanel _taskListPanel;

        private Button _btnOpenRoutineDlg;
        private Button _btnOpenTempDlg;
        private Border _quickAddBar;
        private Button _btnQuickMode;
        private Button _btnNewPriority;
        private TextBox _txtNewTask;
        private TextBox _txtQuickDuration;
        private TextBlock _lblQuickDurSuffix;
        private TextBlock _lblPlaceholder;
        private Button _btnAddTask;
        private Thumb _resizeThumb;

        private WinForms.NotifyIcon _trayIcon;
        private WinForms.ToolStripMenuItem _menuUnlock;
        private WinForms.ToolStripMenuItem _menuModeDesktop;
        private WinForms.ToolStripMenuItem _menuModeTop;
        private WinForms.ToolStripMenuItem _menuModeNormal;
        private WinForms.ToolStripMenuItem _menuAutoStart;

        private DispatcherTimer _clockTimer;
        private DispatcherTimer _saveDebounceTimer;

        private class DayCellRefs
        {
            public Border Root;
            public TextBlock DayNum;
            public Border TodayTag;
            public TextBlock SubText;
            public StackPanel DotsPanel;
            public DateTime Date;
        }

        public MainWindow()
        {
            _data = DataStore.Load();
            _palette = ThemePalette.Create(_data.Settings.DarkTheme);
            _knownToday = DateTime.Today;
            _selectedDate = DateTime.Today;
            _displayMonth = new DateTime(_selectedDate.Year, _selectedDate.Month, 1);
            _activeTab = 0;
            _quickModeIndex = 0;
            _newTaskPriority = 0;
            _settingsExpanded = false;

            Title = "桌面日历清单";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            MinWidth = _data.Settings.TaskPanelExpanded ? 680 : 395;
            MinHeight = _data.Settings.TaskPanelExpanded ? 420 : 580;
            Width = _data.Settings.TaskPanelExpanded
                ? Math.Max(680, _data.Settings.ExpandedWidth)
                : Math.Max(395, _data.Settings.CollapsedWidth);
            Height = Math.Max(MinHeight, _data.Settings.WindowHeight);
            FontFamily = new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;

            RestoreWindowPosition();
            ShowInTaskbar = (_data.Settings.PinMode == 2);

            BuildUI();
            InitSystemTray();
            ApplyThemeAndSettings();
            RefreshAll();

            SourceInitialized += OnSourceInitialized;
            LocationChanged += delegate { ScheduleSaveWindowBounds(); };
            SizeChanged += delegate { ScheduleSaveWindowBounds(); };
            Closing += OnWindowClosing;

            _saveDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
            _saveDebounceTimer.Tick += delegate
            {
                _saveDebounceTimer.Stop();
                SaveCurrentState();
            };

            _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
            _clockTimer.Tick += OnClockTick;
            _clockTimer.Start();
        }

        private void RestoreWindowPosition()
        {
            double sw = SystemParameters.WorkArea.Width;
            double sh = SystemParameters.WorkArea.Height;
            double sl = SystemParameters.WorkArea.Left;
            double st = SystemParameters.WorkArea.Top;

            if (_data.Settings.WindowLeft < -10000 || _data.Settings.WindowTop < -10000)
            {
                Left = sl + sw - Width - 24;
                Top = st + 24;
            }
            else
            {
                Left = Math.Max(sl - Width + 80, Math.Min(sl + sw - 80, _data.Settings.WindowLeft));
                Top = Math.Max(st, Math.Min(st + sh - 60, _data.Settings.WindowTop));
            }
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            HwndSource src = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            if (src != null)
            {
                src.AddHook(WndProc);
            }
            Win32DesktopHelper.RegisterGlobalUnlockHotkey(this);
            Win32DesktopHelper.ApplyWindowMode(this, _data.Settings.PinMode, _data.Settings.ClickThrough);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Win32DesktopHelper.WM_HOTKEY && wParam.ToInt32() == Win32DesktopHelper.HOTKEY_ID_TOGGLE_LOCK)
            {
                if (_data.Settings.ClickThrough || _data.Settings.LockedPosition)
                {
                    _data.Settings.ClickThrough = false;
                    _data.Settings.LockedPosition = false;
                }
                else
                {
                    _data.Settings.LockedPosition = true;
                }
                ApplyWindowModeAndSave();
                handled = true;
            }
            else if (msg == Win32DesktopHelper.WM_WINDOWPOSCHANGING && _data.Settings.PinMode == 0)
            {
                Win32DesktopHelper.WINDOWPOS pos = (Win32DesktopHelper.WINDOWPOS)Marshal.PtrToStructure(
                    lParam, typeof(Win32DesktopHelper.WINDOWPOS));
                pos.hwndInsertAfter = new IntPtr(1); // HWND_BOTTOM 保持嵌入桌面底层
                Marshal.StructureToPtr(pos, lParam, true);
            }
            return IntPtr.Zero;
        }

        private void BuildUI()
        {
            Resources.Add(typeof(ScrollBar), CreateMinimalScrollBarStyle());

            _mainCard = new Border
            {
                CornerRadius = new CornerRadius(14),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(12),
                Padding = new Thickness(18, 14, 18, 14)
            };
            _mainCard.Effect = new DropShadowEffect
            {
                BlurRadius = 22,
                ShadowDepth = 4,
                Direction = 270,
                Opacity = 0.16,
                Color = Color.FromRgb(60, 45, 25)
            };

            Grid mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Header
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: Click-through banner
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 2: Settings strip
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 3: Two-Page Workspace (Left Tasks + Arrow + Right Calendar)

            // Row 0: Header & Drag Area
            StackPanel headerWrapper = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            DockPanel topBar = new DockPanel { Background = Brushes.Transparent, Margin = new Thickness(0, 0, 0, 12) };
            topBar.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed && !_data.Settings.LockedPosition && !_data.Settings.ClickThrough)
                {
                    try { DragMove(); } catch { }
                    if (_data.Settings.PinMode == 0)
                    {
                        Win32DesktopHelper.SendToDesktopBottom(this);
                    }
                }
            };

            StackPanel toolButtons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _btnPinMode = CreateGlyphButton("\uE7F4", "切换挂靠模式：桌面挂件 / 窗口置顶 / 普通窗口", 28);
            _btnPinMode.Click += delegate
            {
                _data.Settings.PinMode = (_data.Settings.PinMode + 1) % 3;
                ShowInTaskbar = (_data.Settings.PinMode == 2);
                ApplyWindowModeAndSave();
            };

            _btnTheme = CreateGlyphButton("\uE708", "切换护眼浅色 / 深色主题", 28);
            _btnTheme.Click += delegate
            {
                _data.Settings.DarkTheme = !_data.Settings.DarkTheme;
                _palette = ThemePalette.Create(_data.Settings.DarkTheme);
                ApplyThemeAndSettings();
                RefreshAll();
                ScheduleSave();
            };

            _btnGear = CreateGlyphButton("\uE713", "设置：透明度、任务页折叠、鼠标穿透与开机自启", 28);
            _btnGear.Click += delegate
            {
                _settingsExpanded = !_settingsExpanded;
                _settingsStrip.Visibility = _settingsExpanded ? Visibility.Visible : Visibility.Collapsed;
                StyleIconButton(_btnGear, _settingsExpanded);
            };

            _btnLock = CreateGlyphButton("\uE785", "锁定窗口位置（Ctrl+Alt+L 可随时切换锁定/穿透）", 28);
            _btnLock.Click += delegate
            {
                _data.Settings.LockedPosition = !_data.Settings.LockedPosition;
                if (!_data.Settings.LockedPosition && _data.Settings.ClickThrough)
                {
                    _data.Settings.ClickThrough = false;
                }
                ApplyWindowModeAndSave();
            };

            _btnHide = CreateGlyphButton("\uE921", "隐藏到系统托盘", 28);
            _btnHide.FontSize = 11;
            _btnHide.Click += delegate { Hide(); };

            toolButtons.Children.Add(_btnPinMode);
            toolButtons.Children.Add(_btnTheme);
            toolButtons.Children.Add(_btnGear);
            toolButtons.Children.Add(_btnLock);
            toolButtons.Children.Add(_btnHide);
            DockPanel.SetDock(toolButtons, Dock.Right);
            topBar.Children.Add(toolButtons);

            StackPanel titleStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) };
            _lblClock = new TextBlock
            {
                FontSize = 26,
                FontWeight = FontWeights.Light,
                FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI Light, Segoe UI"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, -3, 10, -1)
            };
            StackPanel dateStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _lblDateLine = new TextBlock { FontSize = 12.5, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
            _lblLunarHeader = new TextBlock { FontSize = 11, Margin = new Thickness(0, 1, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            dateStack.Children.Add(_lblDateLine);
            dateStack.Children.Add(_lblLunarHeader);
            titleStack.Children.Add(_lblClock);
            titleStack.Children.Add(dateStack);
            topBar.Children.Add(titleStack);

            headerWrapper.Children.Add(topBar);
            _headerDivider = new Border { Height = 1 };
            headerWrapper.Children.Add(_headerDivider);

            Grid.SetRow(headerWrapper, 0);
            mainGrid.Children.Add(headerWrapper);

            // Row 1: Click-through active banner
            _clickThroughBanner = new Border
            {
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(0, 0, 0, 6),
                Visibility = Visibility.Collapsed,
                Child = new TextBlock
                {
                    Text = "🔒 鼠标穿透已开启 · 按 Ctrl+Alt+L 或右键托盘图标解锁",
                    FontSize = 11,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = Brushes.White
                }
            };
            Grid.SetRow(_clickThroughBanner, 1);
            mainGrid.Children.Add(_clickThroughBanner);

            // Row 2: Settings Strip
            _settingsStrip = new Border
            {
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 8),
                Visibility = Visibility.Collapsed
            };
            StackPanel settingsStack = new StackPanel();

            DockPanel opacityRow = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            TextBlock lblOpTitle = new TextBlock
            {
                Text = "背景不透明度",
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            lblOpTitle.SetBinding(TextBlock.ForegroundProperty, new System.Windows.Data.Binding("Foreground") { Source = _lblLunarHeader });
            DockPanel.SetDock(lblOpTitle, Dock.Left);

            _lblOpacityVal = new TextBlock
            {
                Width = 36,
                TextAlignment = TextAlignment.Right,
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(_lblOpacityVal, Dock.Right);

            _opacitySlider = new Slider
            {
                Minimum = 0.18,
                Maximum = 1.0,
                Value = _data.Settings.Opacity,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 4, 0),
                Cursor = Cursors.Hand
            };
            _opacitySlider.ValueChanged += delegate
            {
                _data.Settings.Opacity = _opacitySlider.Value;
                UpdateCardBackgroundAlpha();
                ScheduleSave();
            };

            opacityRow.Children.Add(lblOpTitle);
            opacityRow.Children.Add(_lblOpacityVal);
            opacityRow.Children.Add(_opacitySlider);
            settingsStack.Children.Add(opacityRow);

            WrapPanel optBtns = new WrapPanel { Orientation = Orientation.Horizontal };
            _btnToggleCal = CreateIconButton("收起任务页", "将左侧任务清单收进日历（也可点击日历左缘箭头）", 84);
            _btnToggleCal.FontSize = 11.5;
            _btnToggleCal.Margin = new Thickness(0, 0, 8, 0);
            _btnToggleCal.Click += delegate { ToggleLeftPage(); };

            _btnClickThrough = CreateIconButton("开启鼠标穿透", "鼠标点击穿透到桌面图标，按 Ctrl+Alt+L 恢复操作", 96);
            _btnClickThrough.FontSize = 11.5;
            _btnClickThrough.Margin = new Thickness(0, 0, 8, 0);
            _btnClickThrough.Click += delegate
            {
                _data.Settings.ClickThrough = true;
                _data.Settings.LockedPosition = true;
                _settingsExpanded = false;
                _settingsStrip.Visibility = Visibility.Collapsed;
                ApplyWindowModeAndSave();
                ShowTrayTip("已开启鼠标穿透", "需要划去任务或编辑时，请按快捷键 Ctrl+Alt+L 或右键右下角托盘图标解锁。");
            };

            _btnAutoStart = CreateIconButton("开机自启", "设置或取消开机自动启动挂件", 86);
            _btnAutoStart.FontSize = 11.5;
            _btnAutoStart.Click += delegate { ToggleAutoStart(); };

            optBtns.Children.Add(_btnToggleCal);
            optBtns.Children.Add(_btnClickThrough);
            optBtns.Children.Add(_btnAutoStart);
            settingsStack.Children.Add(optBtns);
            _settingsStrip.Child = settingsStack;

            Grid.SetRow(_settingsStrip, 2);
            mainGrid.Children.Add(_settingsStrip);

            // Row 3: Two-Page Workspace (Column 0: Left Tasks, Column 1: Arrow Handle on Calendar Left Edge, Column 2: Right Calendar)
            Grid pagesGrid = new Grid();
            _leftPageCol = new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) };
            _rightPageCol = new ColumnDefinition { Width = new GridLength(330) };
            pagesGrid.ColumnDefinitions.Add(_leftPageCol);
            pagesGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pagesGrid.ColumnDefinitions.Add(_rightPageCol);

            // ========== LEFT PAGE: Task Progress & Daily Checklist ==========
            _leftPageHost = new Grid { Margin = new Thickness(0, 0, 8, 0) };
            _leftPageHost.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Tabs & Summary
            _leftPageHost.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 1: Checklist
            _leftPageHost.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 2: Dual Buttons & Quick Input

            // ========== RIGHT PAGE: Calendar Column ==========
            _rightPageHost = new Grid();
            _rightPageHost.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _rightPageHost.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Calendar Section inside Right Page
            _calendarSection = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
            _calendarSection.PreviewMouseWheel += OnCalendarMouseWheel;

            DockPanel monthNav = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            StackPanel navRight = new StackPanel { Orientation = Orientation.Horizontal };
            _btnGoToday = CreateIconButton("今天", "跳转到今天", double.NaN);
            _btnGoToday.FontSize = 12;
            _btnGoToday.Margin = new Thickness(0, 0, 4, 0);
            _btnGoToday.Click += delegate
            {
                _selectedDate = DateTime.Today;
                _displayMonth = new DateTime(_selectedDate.Year, _selectedDate.Month, 1);
                _activeTab = 0;
                RefreshAll();
            };

            _btnPrevMonth = CreateGlyphButton("\uE76B", "上个月（也可滚动鼠标滚轮）", 26);
            _btnPrevMonth.FontSize = 11;
            _btnPrevMonth.Click += delegate
            {
                _displayMonth = _displayMonth.AddMonths(-1);
                RefreshCalendar();
            };

            _btnNextMonth = CreateGlyphButton("\uE76C", "下个月（也可滚动鼠标滚轮）", 26);
            _btnNextMonth.FontSize = 11;
            _btnNextMonth.Click += delegate
            {
                _displayMonth = _displayMonth.AddMonths(1);
                RefreshCalendar();
            };

            navRight.Children.Add(_btnGoToday);
            navRight.Children.Add(_btnPrevMonth);
            navRight.Children.Add(_btnNextMonth);
            DockPanel.SetDock(navRight, Dock.Right);
            monthNav.Children.Add(navRight);

            _lblMonthTitle = new TextBlock
            {
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 0, 0)
            };
            monthNav.Children.Add(_lblMonthTitle);
            _calendarSection.Children.Add(monthNav);

            _weekdayHeaderGrid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            string[] weekNames = { "一", "二", "三", "四", "五", "六", "日" };
            for (int i = 0; i < 7; i++)
            {
                _weekdayHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                TextBlock tb = new TextBlock
                {
                    Text = weekNames[i],
                    FontSize = 11.5,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Grid.SetColumn(tb, i);
                _weekdayHeaderGrid.Children.Add(tb);
            }
            _calendarSection.Children.Add(_weekdayHeaderGrid);

            _daysGrid = new UniformGrid { Columns = 7, Rows = 6 };
            _dayCells = new DayCellRefs[42];
            for (int i = 0; i < 42; i++)
            {
                int idx = i;
                DayCellRefs cell = CreateDayCell();
                cell.Root.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
                {
                    DateTime clicked = _dayCells[idx].Date;
                    _selectedDate = clicked;
                    if (clicked.Year != _displayMonth.Year || clicked.Month != _displayMonth.Month)
                    {
                        _displayMonth = new DateTime(clicked.Year, clicked.Month, 1);
                    }
                    _activeTab = 0; // 点日历任意一天立刻查看该天日常+临时清单
                    RefreshAll();
                    if (e.ClickCount == 2)
                    {
                        OpenNewTempTaskDialog(clicked);
                    }
                };
                _dayCells[i] = cell;
                _daysGrid.Children.Add(cell.Root);
            }
            _calendarSection.Children.Add(_daysGrid);

            Grid.SetRow(_calendarSection, 0);
            _rightPageHost.Children.Add(_calendarSection);

            // Right page bottom: either helper tip (when expanded) or scrollable mini checklist (when collapsed)
            Grid rightFooter = new Grid { VerticalAlignment = VerticalAlignment.Bottom };
            _lblRightTip = new TextBlock
            {
                Text = "单击日期看当天任务 · 双击写入临时工作",
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(2, 4, 16, 0),
                TextWrapping = TextWrapping.Wrap
            };
            rightFooter.Children.Add(_lblRightTip);
            Grid.SetRow(rightFooter, 1);
            _rightPageHost.Children.Add(rightFooter);

            _rightMiniCard = new Border
            {
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 6, 0, 10),
                MinHeight = 140,
                Visibility = Visibility.Collapsed
            };
            _rightMiniPanel = new Grid();
            _rightMiniPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _rightMiniPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            DockPanel miniHdr = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            _btnRightMiniAdd = CreateGlyphButton("\uE710", "快速为选中日期添加任务", 24);
            _btnRightMiniAdd.FontSize = 11;
            _btnRightMiniAdd.Click += delegate { OpenNewTempTaskDialog(_selectedDate); };
            DockPanel.SetDock(_btnRightMiniAdd, Dock.Right);
            miniHdr.Children.Add(_btnRightMiniAdd);

            _lblRightMiniTitle = new TextBlock
            {
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            miniHdr.Children.Add(_lblRightMiniTitle);
            Grid.SetRow(miniHdr, 0);
            _rightMiniPanel.Children.Add(miniHdr);

            ScrollViewer rightMiniScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 2, 0)
            };
            _rightMiniList = new StackPanel();
            rightMiniScroll.Content = _rightMiniList;
            Grid.SetRow(rightMiniScroll, 1);
            _rightMiniPanel.Children.Add(rightMiniScroll);

            _rightMiniCard.Child = _rightMiniPanel;
            Grid.SetRow(_rightMiniCard, 1);
            _rightPageHost.Children.Add(_rightMiniCard);

            // ========== MIDDLE HANDLE: Small Arrow on Calendar's Left Edge ==========
            Grid handleCol = new Grid
            {
                Width = 20,
                Margin = new Thickness(0, 0, 4, 0)
            };
            _splitterLine = new Border
            {
                Width = 1,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 6)
            };
            handleCol.Children.Add(_splitterLine);

            _btnToggleLeftPage = CreateGlyphButton("\uE76C", "收起左侧任务清单到日历", 18);
            _btnToggleLeftPage.Height = 44;
            _btnToggleLeftPage.FontSize = 10.5;
            _btnToggleLeftPage.Margin = new Thickness(0);
            _btnToggleLeftPage.VerticalAlignment = VerticalAlignment.Center;
            _btnToggleLeftPage.HorizontalAlignment = HorizontalAlignment.Center;
            _btnToggleLeftPage.Click += delegate { ToggleLeftPage(); };
            handleCol.Children.Add(_btnToggleLeftPage);

            Grid.SetColumn(_leftPageHost, 0);
            Grid.SetColumn(handleCol, 1);
            Grid.SetColumn(_rightPageHost, 2);
            pagesGrid.Children.Add(_leftPageHost);
            pagesGrid.Children.Add(handleCol);
            pagesGrid.Children.Add(_rightPageHost);

            Grid.SetRow(pagesGrid, 3);
            mainGrid.Children.Add(pagesGrid);

            // Row 4: View Tabs & Summary Header
            DockPanel tabRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };

            StackPanel rightSummary = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _lblSectionSummary = new TextBlock
            {
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };
            _btnPostponeOverdue = CreateIconButton("顺延至今天", "将过去未划去的临时任务移到今天继续做", double.NaN);
            _btnPostponeOverdue.FontSize = 11;
            _btnPostponeOverdue.Height = 22;
            _btnPostponeOverdue.Visibility = Visibility.Collapsed;
            _btnPostponeOverdue.Click += OnPostponeOverdueClick;

            rightSummary.Children.Add(_lblSectionSummary);
            rightSummary.Children.Add(_btnPostponeOverdue);
            DockPanel.SetDock(rightSummary, Dock.Right);
            tabRow.Children.Add(rightSummary);

            StackPanel tabsPanel = new StackPanel { Orientation = Orientation.Horizontal };
            string[] tabTitles = { "当日清单", "将来任务", "日常规律", "遗留" };
            _tabButtons = new Button[tabTitles.Length];
            for (int i = 0; i < tabTitles.Length; i++)
            {
                int tabIndex = i;
                Button tbBtn = CreateTabButton(tabTitles[i]);
                tbBtn.Click += delegate
                {
                    _activeTab = tabIndex;
                    RefreshTabsAndTasks();
                };
                _tabButtons[i] = tbBtn;
                tabsPanel.Children.Add(tbBtn);
            }
            tabRow.Children.Add(tabsPanel);

            Grid.SetRow(tabRow, 0);
            _leftPageHost.Children.Add(tabRow);

            // Row 1 of Left Page: Checklist Scroll Area
            _taskScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 2, 0)
            };
            _taskListPanel = new StackPanel();
            _taskScroll.Content = _taskListPanel;
            Grid.SetRow(_taskScroll, 1);
            _leftPageHost.Children.Add(_taskScroll);

            // Row 2 of Left Page: Dual Explicit Entry Buttons + Fast Quick-Input Bar
            Grid bottomArea = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            StackPanel bottomStack = new StackPanel();

            // Two clean action links matching user's 2 core functions!
            Grid dualBtnGrid = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            dualBtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dualBtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            dualBtnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _btnOpenRoutineDlg = CreateIconButton("", "设置每天、隔一天、工作日、周末、每周几等固定任务（支持设定持续天数）", double.NaN);
            _btnOpenRoutineDlg.Content = IconText("\uE895", "写入周期日常任务");
            _btnOpenRoutineDlg.Height = 28;
            _btnOpenRoutineDlg.FontSize = 11.5;
            _btnOpenRoutineDlg.Margin = new Thickness(0);
            _btnOpenRoutineDlg.Click += delegate { OpenNewRoutineDialog(); };
            Grid.SetColumn(_btnOpenRoutineDlg, 0);
            dualBtnGrid.Children.Add(_btnOpenRoutineDlg);

            _btnOpenTempDlg = CreateIconButton("", "指定今天或将来某一天要干的工作（支持设定持续天数）", double.NaN);
            _btnOpenTempDlg.Content = IconText("\uE787", "写入某天临时工作");
            _btnOpenTempDlg.Height = 28;
            _btnOpenTempDlg.FontSize = 11.5;
            _btnOpenTempDlg.Margin = new Thickness(0);
            _btnOpenTempDlg.Click += delegate { OpenNewTempTaskDialog(_selectedDate); };
            Grid.SetColumn(_btnOpenTempDlg, 2);
            dualBtnGrid.Children.Add(_btnOpenTempDlg);

            bottomStack.Children.Add(dualBtnGrid);

            // Fast inline input bar
            _quickAddBar = new Border
            {
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1),
                Height = 36,
                Padding = new Thickness(5, 0, 5, 0)
            };

            DockPanel addDock = new DockPanel();

            _btnQuickMode = CreateIconButton(_quickModeLabels[0], "点击切换快捷录入类型：临时 / 每天 / 隔一天 / 工作日 / 周末 / 每周一", double.NaN);
            _btnQuickMode.Padding = new Thickness(6, 0, 6, 0);
            _btnQuickMode.Height = 26;
            _btnQuickMode.FontSize = 11;
            _btnQuickMode.Margin = new Thickness(0, 0, 2, 0);
            _btnQuickMode.Click += delegate
            {
                _quickModeIndex = (_quickModeIndex + 1) % _quickModeLabels.Length;
                _txtQuickDuration.Text = (_quickModeIndex == 0) ? "1" : "";
                UpdateQuickAddVisuals();
            };
            DockPanel.SetDock(_btnQuickMode, Dock.Left);
            addDock.Children.Add(_btnQuickMode);

            _btnNewPriority = CreateIconButton("●", "点击切换重要程度（普通 / 重要 / 紧急）", 22);
            _btnNewPriority.FontSize = 12;
            _btnNewPriority.Click += delegate
            {
                _newTaskPriority = (_newTaskPriority + 1) % 3;
                UpdateQuickAddVisuals();
            };
            DockPanel.SetDock(_btnNewPriority, Dock.Left);
            addDock.Children.Add(_btnNewPriority);

            _btnAddTask = CreateGlyphButton("\uE710", "直接添加（回车键保存）", 28);
            _btnAddTask.FontSize = 12;
            _btnAddTask.Click += delegate { AddFromQuickInput(); };
            DockPanel.SetDock(_btnAddTask, Dock.Right);
            addDock.Children.Add(_btnAddTask);

            // 右侧小巧的「持续天数」输入框（自己填）
            StackPanel durQuickPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 2, 0),
                ToolTip = "自己填写持续天数：临时任务默认1天；周期任务留空表示长期"
            };
            _txtQuickDuration = new TextBox
            {
                Text = "1",
                Width = 26,
                Height = 22,
                FontSize = 11.5,
                TextAlignment = TextAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Background = Brushes.Transparent,
                Padding = new Thickness(0)
            };
            _txtQuickDuration.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    AddFromQuickInput();
                    e.Handled = true;
                }
            };
            _lblQuickDurSuffix = new TextBlock
            {
                Text = "天",
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 4, 0)
            };
            durQuickPanel.Children.Add(_txtQuickDuration);
            durQuickPanel.Children.Add(_lblQuickDurSuffix);
            DockPanel.SetDock(durQuickPanel, Dock.Right);
            addDock.Children.Add(durQuickPanel);

            Grid inputHost = new Grid { Margin = new Thickness(4, 0, 4, 0) };
            _lblPlaceholder = new TextBlock
            {
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _txtNewTask = new TextBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                VerticalContentAlignment = VerticalAlignment.Center,
                FontSize = 12.5
            };
            _txtNewTask.TextChanged += delegate
            {
                _lblPlaceholder.Visibility = string.IsNullOrEmpty(_txtNewTask.Text) ? Visibility.Visible : Visibility.Collapsed;
            };
            _txtNewTask.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    AddFromQuickInput();
                    e.Handled = true;
                }
            };
            inputHost.Children.Add(_lblPlaceholder);
            inputHost.Children.Add(_txtNewTask);
            addDock.Children.Add(inputHost);

            _quickAddBar.Child = addDock;
            bottomStack.Children.Add(_quickAddBar);
            bottomArea.Children.Add(bottomStack);

            // Resize Grip
            _resizeThumb = new Thumb
            {
                Width = 14,
                Height = 14,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, -10, -10),
                Cursor = Cursors.SizeNWSE,
                Opacity = 0.55,
                ToolTip = "拖拽调整挂件尺寸"
            };
            string thumbXaml = @"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Thumb'>
    <Grid Background='Transparent'>
        <Path Data='M 10,2 L 10,10 L 2,10' Stroke='#8894A3B8' StrokeThickness='1.8' StrokeStartLineCap='Round' StrokeEndLineCap='Round'/>
    </Grid>
</ControlTemplate>";
            _resizeThumb.Template = (ControlTemplate)XamlReader.Parse(thumbXaml);
            _resizeThumb.DragDelta += delegate(object s, DragDeltaEventArgs e)
            {
                if (_data.Settings.LockedPosition || _data.Settings.ClickThrough) return;
                double newW = Math.Max(MinWidth, Width + e.HorizontalChange);
                double newH = Math.Max(MinHeight, Height + e.VerticalChange);
                Width = newW;
                Height = newH;
                if (_data.Settings.TaskPanelExpanded) _data.Settings.ExpandedWidth = newW;
                else _data.Settings.CollapsedWidth = newW;
            };
            Grid.SetRow(_resizeThumb, 1);
            _rightPageHost.Children.Add(_resizeThumb);

            Grid.SetRow(bottomArea, 2);
            _leftPageHost.Children.Add(bottomArea);

            _mainCard.Child = mainGrid;
            Content = _mainCard;
        }

        private DayCellRefs CreateDayCell()
        {
            DayCellRefs r = new DayCellRefs();
            r.Root = new Border
            {
                CornerRadius = new CornerRadius(8),
                Margin = new Thickness(1),
                Padding = new Thickness(1, 4, 1, 3),
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                ToolTip = "单击查看当天清单，双击为该日添加任务"
            };

            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid topRow = new Grid();
            // 今天：数字背后的实心圆
            r.TodayTag = new Border
            {
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(12),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            topRow.Children.Add(r.TodayTag);

            r.DayNum = new TextBlock
            {
                FontSize = 13,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            topRow.Children.Add(r.DayNum);
            topRow.Height = 24;
            Grid.SetRow(topRow, 0);
            g.Children.Add(topRow);

            r.SubText = new TextBlock
            {
                FontSize = 9.5,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 1, 0, 2),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetRow(r.SubText, 1);
            g.Children.Add(r.SubText);

            r.DotsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Height = 5
            };
            Grid.SetRow(r.DotsPanel, 2);
            g.Children.Add(r.DotsPanel);

            r.Root.Child = g;

            r.Root.MouseEnter += delegate
            {
                if (r.Date.Date != _selectedDate.Date) r.Root.Background = _palette.CellHoverBg;
            };
            r.Root.MouseLeave += delegate
            {
                if (r.Date.Date != _selectedDate.Date) r.Root.Background = Brushes.Transparent;
            };

            return r;
        }

        private void ApplyThemeAndSettings()
        {
            UpdateCardBackgroundAlpha();
            _mainCard.BorderBrush = _palette.CardBorder;

            _lblClock.Foreground = _palette.TextPrimary;
            _lblLunarHeader.Foreground = _palette.TextSecondary;
            _lblMonthTitle.Foreground = _palette.TextPrimary;
            _lblOpacityVal.Foreground = _palette.TextSecondary;
            _lblSectionSummary.Foreground = _palette.TextSecondary;
            _lblPlaceholder.Foreground = _palette.TextMuted;
            _lblRightTip.Foreground = _palette.TextMuted;
            _splitterLine.Background = _palette.CardBorder;
            _headerDivider.Background = _palette.CardBorder;

            _clickThroughBanner.Background = ThemePalette.BrushFromHex("#CCEF4444");
            _settingsStrip.Background = _palette.ItemBg;

            _btnTheme.Content = _data.Settings.DarkTheme ? "\uE706" : "\uE708";
            _btnLock.Content = (_data.Settings.LockedPosition || _data.Settings.ClickThrough) ? "\uE72E" : "\uE785";
            _resizeThumb.Visibility = (_data.Settings.LockedPosition || _data.Settings.ClickThrough)
                ? Visibility.Collapsed : Visibility.Visible;

            _btnPinMode.Content = _data.Settings.PinMode == 1 ? "\uE840" : (_data.Settings.PinMode == 2 ? "\uE737" : "\uE7F4");
            _btnPinMode.ToolTip = _data.Settings.PinMode == 0
                ? "当前：桌面挂件（底层）· 点击切换置顶/普通窗口"
                : (_data.Settings.PinMode == 1 ? "当前：窗口置顶 · 点击切换普通/桌面挂件" : "当前：普通窗口 · 点击切回桌面挂件");

            bool leftExpanded = _data.Settings.TaskPanelExpanded;
            _leftPageHost.Visibility = leftExpanded ? Visibility.Visible : Visibility.Collapsed;
            _leftPageCol.Width = leftExpanded ? new GridLength(1.15, GridUnitType.Star) : new GridLength(0);
            _rightPageCol.Width = leftExpanded ? new GridLength(330) : new GridLength(1, GridUnitType.Star);
            _splitterLine.Visibility = leftExpanded ? Visibility.Visible : Visibility.Collapsed;
            _lblRightTip.Visibility = leftExpanded ? Visibility.Visible : Visibility.Collapsed;
            _rightMiniCard.Visibility = leftExpanded ? Visibility.Collapsed : Visibility.Visible;
            _rightMiniCard.Background = _palette.IsDark ? ThemePalette.BrushFromHex("#22FFFFFF") : ThemePalette.BrushFromHex("#77FFFDF8");
            _rightMiniCard.BorderBrush = _palette.CardBorder;
            _lblRightMiniTitle.Foreground = _palette.TextSecondary;
            StyleIconButton(_btnRightMiniAdd, false);
            _btnToggleLeftPage.Content = leftExpanded ? "\uE76C" : "\uE76B";
            _btnToggleLeftPage.ToolTip = leftExpanded ? "收起左侧任务清单到日历" : "向左展开完整任务清单";
            _lblClock.FontSize = leftExpanded ? 28 : 23;
            _btnToggleCal.Content = leftExpanded ? "收起任务页" : "展开任务页";
            MinWidth = leftExpanded ? 680 : 395;
            MinHeight = leftExpanded ? 420 : 580;

            _calendarSection.Visibility = Visibility.Visible;
            _clickThroughBanner.Visibility = _data.Settings.ClickThrough ? Visibility.Visible : Visibility.Collapsed;

            StyleIconButton(_btnPinMode, _data.Settings.PinMode == 1);
            StyleIconButton(_btnTheme, false);
            StyleIconButton(_btnGear, _settingsExpanded);
            StyleIconButton(_btnLock, _data.Settings.LockedPosition || _data.Settings.ClickThrough);
            StyleIconButton(_btnHide, false);
            bool autoStartOn = Win32DesktopHelper.IsAutoStartEnabled();
            _btnAutoStart.Content = autoStartOn ? "开机自启 ✓" : "开机自启";
            StyleIconButton(_btnToggleCal, !leftExpanded);
            StyleIconButton(_btnToggleLeftPage, false);
            StyleIconButton(_btnClickThrough, _data.Settings.ClickThrough);
            StyleIconButton(_btnAutoStart, autoStartOn);
            StyleIconButton(_btnGoToday, false);
            StyleIconButton(_btnPrevMonth, false);
            StyleIconButton(_btnNextMonth, false);
            StyleIconButton(_btnPostponeOverdue, true);
            StyleIconButton(_btnOpenRoutineDlg, false);
            StyleIconButton(_btnOpenTempDlg, false);
            StyleIconButton(_btnAddTask, false);

            _btnOpenRoutineDlg.Background = _palette.CellHoverBg;
            _btnOpenRoutineDlg.Foreground = _palette.TextPrimary;
            _btnOpenTempDlg.Background = _palette.AccentSoftBg;
            _btnOpenTempDlg.Foreground = _palette.Accent;

            for (int i = 0; i < _weekdayHeaderGrid.Children.Count; i++)
            {
                TextBlock wt = _weekdayHeaderGrid.Children[i] as TextBlock;
                if (wt != null)
                {
                    wt.Foreground = (i >= 5) ? _palette.Accent : _palette.TextSecondary;
                }
            }

            _quickAddBar.Background = _palette.InputBg;
            _quickAddBar.BorderBrush = _palette.CardBorder;
            _txtNewTask.Foreground = _palette.TextPrimary;
            _txtNewTask.CaretBrush = _palette.TextPrimary;
            _txtQuickDuration.Foreground = _palette.TextPrimary;
            _txtQuickDuration.CaretBrush = _palette.TextPrimary;
            _txtQuickDuration.BorderBrush = _palette.CardBorder;
            _lblQuickDurSuffix.Foreground = _palette.TextSecondary;

            UpdateQuickAddVisuals();
            SyncTrayMenuState();
        }

        private void UpdateCardBackgroundAlpha()
        {
            byte alpha = (byte)Math.Max(45, Math.Min(255, (int)Math.Round(_data.Settings.Opacity * 255)));
            Color c = Color.FromArgb(alpha, _palette.CardBaseColor.R, _palette.CardBaseColor.G, _palette.CardBaseColor.B);
            _mainCard.Background = new SolidColorBrush(c);
            if (_lblOpacityVal != null)
            {
                _lblOpacityVal.Text = ((int)Math.Round(_data.Settings.Opacity * 100)) + "%";
            }
        }

        private void UpdateQuickAddVisuals()
        {
            if (_quickModeIndex == 0)
            {
                _btnQuickMode.Content = string.Format("{0:MM/dd}", _selectedDate);
                _btnQuickMode.Background = _palette.AccentSoftBg;
                _btnQuickMode.Foreground = _palette.Accent;
                _lblPlaceholder.Text = string.Format("添加 {0:MM/dd} 任务（可填 14:30-16:00），回车保存", _selectedDate);
                _lblQuickDurSuffix.Text = "天";
            }
            else
            {
                _btnQuickMode.Content = _quickModeLabels[_quickModeIndex];
                _btnQuickMode.Background = _palette.CellHoverBg;
                _btnQuickMode.Foreground = _palette.TextPrimary;
                _lblPlaceholder.Text = string.Format("新增【{0}】日常（天数留空=长期），回车保存", _quickModeLabels[_quickModeIndex]);
                _lblQuickDurSuffix.Text = "天";
            }

            StyleIconButton(_btnNewPriority, false);
            if (_newTaskPriority == 2)
            {
                _btnNewPriority.Foreground = _palette.UrgentBrush;
                _btnNewPriority.ToolTip = "优先级：紧急（点击切换）";
            }
            else if (_newTaskPriority == 1)
            {
                _btnNewPriority.Foreground = _palette.ImportantBrush;
                _btnNewPriority.ToolTip = "优先级：重要（点击切换）";
            }
            else
            {
                _btnNewPriority.Foreground = _palette.NormalBrush;
                _btnNewPriority.ToolTip = "优先级：普通（点击切换）";
            }
        }

        private void RefreshAll()
        {
            RefreshHeaderClock();
            RefreshCalendar();
            RefreshTabsAndTasks();
            UpdateQuickAddVisuals();
        }

        private void RefreshHeaderClock()
        {
            DateTime now = DateTime.Now;
            _lblClock.Text = now.ToString("HH:mm");
            _lblDateLine.Text = string.Format("{0}月{1}日  {2}", now.Month, now.Day, LunarHelper.GetChineseWeekday(now.DayOfWeek));
            _lblLunarHeader.Text = LunarHelper.GetFullLunarDescription(now.Date).Replace("农历 ", "");
        }

        private void RefreshCalendar()
        {
            _lblMonthTitle.Text = string.Format("{0}年 {1}月", _displayMonth.Year, _displayMonth.Month);
            _btnGoToday.Visibility = (_selectedDate.Date == DateTime.Today &&
                                      _displayMonth.Year == DateTime.Today.Year &&
                                      _displayMonth.Month == DateTime.Today.Month)
                                      ? Visibility.Collapsed : Visibility.Visible;

            DateTime firstOfMonth = new DateTime(_displayMonth.Year, _displayMonth.Month, 1);
            int offset = ((int)firstOfMonth.DayOfWeek + 6) % 7;
            DateTime startDate = firstOfMonth.AddDays(-offset);

            Dictionary<string, List<TempTask>> tempByDate = new Dictionary<string, List<TempTask>>();
            foreach (TempTask t in _data.TempTasks)
            {
                if (string.IsNullOrEmpty(t.Date)) continue;
                DateTime tStart;
                if (!DateTime.TryParse(t.Date, out tStart)) continue;
                int span = Math.Max(1, t.DurationDays);
                for (int offsetDay = 0; offsetDay < span; offsetDay++)
                {
                    string dk = tStart.AddDays(offsetDay).ToString("yyyy-MM-dd");
                    List<TempTask> list;
                    if (!tempByDate.TryGetValue(dk, out list))
                    {
                        list = new List<TempTask>();
                        tempByDate[dk] = list;
                    }
                    list.Add(t);
                }
            }

            for (int i = 0; i < 42; i++)
            {
                DateTime d = startDate.AddDays(i);
                DayCellRefs cell = _dayCells[i];
                cell.Date = d;
                cell.DayNum.Text = d.Day.ToString();

                bool inMonth = (d.Month == _displayMonth.Month && d.Year == _displayMonth.Year);
                bool isToday = (d.Date == DateTime.Today);
                bool isSelected = (d.Date == _selectedDate.Date);

                cell.TodayTag.Visibility = isToday ? Visibility.Visible : Visibility.Collapsed;
                cell.TodayTag.Background = _palette.Accent;

                bool isSpecial;
                string sub = LunarHelper.GetCellSubText(d, out isSpecial);
                cell.SubText.Text = sub;

                cell.Root.BorderBrush = Brushes.Transparent;
                cell.Root.Background = (isSelected && !isToday) ? _palette.AccentSoftBg : Brushes.Transparent;

                cell.DayNum.FontWeight = (isToday || isSelected) ? FontWeights.SemiBold : FontWeights.Normal;
                if (isToday)
                {
                    cell.DayNum.Foreground = Brushes.White;
                    cell.SubText.Foreground = _palette.Accent;
                }
                else if (!inMonth)
                {
                    cell.DayNum.Foreground = _palette.TextMuted;
                    cell.SubText.Foreground = _palette.TextMuted;
                }
                else
                {
                    cell.DayNum.Foreground = isSelected ? _palette.Accent : _palette.TextPrimary;
                    cell.SubText.Foreground = isSpecial ? _palette.Accent : _palette.TextSecondary;
                }

                // 标记：只用一个点，未完成=强调色（含紧急则红），全部划去=淡绿
                cell.DotsPanel.Children.Clear();
                string key = d.ToString("yyyy-MM-dd");
                List<TempTask> dayTemps;
                if (tempByDate.TryGetValue(key, out dayTemps) && dayTemps.Count > 0)
                {
                    bool anyPending = dayTemps.Any(x => !RoutineEngine.IsTempCompletedOn(x, key));
                    bool anyUrgent = dayTemps.Any(x => !RoutineEngine.IsTempCompletedOn(x, key) && x.Priority == 2);
                    Brush dot = !anyPending ? _palette.DoneBrush : (anyUrgent ? _palette.UrgentBrush : _palette.Accent);
                    cell.DotsPanel.Children.Add(MakeDot(dot));
                }
                else if (d.Date <= DateTime.Today)
                {
                    bool anyRoutineDone = _data.Routines.Any(r => RoutineEngine.IsCompletedOn(r, key));
                    if (anyRoutineDone)
                    {
                        cell.DotsPanel.Children.Add(MakeDot(_palette.DoneBrush));
                    }
                }
            }
        }

        private Ellipse MakeDot(Brush brush)
        {
            return new Ellipse
            {
                Width = 4,
                Height = 4,
                Fill = brush,
                Margin = new Thickness(1, 0, 1, 0)
            };
        }

        private Brush GetPriorityBrush(int priority)
        {
            if (priority == 2) return _palette.UrgentBrush;
            if (priority == 1) return _palette.ImportantBrush;
            return _palette.NormalBrush;
        }

        private void RefreshTabsAndTasks()
        {
            DateTime today = DateTime.Today;
            string todayStr = today.ToString("yyyy-MM-dd");

            int futureTempCount = _data.TempTasks.Count(t => !t.Completed && RoutineEngine.GetTempEndDate(t) >= today);
            int overdueCount = _data.TempTasks.Count(t => !t.Completed && RoutineEngine.GetTempEndDate(t) < today);

            _tabButtons[1].Content = futureTempCount > 0 ? ("将来 " + futureTempCount) : "将来任务";
            _tabButtons[2].Content = "日常规律";
            _tabButtons[3].Content = overdueCount > 0 ? ("遗留 " + overdueCount) : "遗留";

            for (int i = 0; i < _tabButtons.Length; i++)
            {
                StyleTab(_tabButtons[i], i == _activeTab);
            }

            _btnPostponeOverdue.Visibility = Visibility.Collapsed;
            _taskListPanel.Children.Clear();

            if (_activeTab == 0)
            {
                RenderSelectedDayChecklist();
            }
            else if (_activeTab == 1)
            {
                RenderFutureTempTasks(todayStr);
            }
            else if (_activeTab == 2)
            {
                RenderRoutineRulesManager();
            }
            else
            {
                RenderOverdueTempTasks(todayStr);
            }

            RefreshRightMiniPanel();
        }

        private void RefreshRightMiniPanel()
        {
            if (_rightMiniList == null) return;
            _rightMiniList.Children.Clear();

            List<DayChecklistEntry> entries = RoutineEngine.GetEntriesForDate(_data, _selectedDate);
            int struckCount = entries.Count(e => e.IsStruckOut);
            string rel = GetRelativeDayLabel(_selectedDate);
            _lblRightMiniTitle.Text = entries.Count > 0
                ? string.Format("{0} · 已划 {1}/{2}", rel, struckCount, entries.Count)
                : rel + " · 暂无任务";

            if (entries.Count == 0)
            {
                _rightMiniList.Children.Add(new TextBlock
                {
                    Text = "暂无安排，点右上 ＋ 或展开左页添加",
                    FontSize = 11.5,
                    Foreground = _palette.TextMuted,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 18, 0, 12)
                });
                return;
            }

            foreach (DayChecklistEntry entry in entries)
            {
                _rightMiniList.Children.Add(CreateChecklistEntryRow(entry, false));
            }
        }

        private void RenderSelectedDayChecklist()
        {
            List<DayChecklistEntry> entries = RoutineEngine.GetEntriesForDate(_data, _selectedDate);
            int struckCount = entries.Count(e => e.IsStruckOut);
            string rel = GetRelativeDayLabel(_selectedDate);
            _lblSectionSummary.Text = entries.Count > 0
                ? string.Format("{0} · 已划 {1}/{2}", rel, struckCount, entries.Count)
                : rel;

            if (entries.Count == 0)
            {
                AddEmptyHint("这一天暂无安排\n点击下方按钮可新增周期任务或临时任务");
                return;
            }

            foreach (DayChecklistEntry entry in entries)
            {
                _taskListPanel.Children.Add(CreateChecklistEntryRow(entry, false));
            }
        }

        private void RenderFutureTempTasks(string todayStr)
        {
            DateTime today = DateTime.Today;
            var upcoming = _data.TempTasks
                .Where(t => RoutineEngine.GetTempEndDate(t) >= today)
                .OrderBy(t => t.Date)
                .ThenBy(t => t.Completed)
                .ThenByDescending(t => t.Priority)
                .ThenBy(t => string.IsNullOrEmpty(t.Time) ? "99:99" : t.Time)
                .ToList();

            int pendingCount = upcoming.Count(t => !t.Completed);
            _lblSectionSummary.Text = string.Format("待办 {0} / 共 {1} 项", pendingCount, upcoming.Count);

            if (upcoming.Count == 0)
            {
                AddEmptyHint("暂无今天及将来的临时安排\n双击日历任意日期或点下方【写入某天临时工作】即可添加");
                return;
            }

            var groups = upcoming.GroupBy(t => t.Date);
            foreach (var grp in groups)
            {
                DateTime gDate;
                string headerText = grp.Key;
                if (DateTime.TryParse(grp.Key, out gDate))
                {
                    headerText = string.Format("{0} · {1}", GetRelativeDayLabel(gDate), LunarHelper.GetChineseWeekday(gDate.DayOfWeek));
                }

                TextBlock grpHeader = new TextBlock
                {
                    Text = headerText,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = _palette.Accent,
                    Margin = new Thickness(4, 8, 0, 4)
                };
                _taskListPanel.Children.Add(grpHeader);

                foreach (TempTask t in grp)
                {
                    int span = Math.Max(1, t.DurationDays);
                    DayChecklistEntry entry = new DayChecklistEntry
                    {
                        IsRoutine = false,
                        Temp = t,
                        DateKey = t.Date,
                        Title = t.Title,
                        Note = t.Note,
                        Time = t.Time,
                        Priority = t.Priority,
                        IsStruckOut = t.Completed,
                        BadgeText = span > 1 ? string.Format("连续{0}天 (至{1:MM/dd})", span, RoutineEngine.GetTempEndDate(t)) : "临时"
                    };
                    _taskListPanel.Children.Add(CreateChecklistEntryRow(entry, false));
                }
            }
        }

        private void RenderRoutineRulesManager()
        {
            _lblSectionSummary.Text = string.Format("共 {0} 条规律", _data.Routines.Count);

            if (_data.Routines.Count == 0)
            {
                AddEmptyHint("还没有设置固定日常任务\n点击下方【写入周期日常任务】可添加每天、隔一天、工作日、每周几等规律任务");
                return;
            }

            foreach (RoutineRule rule in _data.Routines)
            {
                _taskListPanel.Children.Add(CreateRoutineRuleCard(rule));
            }
        }

        private void RenderOverdueTempTasks(string todayStr)
        {
            DateTime today = DateTime.Today;
            var overdue = _data.TempTasks
                .Where(t => !t.Completed && RoutineEngine.GetTempEndDate(t) < today)
                .OrderBy(t => t.Date)
                .ThenByDescending(t => t.Priority)
                .ToList();

            _lblSectionSummary.Text = overdue.Count > 0 ? string.Format("未划去 {0} 项", overdue.Count) : "无遗留";
            _btnPostponeOverdue.Visibility = overdue.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

            if (overdue.Count == 0)
            {
                AddEmptyHint("过去日期的临时工作已全部完成，没有遗留");
                return;
            }

            foreach (TempTask t in overdue)
            {
                int span = Math.Max(1, t.DurationDays);
                DayChecklistEntry entry = new DayChecklistEntry
                {
                    IsRoutine = false,
                    Temp = t,
                    DateKey = t.Date,
                    Title = t.Title,
                    Note = t.Note,
                    Time = t.Time,
                    Priority = t.Priority,
                    IsStruckOut = t.Completed,
                    BadgeText = span > 1 ? string.Format("{0} · {1}天", t.Date, span) : t.Date
                };
                _taskListPanel.Children.Add(CreateChecklistEntryRow(entry, true));
            }
        }

        private void AddEmptyHint(string msg)
        {
            _taskListPanel.Children.Add(new Border
            {
                Padding = new Thickness(14, 28, 14, 28),
                Child = new TextBlock
                {
                    Text = msg,
                    FontSize = 12,
                    LineHeight = 20,
                    Foreground = _palette.TextMuted,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                }
            });
        }

        /// <summary>
        /// 单条任务行（极简纸张清单美学）：左侧圆形勾选/划去按键（划去=保留删除线记录，不删除）
        /// </summary>
        private UIElement CreateChecklistEntryRow(DayChecklistEntry entry, bool isOverdueView)
        {
            Border card = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0, 0, 0, 1),
                BorderBrush = _palette.CellHoverBg,
                Margin = new Thickness(0, 0, 0, 2),
                Padding = new Thickness(6, 7, 6, 7),
                Opacity = entry.IsStruckOut ? 0.65 : 1.0
            };

            DockPanel row = new DockPanel();

            // 左侧圆形「划去 / 恢复」按键
            Brush priBrush = GetPriorityBrush(entry.Priority);
            Border strikeBtn = new Border
            {
                Width = 18,
                Height = 18,
                CornerRadius = new CornerRadius(9),
                BorderThickness = new Thickness(entry.IsStruckOut ? 0 : 1.5),
                BorderBrush = entry.IsStruckOut ? _palette.DoneBrush : priBrush,
                Background = entry.IsStruckOut ? _palette.DoneBrush : Brushes.Transparent,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 1, 10, 0),
                Cursor = Cursors.Hand,
                ToolTip = entry.IsStruckOut ? "点击取消划去（恢复未完成）" : "点击划去该项（保留划线记录，不删除）"
            };
            if (entry.IsStruckOut)
            {
                strikeBtn.Child = new TextBlock
                {
                    Text = "\uE73E",
                    FontFamily = IconFont,
                    FontSize = 10,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }
            strikeBtn.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                ToggleEntryStrikeOut(entry);
                e.Handled = true;
            };
            DockPanel.SetDock(strikeBtn, Dock.Left);
            row.Children.Add(strikeBtn);

            // 右侧悬停编辑按钮
            StackPanel rightBtns = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Top,
                Opacity = 0.0
            };
            Button btnEdit = CreateTinyRowButton("\uE70F", "编辑内容、持续时间与时段");
            btnEdit.Click += delegate(object s, RoutedEventArgs e)
            {
                EditChecklistEntry(entry);
                e.Handled = true;
            };
            rightBtns.Children.Add(btnEdit);
            DockPanel.SetDock(rightBtns, Dock.Right);
            row.Children.Add(rightBtns);

            // 中间任务正文 + 极简副行元信息
            StackPanel mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center };

            TextBlock titleTb = new TextBlock
            {
                Text = entry.Title,
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                Foreground = entry.IsStruckOut ? _palette.TextMuted : _palette.TextPrimary
            };
            if (entry.IsStruckOut)
            {
                titleTb.TextDecorations = TextDecorations.Strikethrough;
            }
            mid.Children.Add(titleTb);

            List<string> metaParts = new List<string>();
            if (isOverdueView)
            {
                metaParts.Add("原定 " + entry.BadgeText);
            }
            else if (!string.IsNullOrEmpty(entry.BadgeText) && entry.BadgeText != "临时")
            {
                metaParts.Add(entry.BadgeText);
            }
            if (!string.IsNullOrEmpty(entry.Time))
            {
                metaParts.Add(entry.Time);
            }
            if (!string.IsNullOrWhiteSpace(entry.Note))
            {
                metaParts.Add(entry.Note.Replace("\r\n", " ").Replace("\n", " "));
            }

            if (metaParts.Count > 0)
            {
                mid.Children.Add(new TextBlock
                {
                    Text = string.Join(" · ", metaParts),
                    FontSize = 11,
                    Foreground = isOverdueView ? _palette.UrgentBrush : _palette.TextSecondary,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 2, 0, 0)
                });
            }

            row.Children.Add(mid);
            card.Child = row;

            card.MouseEnter += delegate { card.Background = _palette.ItemHoverBg; rightBtns.Opacity = 1.0; };
            card.MouseLeave += delegate { card.Background = Brushes.Transparent; rightBtns.Opacity = 0.0; };
            card.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ClickCount == 2)
                {
                    EditChecklistEntry(entry);
                    e.Handled = true;
                }
            };
            card.ContextMenu = BuildEntryContextMenu(entry);

            return card;
        }

        private UIElement CreateRoutineRuleCard(RoutineRule rule)
        {
            Border card = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0, 0, 0, 1),
                BorderBrush = _palette.CellHoverBg,
                Margin = new Thickness(0, 0, 0, 2),
                Padding = new Thickness(6, 8, 6, 8),
                Opacity = rule.Enabled ? 1.0 : 0.55,
                Cursor = Cursors.Hand
            };

            DockPanel row = new DockPanel();

            StackPanel rightBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Button btnToggleEnable = CreateIconButton(rule.Enabled ? "启用中" : "已暂停", "点击暂停或恢复该条周期日常", 52);
            btnToggleEnable.Height = 22;
            btnToggleEnable.FontSize = 10.5;
            StyleIconButton(btnToggleEnable, rule.Enabled);
            btnToggleEnable.Click += delegate(object s, RoutedEventArgs e)
            {
                rule.Enabled = !rule.Enabled;
                RefreshAll();
                ScheduleSave();
                e.Handled = true;
            };

            Button btnEdit = CreateTinyRowButton("\uE70F", "修改周期、持续天数或内容");
            btnEdit.Click += delegate(object s, RoutedEventArgs e)
            {
                OpenEditRoutineDialog(rule);
                e.Handled = true;
            };

            rightBtns.Children.Add(btnToggleEnable);
            rightBtns.Children.Add(btnEdit);
            DockPanel.SetDock(rightBtns, Dock.Right);
            row.Children.Add(rightBtns);

            StackPanel mid = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            mid.Children.Add(new TextBlock
            {
                Text = rule.Title,
                FontSize = 13,
                Foreground = _palette.TextPrimary,
                TextWrapping = TextWrapping.Wrap
            });

            List<string> subParts = new List<string>();
            subParts.Add(RoutineEngine.DescribeRule(rule));
            string dur = RoutineEngine.DescribeDuration(rule);
            subParts.Add(string.IsNullOrEmpty(dur) ? "长期有效" : dur);
            if (!string.IsNullOrEmpty(rule.Time)) subParts.Add(rule.Time);
            subParts.Add("累计已划 " + (rule.CompletedDates != null ? rule.CompletedDates.Count : 0) + " 次");

            mid.Children.Add(new TextBlock
            {
                Text = string.Join(" · ", subParts),
                FontSize = 11,
                Foreground = _palette.TextSecondary,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 3, 0, 0)
            });

            row.Children.Add(mid);
            card.Child = row;

            card.MouseEnter += delegate { card.Background = _palette.ItemHoverBg; };
            card.MouseLeave += delegate { card.Background = Brushes.Transparent; };
            card.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ClickCount == 2) OpenEditRoutineDialog(rule);
            };
            return card;
        }

        private Border CreateBadge(string text, Brush fg, Brush bg)
        {
            return new Border
            {
                CornerRadius = new CornerRadius(4),
                Background = bg,
                Padding = new Thickness(5, 1, 5, 1),
                Margin = new Thickness(0, 0, 5, 0),
                Child = new TextBlock
                {
                    Text = text,
                    FontSize = 10.5,
                    Foreground = fg
                }
            };
        }

        private ContextMenu BuildEntryContextMenu(DayChecklistEntry entry)
        {
            ContextMenu menu = new ContextMenu();

            MenuItem miStrike = new MenuItem { Header = entry.IsStruckOut ? "取消划去（恢复未完成）" : "✓ 划去该任务（保留划线记录）" };
            miStrike.Click += delegate { ToggleEntryStrikeOut(entry); };
            menu.Items.Add(miStrike);

            MenuItem miEdit = new MenuItem { Header = entry.IsRoutine ? "编辑周期日常规律..." : "编辑该临时任务..." };
            miEdit.Click += delegate { EditChecklistEntry(entry); };
            menu.Items.Add(miEdit);

            menu.Items.Add(new Separator());

            if (entry.IsRoutine)
            {
                MenuItem miSkipToday = new MenuItem { Header = "仅今天跳过不显示（不影响以后）" };
                miSkipToday.Click += delegate
                {
                    if (!entry.Routine.SkippedDates.Contains(entry.DateKey))
                    {
                        entry.Routine.SkippedDates.Add(entry.DateKey);
                        RefreshAll();
                        ScheduleSave();
                    }
                };
                menu.Items.Add(miSkipToday);

                MenuItem miDelRule = new MenuItem { Header = "彻底删除整条周期规律..." };
                miDelRule.Click += delegate
                {
                    if (MessageBox.Show(this, "确定彻底删除【" + entry.Title + "】整条周期日常规律吗？", "确认删除", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        _data.Routines.Remove(entry.Routine);
                        RefreshAll();
                        ScheduleSave();
                    }
                };
                menu.Items.Add(miDelRule);
            }
            else
            {
                MenuItem miMoveToday = new MenuItem { Header = "改期到今天" };
                miMoveToday.Click += delegate
                {
                    entry.Temp.Date = DateTime.Today.ToString("yyyy-MM-dd");
                    RefreshAll();
                    ScheduleSave();
                };
                menu.Items.Add(miMoveToday);

                MenuItem miMoveTomorrow = new MenuItem { Header = "顺延一天 (+1天)" };
                miMoveTomorrow.Click += delegate
                {
                    DateTime dt;
                    if (!DateTime.TryParse(entry.Temp.Date, out dt)) dt = DateTime.Today;
                    entry.Temp.Date = dt.AddDays(1).ToString("yyyy-MM-dd");
                    RefreshAll();
                    ScheduleSave();
                };
                menu.Items.Add(miMoveTomorrow);

                menu.Items.Add(new Separator());

                MenuItem miDelTemp = new MenuItem { Header = "彻底删除该任务" };
                miDelTemp.Click += delegate
                {
                    _data.TempTasks.Remove(entry.Temp);
                    RefreshAll();
                    ScheduleSave();
                };
                menu.Items.Add(miDelTemp);
            }

            return menu;
        }

        private void ToggleEntryStrikeOut(DayChecklistEntry entry)
        {
            bool nextState = !entry.IsStruckOut;
            if (entry.IsRoutine)
            {
                RoutineEngine.SetCompletedOn(entry.Routine, entry.DateKey, nextState);
            }
            else if (entry.Temp != null)
            {
                RoutineEngine.SetTempCompletedOn(entry.Temp, entry.DateKey, nextState);
            }
            RefreshCalendar();
            RefreshTabsAndTasks();
            ScheduleSave();
        }

        private void EditChecklistEntry(DayChecklistEntry entry)
        {
            if (entry.IsRoutine && entry.Routine != null)
            {
                OpenEditRoutineDialog(entry.Routine);
            }
            else if (!entry.IsRoutine && entry.Temp != null)
            {
                OpenEditTempDialog(entry.Temp);
            }
        }

        private void OpenNewRoutineDialog()
        {
            RoutineRule rule = new RoutineRule
            {
                StartDate = _selectedDate.ToString("yyyy-MM-dd"),
                WeekDays = new List<int> { RoutineEngine.ToIsoWeekday(_selectedDate.DayOfWeek) },
                MonthDay = _selectedDate.Day
            };
            RoutineEditDialog dlg = new RoutineEditDialog(rule, _palette, this, true);
            dlg.ShowDialog();
            if (dlg.Saved)
            {
                _data.Routines.Add(rule);
                RefreshAll();
                ScheduleSave();
            }
        }

        private void OpenEditRoutineDialog(RoutineRule rule)
        {
            RoutineEditDialog dlg = new RoutineEditDialog(rule, _palette, this, false);
            dlg.ShowDialog();
            if (dlg.Deleted)
            {
                _data.Routines.Remove(rule);
            }
            if (dlg.Saved || dlg.Deleted)
            {
                RefreshAll();
                ScheduleSave();
            }
        }

        private void OpenNewTempTaskDialog(DateTime defaultDate)
        {
            TempTask task = new TempTask
            {
                Date = defaultDate.ToString("yyyy-MM-dd")
            };
            TempTaskEditDialog dlg = new TempTaskEditDialog(task, _palette, this, true);
            dlg.ShowDialog();
            if (dlg.Saved)
            {
                _data.TempTasks.Add(task);
                DateTime targetDt;
                if (DateTime.TryParse(task.Date, out targetDt))
                {
                    _selectedDate = targetDt;
                    _displayMonth = new DateTime(targetDt.Year, targetDt.Month, 1);
                }
                RefreshAll();
                ScheduleSave();
            }
        }

        private void OpenEditTempDialog(TempTask task)
        {
            TempTaskEditDialog dlg = new TempTaskEditDialog(task, _palette, this, false);
            dlg.ShowDialog();
            if (dlg.Deleted)
            {
                _data.TempTasks.Remove(task);
            }
            if (dlg.Saved || dlg.Deleted)
            {
                RefreshAll();
                ScheduleSave();
            }
        }

        private void AddFromQuickInput()
        {
            string raw = (_txtNewTask.Text ?? "").Trim();
            if (string.IsNullOrEmpty(raw)) return;

            string timeStr = "";
            string title = raw;

            // 支持快捷输入单点时间或时间段，例如 "14:30 组会" 或 "14:30-16:00 组会"
            Regex rxRange = new Regex(@"^([01]?\d|2[0-3])[:：]([0-5]\d)\s*[-~～—－]\s*([01]?\d|2[0-3])[:：]([0-5]\d)\s+(.+)$");
            Match mr = rxRange.Match(raw);
            if (mr.Success)
            {
                string s = int.Parse(mr.Groups[1].Value).ToString("D2") + ":" + mr.Groups[2].Value;
                string e = int.Parse(mr.Groups[3].Value).ToString("D2") + ":" + mr.Groups[4].Value;
                timeStr = s + "-" + e;
                title = mr.Groups[5].Value.Trim();
            }
            else
            {
                Regex rx = new Regex(@"^([01]?\d|2[0-3])[:：]([0-5]\d)\s+(.+)$");
                Match m = rx.Match(raw);
                if (m.Success)
                {
                    timeStr = int.Parse(m.Groups[1].Value).ToString("D2") + ":" + m.Groups[2].Value;
                    title = m.Groups[3].Value.Trim();
                }
            }

            // 读取快捷持续天数（自己填）
            int quickDur = 0;
            string rawQuickDur = (_txtQuickDuration != null ? _txtQuickDuration.Text : "").Trim();
            if (!string.IsNullOrEmpty(rawQuickDur))
            {
                int parsedDur;
                if (int.TryParse(rawQuickDur, out parsedDur) && parsedDur > 0 && parsedDur <= 3650)
                {
                    quickDur = parsedDur;
                }
            }

            if (_quickModeIndex == 0)
            {
                TempTask task = new TempTask
                {
                    Date = _selectedDate.ToString("yyyy-MM-dd"),
                    DurationDays = Math.Max(1, quickDur),
                    Title = title,
                    Time = timeStr,
                    Priority = _newTaskPriority
                };
                _data.TempTasks.Add(task);
            }
            else
            {
                RoutineRule rule = new RoutineRule
                {
                    Title = title,
                    Time = timeStr,
                    Priority = _newTaskPriority,
                    StartDate = _selectedDate.ToString("yyyy-MM-dd"),
                    DurationDays = quickDur,
                    EndDate = quickDur > 0 ? _selectedDate.AddDays(quickDur - 1).ToString("yyyy-MM-dd") : ""
                };
                if (_quickModeIndex == 1) rule.RuleType = "daily";
                else if (_quickModeIndex == 2) { rule.RuleType = "interval"; rule.IntervalDays = 2; }
                else if (_quickModeIndex == 3) rule.RuleType = "workdays";
                else if (_quickModeIndex == 4) rule.RuleType = "weekends";
                else if (_quickModeIndex == 5) { rule.RuleType = "weekly"; rule.WeekDays = new List<int> { 1 }; }

                _data.Routines.Add(rule);
            }

            _txtNewTask.Text = "";
            if (_activeTab == 3) _activeTab = 0;
            RefreshAll();
            ScheduleSave();
        }

        private void OnPostponeOverdueClick(object sender, RoutedEventArgs e)
        {
            DateTime today = DateTime.Today;
            string todayStr = today.ToString("yyyy-MM-dd");
            foreach (TempTask t in _data.TempTasks)
            {
                if (!t.Completed && RoutineEngine.GetTempEndDate(t) < today)
                {
                    t.Date = todayStr;
                    t.DurationDays = 1;
                }
            }
            _selectedDate = today;
            _activeTab = 0;
            RefreshAll();
            ScheduleSave();
        }

        private void OnCalendarMouseWheel(object sender, MouseWheelEventArgs e)
        {
            _displayMonth = e.Delta > 0 ? _displayMonth.AddMonths(-1) : _displayMonth.AddMonths(1);
            RefreshCalendar();
            e.Handled = true;
        }

        private void OnClockTick(object sender, EventArgs e)
        {
            RefreshHeaderClock();

            if (DateTime.Today != _knownToday)
            {
                if (_selectedDate.Date == _knownToday.Date)
                {
                    _selectedDate = DateTime.Today;
                    _displayMonth = new DateTime(_selectedDate.Year, _selectedDate.Month, 1);
                }
                _knownToday = DateTime.Today;
                RefreshAll();
            }

            // 检查今日临时任务和今日周期日常任务的提醒时间
            DateTime today = DateTime.Today;
            string todayStr = today.ToString("yyyy-MM-dd");
            string nowHm = DateTime.Now.ToString("HH:mm");
            bool dirty = false;

            foreach (TempTask t in _data.TempTasks)
            {
                int dayIdx, totalDays;
                if (RoutineEngine.TempMatchesDate(t, today, out dayIdx, out totalDays) &&
                    !RoutineEngine.IsTempCompletedOn(t, todayStr) &&
                    RoutineEngine.GetStartHm(t.Time) == nowHm &&
                    t.RemindedDate != todayStr)
                {
                    t.RemindedDate = todayStr;
                    dirty = true;
                    try { SystemSounds.Asterisk.Play(); } catch { }
                    ShowTrayTip("临时任务提醒 (" + t.Time + ")", t.Title);
                }
            }

            foreach (RoutineRule r in _data.Routines)
            {
                if (RoutineEngine.MatchesDate(r, today) &&
                    !RoutineEngine.IsCompletedOn(r, todayStr) &&
                    RoutineEngine.GetStartHm(r.Time) == nowHm &&
                    r.LastRemindedDate != todayStr)
                {
                    r.LastRemindedDate = todayStr;
                    dirty = true;
                    try { SystemSounds.Asterisk.Play(); } catch { }
                    ShowTrayTip("日常任务提醒 (" + r.Time + ")", r.Title);
                }
            }

            if (dirty) SaveCurrentState();
        }

        private void InitSystemTray()
        {
            _trayIcon = new WinForms.NotifyIcon();
            _trayIcon.Text = "桌面日历清单（单击显示/隐藏，右键菜单）";
            try
            {
                string exePath = Assembly.GetExecutingAssembly().Location;
                _trayIcon.Icon = Drawing.Icon.ExtractAssociatedIcon(exePath);
            }
            catch
            {
                _trayIcon.Icon = Drawing.SystemIcons.Application;
            }
            _trayIcon.Visible = true;

            WinForms.ContextMenuStrip menu = new WinForms.ContextMenuStrip();

            WinForms.ToolStripMenuItem miShow = new WinForms.ToolStripMenuItem("显示 / 唤醒日历清单");
            miShow.Click += delegate { ShowAndRestoreWidget(); };
            menu.Items.Add(miShow);

            _menuUnlock = new WinForms.ToolStripMenuItem("解锁位置与鼠标穿透 (Ctrl+Alt+L)");
            _menuUnlock.Click += delegate
            {
                _data.Settings.ClickThrough = false;
                _data.Settings.LockedPosition = false;
                ApplyWindowModeAndSave();
                ShowAndRestoreWidget();
            };
            menu.Items.Add(_menuUnlock);

            menu.Items.Add(new WinForms.ToolStripSeparator());

            _menuModeDesktop = new WinForms.ToolStripMenuItem("挂靠模式：桌面挂件（底层常驻）");
            _menuModeDesktop.Click += delegate { SetPinModeFromMenu(0); };
            _menuModeTop = new WinForms.ToolStripMenuItem("挂靠模式：窗口置顶（最前显示）");
            _menuModeTop.Click += delegate { SetPinModeFromMenu(1); };
            _menuModeNormal = new WinForms.ToolStripMenuItem("挂靠模式：普通窗口");
            _menuModeNormal.Click += delegate { SetPinModeFromMenu(2); };
            menu.Items.Add(_menuModeDesktop);
            menu.Items.Add(_menuModeTop);
            menu.Items.Add(_menuModeNormal);

            menu.Items.Add(new WinForms.ToolStripSeparator());

            _menuAutoStart = new WinForms.ToolStripMenuItem("开机自动启动");
            _menuAutoStart.Checked = Win32DesktopHelper.IsAutoStartEnabled();
            _menuAutoStart.Click += delegate { ToggleAutoStart(); };
            menu.Items.Add(_menuAutoStart);

            WinForms.ToolStripMenuItem miExport = new WinForms.ToolStripMenuItem("导出清单为 Markdown...");
            miExport.Click += delegate
            {
                WinForms.SaveFileDialog sfd = new WinForms.SaveFileDialog
                {
                    Title = "导出日常清单为 Markdown",
                    Filter = "Markdown 文档 (*.md)|*.md",
                    FileName = "日常任务清单_" + DateTime.Today.ToString("yyyyMMdd") + ".md"
                };
                if (sfd.ShowDialog() == WinForms.DialogResult.OK)
                {
                    DataStore.ExportMarkdown(_data, sfd.FileName);
                    ShowTrayTip("导出成功", "已保存至：" + sfd.FileName);
                }
            };
            menu.Items.Add(miExport);

            WinForms.ToolStripMenuItem miDataDir = new WinForms.ToolStripMenuItem("打开本地数据目录");
            miDataDir.Click += delegate
            {
                try { Process.Start("explorer.exe", DataStore.DataDir); } catch { }
            };
            menu.Items.Add(miDataDir);

            menu.Items.Add(new WinForms.ToolStripSeparator());

            WinForms.ToolStripMenuItem miExit = new WinForms.ToolStripMenuItem("退出程序");
            miExit.Click += delegate
            {
                _isExiting = true;
                Close();
            };
            menu.Items.Add(miExit);

            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.MouseClick += delegate(object s, WinForms.MouseEventArgs e)
            {
                if (e.Button == WinForms.MouseButtons.Left)
                {
                    if (IsVisible)
                    {
                        if (_data.Settings.PinMode == 0) Activate();
                        else Hide();
                    }
                    else
                    {
                        ShowAndRestoreWidget();
                    }
                }
            };
        }

        private void SetPinModeFromMenu(int mode)
        {
            _data.Settings.PinMode = mode;
            ShowInTaskbar = (mode == 2);
            ShowAndRestoreWidget();
            ApplyWindowModeAndSave();
        }

        private void ShowAndRestoreWidget()
        {
            if (!IsVisible) Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            Win32DesktopHelper.ApplyWindowMode(this, _data.Settings.PinMode, _data.Settings.ClickThrough);
        }

        private void ToggleLeftPage()
        {
            double rightEdge = Left + Width;
            bool nextExpanded = !_data.Settings.TaskPanelExpanded;

            if (_data.Settings.TaskPanelExpanded)
            {
                _data.Settings.ExpandedWidth = Math.Max(680, Width);
            }
            else
            {
                _data.Settings.CollapsedWidth = Math.Max(395, Width);
            }

            _data.Settings.TaskPanelExpanded = nextExpanded;
            MinWidth = nextExpanded ? 680 : 395;
            MinHeight = nextExpanded ? 420 : 580;

            double targetW = nextExpanded
                ? Math.Max(680, _data.Settings.ExpandedWidth)
                : Math.Max(395, _data.Settings.CollapsedWidth);

            Width = targetW;
            if (!nextExpanded && Height < 600)
            {
                Height = 600;
            }
            Left = Math.Max(SystemParameters.WorkArea.Left, rightEdge - targetW);

            ApplyThemeAndSettings();
            ScheduleSave();
        }

        private void ToggleAutoStart()
        {
            bool next = !Win32DesktopHelper.IsAutoStartEnabled();
            string exePath = Assembly.GetExecutingAssembly().Location;
            if (Win32DesktopHelper.SetAutoStart(next, exePath))
            {
                ApplyThemeAndSettings();
            }
            else
            {
                MessageBox.Show(this, "未能修改开机自启动设置，请检查系统权限或杀毒软件拦截。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void SyncTrayMenuState()
        {
            if (_menuModeDesktop == null) return;
            _menuModeDesktop.Checked = (_data.Settings.PinMode == 0);
            _menuModeTop.Checked = (_data.Settings.PinMode == 1);
            _menuModeNormal.Checked = (_data.Settings.PinMode == 2);
            _menuUnlock.Enabled = (_data.Settings.ClickThrough || _data.Settings.LockedPosition);
            if (_menuAutoStart != null)
            {
                _menuAutoStart.Checked = Win32DesktopHelper.IsAutoStartEnabled();
            }
        }

        private void ShowTrayTip(string title, string text)
        {
            if (_trayIcon == null) return;
            _trayIcon.BalloonTipTitle = title;
            _trayIcon.BalloonTipText = text;
            _trayIcon.BalloonTipIcon = WinForms.ToolTipIcon.Info;
            _trayIcon.ShowBalloonTip(3500);
        }

        private void ApplyWindowModeAndSave()
        {
            Win32DesktopHelper.ApplyWindowMode(this, _data.Settings.PinMode, _data.Settings.ClickThrough);
            ApplyThemeAndSettings();
            ScheduleSave();
        }

        private void ScheduleSaveWindowBounds()
        {
            if (!IsLoaded) return;
            if (WindowState == WindowState.Normal)
            {
                _data.Settings.WindowLeft = Left;
                _data.Settings.WindowTop = Top;
                _data.Settings.WindowWidth = Width;
                _data.Settings.WindowHeight = Height;
                ScheduleSave();
            }
        }

        private void ScheduleSave()
        {
            if (_saveDebounceTimer == null) return;
            _saveDebounceTimer.Stop();
            _saveDebounceTimer.Start();
        }

        private void SaveCurrentState()
        {
            if (WindowState == WindowState.Normal)
            {
                _data.Settings.WindowLeft = Left;
                _data.Settings.WindowTop = Top;
                _data.Settings.WindowWidth = Width;
                _data.Settings.WindowHeight = Height;
            }
            DataStore.Save(_data);
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_isExiting)
            {
                e.Cancel = true;
                Hide();
                return;
            }

            _clockTimer.Stop();
            _saveDebounceTimer.Stop();
            SaveCurrentState();
            Win32DesktopHelper.UnregisterGlobalUnlockHotkey(this);
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
        }

        private static string GetRelativeDayLabel(DateTime dt)
        {
            int diff = (dt.Date - DateTime.Today).Days;
            if (diff == 0) return string.Format("{0:MM月dd日} 今天", dt);
            if (diff == 1) return string.Format("{0:MM月dd日} 明天", dt);
            if (diff == 2) return string.Format("{0:MM月dd日} 后天", dt);
            if (diff == -1) return string.Format("{0:MM月dd日} 昨天", dt);
            if (diff > 2) return string.Format("{0:MM月dd日} ({1}天后)", dt, diff);
            return string.Format("{0:MM月dd日} ({1}天前)", dt, -diff);
        }

        private static readonly FontFamily IconFont = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        private Button CreateIconButton(string content, string tooltip, double width)
        {
            Button b = new Button
            {
                Content = content,
                Height = 26,
                Cursor = Cursors.Hand,
                Margin = new Thickness(2, 0, 0, 0),
                Padding = new Thickness(8, 0, 8, 0),
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                FontSize = 12,
                FocusVisualStyle = null
            };
            if (!double.IsNaN(width)) { b.Width = width; b.Padding = new Thickness(0); }
            if (!string.IsNullOrEmpty(tooltip)) b.ToolTip = tooltip;

            // 幽灵按钮：默认透明，悬停时叠加一层前景色的极淡蒙版（深浅主题通用）
            string xaml = @"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
    <Grid>
        <Border CornerRadius='7' Background='{TemplateBinding Background}'/>
        <Border x:Name='hv' CornerRadius='7' Background='{TemplateBinding Foreground}' Opacity='0'/>
        <ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='Center' VerticalAlignment='Center'/>
    </Grid>
    <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='hv' Property='Opacity' Value='0.08'/>
        </Trigger>
        <Trigger Property='IsPressed' Value='True'>
            <Setter TargetName='hv' Property='Opacity' Value='0.15'/>
        </Trigger>
    </ControlTemplate.Triggers>
</ControlTemplate>";
            b.Template = (ControlTemplate)XamlReader.Parse(xaml);
            return b;
        }

        private Button CreateGlyphButton(string glyph, string tooltip, double size)
        {
            Button b = CreateIconButton(glyph, tooltip, size);
            b.Height = size;
            b.FontFamily = IconFont;
            b.FontSize = 13;
            return b;
        }

        private Button CreateTabButton(string text)
        {
            Button b = new Button
            {
                Content = text,
                Height = 30,
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 0, 16, 0),
                Padding = new Thickness(0),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                FontSize = 13,
                FocusVisualStyle = null
            };
            string xaml = @"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
    <Grid Background='Transparent'>
        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' Margin='0,0,0,3'/>
        <Border Height='2' CornerRadius='1' VerticalAlignment='Bottom' Background='{TemplateBinding BorderBrush}'/>
    </Grid>
</ControlTemplate>";
            b.Template = (ControlTemplate)XamlReader.Parse(xaml);
            return b;
        }

        private void StyleTab(Button b, bool active)
        {
            b.Foreground = active ? _palette.TextPrimary : _palette.TextSecondary;
            b.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
            b.BorderBrush = active ? _palette.Accent : Brushes.Transparent;
        }

        private static UIElement IconText(string glyph, string text)
        {
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new TextBlock
            {
                Text = glyph,
                FontFamily = IconFont,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 1, 6, 0)
            });
            sp.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center });
            return sp;
        }

        private Button CreateTinyRowButton(string glyph, string tooltip)
        {
            Button b = CreateGlyphButton(glyph, tooltip, 24);
            b.FontSize = 12;
            b.Foreground = _palette.TextSecondary;
            return b;
        }

        private void StyleIconButton(Button b, bool active)
        {
            if (b == null) return;
            b.Background = active ? _palette.AccentSoftBg : Brushes.Transparent;
            b.Foreground = active ? _palette.Accent : _palette.TextSecondary;
        }

        private void StylePrimaryButton(Button b)
        {
            b.Background = _palette.Accent;
            b.Foreground = Brushes.White;
        }

        private static Style CreateMinimalScrollBarStyle()
        {
            string xaml = @"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
       xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
       TargetType='ScrollBar'>
    <Setter Property='Width' Value='5'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Template'>
        <Setter.Value>
            <ControlTemplate TargetType='ScrollBar'>
                <Grid Width='5' Background='Transparent'>
                    <Track x:Name='PART_Track' IsDirectionReversed='true'>
                        <Track.Thumb>
                            <Thumb>
                                <Thumb.Template>
                                    <ControlTemplate TargetType='Thumb'>
                                        <Border CornerRadius='2.5' Background='#5594A3B8'/>
                                    </ControlTemplate>
                                </Thumb.Template>
                            </Thumb>
                        </Track.Thumb>
                    </Track>
                </Grid>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>";
            return (Style)XamlReader.Parse(xaml);
        }
    }
}
