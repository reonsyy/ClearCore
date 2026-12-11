using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Threading.Tasks;
using System.Windows.Threading;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using ComboBox = System.Windows.Controls.ComboBox;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using MessageBox = System.Windows.MessageBox;
using Orientation = System.Windows.Controls.Orientation;
using Panel = System.Windows.Controls.Panel;
using ProgressBar = System.Windows.Controls.ProgressBar;
using TextBox = System.Windows.Controls.TextBox;
using Cursors = System.Windows.Input.Cursors;

namespace SaveroApp
{
    public class MainWindow : Window
    {
        private AppConfig _config;

        // Views
        private Grid _backupView;
        private ScrollViewer _otherView;
        private string _activeTab = "BACKUP";

        // Navigation tab buttons (All 7 pills in unified header)
        private Button _tabBtnScanner;
        private Button _tabBtnAddProgram;
        private Button _tabBtnBackup;
        private Button _btnBackupNow;
        private Button _tabBtnRestore;
        private Button _btnOpenStorage;
        private Button _tabBtnOther;

        // Header controls
        private Grid _appLogoIcon;
        private TextBlock _appTitleText;
        private TextBlock _appSubtitleText;
        private TextBlock _itemsCountText;
        private TextBlock _lastBackupText;
        private ProgressBar _progressBar;
        private TextBlock _actionStatusText;

        // Backup View controls
        private TextBlock _trackedHeader;
        private StackPanel _cardsPanel;
        private Button _btnFilterAll;
        private Button _btnFilterGames;
        private Button _btnFilterApps;
        private string _currentFilter = "ALL";

        // Other View (Settings) controls
        private ConstellationCanvas _bgCanvas;
        private ComboBox _langCombo;
        private ComboBox _themeCombo;
        private CheckBox _chkBgAnim;
        private CheckBox _chkOverrideThreads;
        private CheckBox _chkExcludeScreenshots;
        private CheckBox _chkShowDeselected;
        private CheckBox _chkShowUnchanged;
        private CheckBox _chkShowUnscanned;
        private CheckBox _chkCloudSteam;
        private CheckBox _chkCloudEpic;
        private CheckBox _chkCloudGOG;
        private CheckBox _chkCloudOrigin;
        private CheckBox _chkCloudUplay;

        private TextBlock _retentionFullText;
        private TextBlock _retentionDiffText;
        private ComboBox _formatCombo;
        private CheckBox _chkStartup;
        private CheckBox _chkShutdown;
        private CheckBox _chkOnlyConstructive;
        private TextBox _storagePathBox;

        private TextBox _manifestUrlBox;
        private TextBlock _manifestCheckedText;
        private TextBlock _manifestUpdatedText;
        private Button _btnUpdateManifest;
        private StackPanel _rootsStack;
        private StackPanel _exclusionPathsStack;
        private StackPanel _exclusionRegistryStack;
        private StackPanel _redirectsStack;
        private CheckBox _chkRevRedir;

        private TextBox _rclonePathBox;
        private TextBox _rcloneArgsBox;
        private ComboBox _rcloneRemotesCombo;
        private Border _rcloneStatusBorder;
        private TextBlock _rcloneStatusText;
        private Button _btnGetRclone;
        private Button _btnSyncCloudNow;
        private CheckBox _chkSyncCloudOnBackup;

        // Dynamic elements for localization and theme
        private List<Tuple<TextBlock, string>> _locTextBlocks = new List<Tuple<TextBlock, string>>();
        private List<Tuple<CheckBox, string, string>> _locCheckBoxes = new List<Tuple<CheckBox, string, string>>();
        private List<Tuple<Button, string>> _locButtons = new List<Tuple<Button, string>>();
        private List<Tuple<Button, string, string>> _locInfoButtons = new List<Tuple<Button, string, string>>();

        // Themed elements collections
        private Border _headerBorder;
        private Button _btnBrowseStorage;
        private List<Border> _settingsBoxes = new List<Border>();
        private List<TextBlock> _sectionHeaderTexts = new List<TextBlock>();
        private List<Button> _infoButtons = new List<Button>();
        private List<TextBlock> _labels = new List<TextBlock>();
        private List<CheckBox> _checkBoxes = new List<CheckBox>();
        private List<TextBox> _textBoxes = new List<TextBox>();
        private List<ComboBox> _comboBoxes = new List<ComboBox>();

        public MainWindow()
        {
            _config = BackupEngine.LoadConfig();
            I18n.CurrentLanguage = _config.language;

            Title = I18n.T("AppTitle");
            Width = 1240;
            Height = 840;
            MinWidth = 980;
            MinHeight = 650;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI, sans-serif");
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            WindowHelper.ApplyTitleBarTheme(this, _config.theme != "light");

            BuildUI();
            RefreshCards();
            SwitchTab("BACKUP");
            ApplyTheme(_config.theme);

            // Регистрация/обновление задач автозапуска и завершения Windows
            ScheduleManager.UpdateTasks(_config);
            BackupEngine.SyncScannerConfig(_config);

            // Обработка сигнала выключения/перезагрузки Windows при открытом приложении
            try
            {
                Microsoft.Win32.SystemEvents.SessionEnding += (s, e) =>
                {
                    try
                    {
                        var cfgNow = BackupEngine.LoadConfig();
                        if (cfgNow != null && cfgNow.autoOnShutdown)
                        {
                            BackupEngine.PerformBackup(cfgNow);
                        }
                    }
                    catch { }
                };
            }
            catch { }

            // Wire mouse events for interactive background constellation
            PreviewMouseMove += (s, e) =>
            {
                if (_bgCanvas != null && _bgCanvas.IsActive)
                    _bgCanvas.SetMousePos(e.GetPosition(_bgCanvas));
            };
            MouseLeave += (s, e) =>
            {
                if (_bgCanvas != null)
                    _bgCanvas.SetMousePos(null);
            };
            PreviewMouseDown += (s, e) =>
            {
                if (_bgCanvas != null && _bgCanvas.IsActive)
                    _bgCanvas.HandleMouseDown(e.GetPosition(_bgCanvas));
            };
            PreviewMouseUp += (s, e) =>
            {
                if (_bgCanvas != null && _bgCanvas.IsActive)
                    _bgCanvas.HandleMouseUp();
            };
        }

        private void BuildUI()
        {
            var mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Top Header & Tabs
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: Progress Bar
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 2: Content (Backup or Other)

            // Animated Origami Constellation Background
            _bgCanvas = new ConstellationCanvas();
            _bgCanvas.IsActive = _config.enableBackgroundAnimation;
            Grid.SetRowSpan(_bgCanvas, 3);
            Panel.SetZIndex(_bgCanvas, -1);
            mainGrid.Children.Add(_bgCanvas);

            // ==========================================
            // 0. TOP HEADER WITH NAVIGATION TABS
            // ==========================================
            _headerBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(24, 27, 38)), // #181B26
                BorderBrush = new SolidColorBrush(Color.FromRgb(45, 50, 70)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(28, 10, 28, 12)
            };

            var headerStack = new StackPanel { Orientation = Orientation.Vertical };

            // Row 0: Stats on Right (clean header without duplicate logo/title)
            var titleAndStatsGrid = new Grid();
            titleAndStatsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Left spacer
            titleAndStatsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Right: Stats

            // Right: Stats & Last Backup Info
            var statsBox = new StackPanel { Orientation = Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };

            var backupRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            _lastBackupText = new TextBlock
            {
                Text = I18n.T("LastBackupLabel") + " " + (_config.lastBackupTime ?? I18n.T("NeverBackedUp")),
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(209, 213, 219))
            };
            backupRow.Children.Add(_lastBackupText);

            _actionStatusText = new TextBlock
            {
                Text = "",
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(52, 211, 153))
            };
            backupRow.Children.Add(_actionStatusText);
            statsBox.Children.Add(backupRow);

            _itemsCountText = new TextBlock
            {
                Text = I18n.T("TotalItemsLabel", _config.items.Count, _config.items.Count(x => x.enabled)),
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 3, 0, 0)
            };
            statsBox.Children.Add(_itemsCountText);

            Grid.SetColumn(statsBox, 1);
            titleAndStatsGrid.Children.Add(statsBox);

            headerStack.Children.Add(titleAndStatsGrid);

            // Row 1: Centered Navigation Tabs (All 6 pills unified, responsive WrapPanel)
            var tabsPanel = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 0)
            };

            _tabBtnScanner = CreateNavPill("TabScanner", "SCANNER");
            _tabBtnAddProgram = CreateNavPill("TabAddProgram", "ADD_PROGRAM");
            _tabBtnBackup = CreateNavPill("TabBackup", "BACKUP");
            _btnBackupNow = CreateNavPill("BtnBackupNow", "BACKUP_NOW");
            _tabBtnRestore = CreateNavPill("TabRestore", "RESTORE");
            _btnOpenStorage = CreateNavPill("BtnOpenStorage", "OPEN_STORAGE");

            tabsPanel.Children.Add(_tabBtnScanner);
            tabsPanel.Children.Add(_tabBtnAddProgram);
            tabsPanel.Children.Add(_tabBtnBackup);
            tabsPanel.Children.Add(_btnBackupNow);
            tabsPanel.Children.Add(_tabBtnRestore);
            tabsPanel.Children.Add(_btnOpenStorage);

            headerStack.Children.Add(tabsPanel);

            _headerBorder.Child = headerStack;
            Grid.SetRow(_headerBorder, 0);
            mainGrid.Children.Add(_headerBorder);

            // ==========================================
            // 1. PROGRESS BAR (Active only during backup)
            // ==========================================
            _progressBar = new ProgressBar
            {
                Height = 5,
                Margin = new Thickness(0, 0, 0, 0),
                Foreground = new SolidColorBrush(Color.FromRgb(99, 102, 241)),
                Background = new SolidColorBrush(Color.FromRgb(30, 35, 48)),
                BorderThickness = new Thickness(0),
                Visibility = Visibility.Collapsed
            };
            Grid.SetRow(_progressBar, 1);
            mainGrid.Children.Add(_progressBar);

            // ==========================================
            // 2. MAIN VIEWS (Backup View & Other/Settings View)
            // ==========================================
            var contentGrid = new Grid();

            // View 1: Backup View
            BuildBackupView();
            contentGrid.Children.Add(_backupView);

            // View 2: Other/Settings View
            BuildOtherView();
            contentGrid.Children.Add(_otherView);

            Grid.SetRow(contentGrid, 2);
            mainGrid.Children.Add(contentGrid);

            // ==========================================
            // 3. FLOATING SETTINGS BUTTON (Bottom-Right)
            // ==========================================
            _tabBtnOther = CreateFloatingSettingsButton();
            Grid.SetRow(_tabBtnOther, 2);
            Panel.SetZIndex(_tabBtnOther, 50);
            mainGrid.Children.Add(_tabBtnOther);

            Content = mainGrid;
        }

        private Button CreateFloatingSettingsButton()
        {
            var gearPath = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M19.14,12.94 C19.18,12.64 19.2,12.33 19.2,12 C19.2,11.67 19.18,11.36 19.14,11.06 L21.16,9.48 C21.34,9.34 21.39,9.07 21.28,8.87 L19.36,5.55 C19.24,5.35 18.99,5.27 18.77,5.35 L16.38,6.31 C15.88,5.93 15.35,5.61 14.76,5.37 L14.4,2.83 C14.36,2.6 14.16,2.44 13.92,2.44 L10.08,2.44 C9.84,2.44 9.64,2.6 9.6,2.83 L9.24,5.37 C8.65,5.61 8.12,5.94 7.62,6.31 L5.23,5.35 C5.01,5.27 4.76,5.35 4.64,5.55 L2.72,8.87 C2.6,9.08 2.66,9.34 2.84,9.48 L4.86,11.06 C4.82,11.36 4.8,11.68 4.8,12 C4.8,12.32 4.82,12.64 4.86,12.94 L2.84,14.52 C2.66,14.66 2.61,14.93 2.72,15.13 L4.64,18.45 C4.76,18.65 5.01,18.73 5.23,18.65 L7.62,17.69 C8.12,18.07 8.65,18.39 9.24,18.63 L9.6,21.17 C9.64,21.4 9.84,21.56 10.08,21.56 L13.92,21.56 C14.16,21.56 14.36,21.4 14.4,21.17 L14.76,18.63 C15.35,18.39 15.88,18.06 16.38,17.69 L18.77,18.65 C18.99,18.73 19.24,18.65 19.36,18.45 L21.28,15.13 C21.4,14.92 21.34,14.66 21.16,14.52 L19.14,12.94 Z M12,15.6 C10.01,15.6 8.4,13.99 8.4,12 C8.4,10.01 10.01,8.4 12,8.4 C13.99,8.4 15.6,10.01 15.6,12 C15.6,13.99 13.99,15.6 12,15.6 Z"),
                Fill = new TemplateBindingExtension(Button.ForegroundProperty) != null ? Brushes.White : Brushes.White,
                Stretch = Stretch.Uniform,
                Width = 22,
                Height = 22
            };
            // Bind icon fill to button Foreground via Viewbox/Path in ControlTemplate
            var btn = new Button
            {
                Tag = "OTHER",
                Width = 48,
                Height = 48,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 22, 22),
                Cursor = Cursors.Hand,
                BorderThickness = new Thickness(1),
                ToolTip = I18n.T("TabOtherTip"),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 14,
                    ShadowDepth = 3,
                    Opacity = 0.45
                }
            };

            var tpl = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(24));

            var vbFactory = new FrameworkElementFactory(typeof(Viewbox));
            vbFactory.SetValue(Viewbox.WidthProperty, 22.0);
            vbFactory.SetValue(Viewbox.HeightProperty, 22.0);
            vbFactory.SetValue(Viewbox.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            vbFactory.SetValue(Viewbox.VerticalAlignmentProperty, VerticalAlignment.Center);

            var pathFactory = new FrameworkElementFactory(typeof(System.Windows.Shapes.Path));
            pathFactory.SetValue(System.Windows.Shapes.Path.DataProperty, gearPath.Data);
            pathFactory.SetValue(System.Windows.Shapes.Path.FillProperty, new TemplateBindingExtension(Button.ForegroundProperty));
            pathFactory.SetValue(System.Windows.Shapes.Path.StretchProperty, Stretch.Uniform);

            vbFactory.AppendChild(pathFactory);
            borderFactory.AppendChild(vbFactory);
            tpl.VisualTree = borderFactory;
            btn.Template = tpl;

            btn.Click += (s, e) =>
            {
                SwitchTab(_activeTab == "OTHER" ? "BACKUP" : "OTHER");
            };

            btn.MouseEnter += (s, e) =>
            {
                if (_activeTab == "OTHER") return;
                bool isLight = _config.theme == "light";
                btn.Background = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(49, 58, 86));
                btn.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White;
            };
            btn.MouseLeave += (s, e) =>
            {
                UpdateNavPillsTheme();
            };

            return btn;
        }

        // ==========================================
        // NAVIGATION PILLS CREATOR
        // ==========================================
        private Button CreateNavPill(string locKey, string tag)
        {
            var btn = new Button
            {
                Content = I18n.T(locKey),
                Tag = tag,
                Background = new SolidColorBrush(Color.FromRgb(26, 30, 44)),
                Foreground = Brushes.White,
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(18, 11, 18, 11),
                Margin = new Thickness(4, 3, 4, 3),
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = I18n.T(locKey + "Tip")
            };

            var template = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(21));
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            var contentFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            contentFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
            contentFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(contentFactory);

            template.VisualTree = borderFactory;
            btn.Template = template;

            btn.Click += (s, e) =>
            {
                string target = btn.Tag as string;
                if (target == "BACKUP_NOW")
                {
                    var res = MessageBox.Show(
                        I18n.T("ConfirmBackupNowMsg"),
                        I18n.T("ConfirmBackupNowTitle"),
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);
                    if (res == MessageBoxResult.Yes)
                    {
                        RunBackupAsync();
                    }
                }
                else if (target == "OPEN_STORAGE")
                {
                    string p = BackupEngine.GetStorageRoot(_config);
                    if (!Directory.Exists(p)) Directory.CreateDirectory(p);
                    OpenInExplorer(p);
                }
                else if (target == "RESTORE")
                {
                    OpenRestoreDialog();
                }
                else if (target == "ADD_PROGRAM")
                {
                    OpenAddProgramDialog();
                }
                else if (target == "SCANNER")
                {
                    OpenScannerDialog();
                }
                else
                {
                    SwitchTab(target);
                }
            };

            btn.MouseEnter += (s, e) =>
            {
                string target = btn.Tag as string;
                if (target == _activeTab) return;
                bool isLight = _config.theme == "light";
                btn.Background = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(38, 44, 64));
            };

            btn.MouseLeave += (s, e) =>
            {
                string target = btn.Tag as string;
                if (target == _activeTab) return;
                bool isLight = _config.theme == "light";
                btn.Background = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(26, 30, 44));
            };

            _locButtons.Add(new Tuple<Button, string>(btn, locKey));
            return btn;
        }

        private void SwitchTab(string tab)
        {
            _activeTab = tab;
            UpdateNavPillsTheme();

            if (tab == "BACKUP")
            {
                _backupView.Visibility = Visibility.Visible;
                _otherView.Visibility = Visibility.Collapsed;
                RefreshCards();
            }
            else if (tab == "OTHER")
            {
                _backupView.Visibility = Visibility.Collapsed;
                _otherView.Visibility = Visibility.Visible;
                RefreshRootsList();
                RefreshExclusionsList();
                RefreshRedirectsList();
                UpdateRcloneStatusUI();
            }
        }

        // ==========================================
        // VIEW 1: BACKUP VIEW (Главный список)
        // ==========================================
        private void BuildBackupView()
        {
            _backupView = new Grid();
            _backupView.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header / Filters bar
            _backupView.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Cards

            // Sub-header bar: Section title on left, filter pills on right
            var actionGrid = new Grid 
            { 
                Width = 840,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 14, 0, 12) 
            };
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Left: Title
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Right: Filters

            // Left: Section Title
            _trackedHeader = new TextBlock
            {
                Text = I18n.T("TrackedItemsHeader"),
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = _config.theme == "light" ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                VerticalAlignment = VerticalAlignment.Center
            };
            _locTextBlocks.Add(new Tuple<TextBlock, string>(_trackedHeader, "TrackedItemsHeader"));
            Grid.SetColumn(_trackedHeader, 0);
            actionGrid.Children.Add(_trackedHeader);

            // Right: Filters
            var filterPanel = new StackPanel 
            { 
                Orientation = Orientation.Horizontal, 
                HorizontalAlignment = HorizontalAlignment.Right, 
                VerticalAlignment = VerticalAlignment.Center 
            };
            Grid.SetColumn(filterPanel, 1);

            _btnFilterAll = CreateFilterPill("FilterAll", "ALL");
            _btnFilterGames = CreateFilterPill("FilterGames", "Game");
            _btnFilterApps = CreateFilterPill("FilterApps", "App");

            filterPanel.Children.Add(_btnFilterAll);
            filterPanel.Children.Add(_btnFilterGames);
            filterPanel.Children.Add(_btnFilterApps);
            actionGrid.Children.Add(filterPanel);

            Grid.SetRow(actionGrid, 0);
            _backupView.Children.Add(actionGrid);

            // Cards list
            _cardsPanel = new StackPanel 
            { 
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 20) 
            };
            var scroll = new ScrollViewer
            {
                Content = _cardsPanel,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            Grid.SetRow(scroll, 1);
            _backupView.Children.Add(scroll);
        }

        // ==========================================
        // VIEW 2: OTHER VIEW (ДРУГИЕ / НАСТРОЙКИ)
        // ==========================================
        private void BuildOtherView()
        {
            _settingsBoxes.Clear();
            _sectionHeaderTexts.Clear();
            _infoButtons.Clear();
            _locInfoButtons.Clear();
            _labels.Clear();
            _checkBoxes.Clear();
            _textBoxes.Clear();
            _comboBoxes.Clear();

            var contentStack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Width = 840,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 20, 0, 40)
            };

            // Section 1: General (Language, Theme, Auto-updates)
            contentStack.Children.Add(CreateSectionHeaderWithInfo("OtherTitle", "InfoSettingsTitle", "InfoSettingsDesc"));

            var genGrid = new Grid { Margin = new Thickness(0, 10, 0, 16) };
            genGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            genGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
            genGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            genGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });

            // Language
            var lblLang = CreateLabel("LanguageLabel");
            lblLang.Margin = new Thickness(0, 0, 12, 0);
            Grid.SetColumn(lblLang, 0);
            genGrid.Children.Add(lblLang);

            _langCombo = new ComboBox
            {
                Background = new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                Foreground = _config.theme == "light" ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                FontSize = 13,
                Padding = new Thickness(8, 5, 8, 5),
                VerticalAlignment = VerticalAlignment.Center
            };
            _langCombo.Items.Add("Русский язык (100%)");
            _langCombo.Items.Add("English (100%)");
            _langCombo.SelectedIndex = _config.language == "en" ? 1 : 0;
            _langCombo.SelectionChanged += (s, e) =>
            {
                string newLang = _langCombo.SelectedIndex == 1 ? "en" : "ru";
                if (_config.language != newLang)
                {
                    _config.language = newLang;
                    I18n.CurrentLanguage = newLang;
                    BackupEngine.SaveConfig(_config);
                    UpdateLocalization();
                }
            };
            Grid.SetColumn(_langCombo, 1);
            genGrid.Children.Add(_langCombo);
            _comboBoxes.Add(_langCombo);

            // Theme
            var lblTheme = CreateLabel("ThemeLabel");
            lblTheme.Margin = new Thickness(28, 0, 12, 0);
            Grid.SetColumn(lblTheme, 2);
            genGrid.Children.Add(lblTheme);

            _themeCombo = new ComboBox
            {
                Background = new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                Foreground = _config.theme == "light" ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                FontSize = 13,
                Padding = new Thickness(8, 5, 8, 5),
                VerticalAlignment = VerticalAlignment.Center
            };
            _themeCombo.Items.Add("Тёмная (Dark)");
            _themeCombo.Items.Add("Светлая (Light)");
            _themeCombo.SelectedIndex = _config.theme == "light" ? 1 : 0;
            _themeCombo.SelectionChanged += (s, e) =>
            {
                string newTheme = _themeCombo.SelectedIndex == 1 ? "light" : "dark";
                if (_config.theme != newTheme)
                {
                    _config.theme = newTheme;
                    BackupEngine.SaveConfig(_config);
                    ApplyTheme(newTheme);
                }
            };
            Grid.SetColumn(_themeCombo, 3);
            genGrid.Children.Add(_themeCombo);
            _comboBoxes.Add(_themeCombo);

            contentStack.Children.Add(genGrid);

            // Animated origami background option
            var bgAnimPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 20) };
            _chkBgAnim = CreateCheckBox("ChkBgAnim", _config.enableBackgroundAnimation);
            _chkBgAnim.Click += (s, e) =>
            {
                _config.enableBackgroundAnimation = _chkBgAnim.IsChecked == true;
                BackupEngine.SaveConfig(_config);
                if (_bgCanvas != null) _bgCanvas.IsActive = _config.enableBackgroundAnimation;
            };
            bgAnimPanel.Children.Add(_chkBgAnim);
            contentStack.Children.Add(bgAnimPanel);

            // Section 2: Scanning options
            contentStack.Children.Add(CreateSectionHeaderWithInfo("SectionScanning", "InfoScanningTitle", "InfoScanningDesc"));
            var scanBox = CreateSettingsBox();
            var scanStack = new StackPanel { Orientation = Orientation.Vertical };

            _chkOverrideThreads = CreateCheckBox("OverrideMaxThreads", _config.overrideMaxThreads);
            _chkOverrideThreads.Click += (s, e) => { _config.overrideMaxThreads = _chkOverrideThreads.IsChecked == true; BackupEngine.SaveConfig(_config); };
            scanStack.Children.Add(_chkOverrideThreads);

            _chkExcludeScreenshots = CreateCheckBox("ExcludeScreenshots", _config.excludeStoreScreenshots);
            _chkExcludeScreenshots.Margin = new Thickness(0, 8, 0, 0);
            _chkExcludeScreenshots.Click += (s, e) => { _config.excludeStoreScreenshots = _chkExcludeScreenshots.IsChecked == true; BackupEngine.SaveConfig(_config); };
            scanStack.Children.Add(_chkExcludeScreenshots);

            _chkShowDeselected = CreateCheckBox("ShowDeselected", _config.showDeselectedGames);
            _chkShowDeselected.Margin = new Thickness(0, 8, 0, 0);
            _chkShowDeselected.Click += (s, e) => { _config.showDeselectedGames = _chkShowDeselected.IsChecked == true; BackupEngine.SaveConfig(_config); };
            scanStack.Children.Add(_chkShowDeselected);

            _chkShowUnchanged = CreateCheckBox("ShowUnchanged", _config.showUnchangedGames);
            _chkShowUnchanged.Margin = new Thickness(0, 8, 0, 0);
            _chkShowUnchanged.Click += (s, e) => { _config.showUnchangedGames = _chkShowUnchanged.IsChecked == true; BackupEngine.SaveConfig(_config); };
            scanStack.Children.Add(_chkShowUnchanged);

            _chkShowUnscanned = CreateCheckBox("ShowUnscanned", _config.showUnscannedGames);
            _chkShowUnscanned.Margin = new Thickness(0, 8, 0, 0);
            _chkShowUnscanned.Click += (s, e) => { _config.showUnscannedGames = _chkShowUnscanned.IsChecked == true; BackupEngine.SaveConfig(_config); };
            scanStack.Children.Add(_chkShowUnscanned);

            var cloudLbl = CreateLabel("ExcludeCloudHeader");
            cloudLbl.Margin = new Thickness(0, 14, 0, 6);
            scanStack.Children.Add(cloudLbl);

            var cloudRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            _chkCloudEpic = CreateMiniCheckBox("Epic", _config.cloudExcludeEpic, "CloudExcludeEpicDesc", (c) => _config.cloudExcludeEpic = c);
            _chkCloudGOG = CreateMiniCheckBox("GOG", _config.cloudExcludeGOG, "CloudExcludeGOGDesc", (c) => _config.cloudExcludeGOG = c);
            _chkCloudOrigin = CreateMiniCheckBox("Origin / EA", _config.cloudExcludeOrigin, "CloudExcludeOriginDesc", (c) => _config.cloudExcludeOrigin = c);
            _chkCloudSteam = CreateMiniCheckBox("Steam", _config.cloudExcludeSteam, "CloudExcludeSteamDesc", (c) => _config.cloudExcludeSteam = c);
            _chkCloudUplay = CreateMiniCheckBox("Uplay", _config.cloudExcludeUplay, "CloudExcludeUplayDesc", (c) => _config.cloudExcludeUplay = c);

            cloudRow.Children.Add(_chkCloudEpic);
            cloudRow.Children.Add(_chkCloudGOG);
            cloudRow.Children.Add(_chkCloudOrigin);
            cloudRow.Children.Add(_chkCloudSteam);
            cloudRow.Children.Add(_chkCloudUplay);
            scanStack.Children.Add(cloudRow);

            scanBox.Child = scanStack;
            contentStack.Children.Add(scanBox);

            // Section 3: Backup (Retention, Format, Paths)
            contentStack.Children.Add(CreateSectionHeaderWithInfo("SectionBackup", "InfoBackupTitle", "InfoBackupDesc"));
            var bkpBox = CreateSettingsBox();
            var bkpStack = new StackPanel { Orientation = Orientation.Vertical };

            // Retention row
            var retRow = new StackPanel { Orientation = Orientation.Horizontal };
            var lblFull = CreateLabel("RetentionFull");
            lblFull.ToolTip = I18n.T("RetentionFullDesc");
            retRow.Children.Add(lblFull);

            var btnMinusFull = CreateStepperButton("-", () =>
            {
                if (_config.maxZipArchivesToKeep > 1)
                {
                    _config.maxZipArchivesToKeep--;
                    _retentionFullText.Text = _config.maxZipArchivesToKeep.ToString();
                    BackupEngine.SaveConfig(_config);
                }
            });
            btnMinusFull.ToolTip = I18n.T("RetentionFullDesc");
            retRow.Children.Add(btnMinusFull);

            _retentionFullText = new TextBlock
            {
                Text = _config.maxZipArchivesToKeep.ToString(),
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 8, 0),
                ToolTip = I18n.T("RetentionFullDesc")
            };
            retRow.Children.Add(_retentionFullText);

            var btnPlusFull = CreateStepperButton("+", () =>
            {
                if (_config.maxZipArchivesToKeep < 30)
                {
                    _config.maxZipArchivesToKeep++;
                    _retentionFullText.Text = _config.maxZipArchivesToKeep.ToString();
                    BackupEngine.SaveConfig(_config);
                }
            });
            btnPlusFull.ToolTip = I18n.T("RetentionFullDesc");
            retRow.Children.Add(btnPlusFull);

            var lblDiff = CreateLabel("RetentionDiff");
            lblDiff.Margin = new Thickness(24, 0, 0, 0);
            lblDiff.ToolTip = I18n.T("RetentionDiffDesc");
            retRow.Children.Add(lblDiff);

            var btnMinusDiff = CreateStepperButton("-", () =>
            {
                if (_config.differentialLimit > 0)
                {
                    _config.differentialLimit--;
                    _retentionDiffText.Text = _config.differentialLimit.ToString();
                    BackupEngine.SaveConfig(_config);
                }
            });
            btnMinusDiff.ToolTip = I18n.T("RetentionDiffDesc");
            retRow.Children.Add(btnMinusDiff);

            _retentionDiffText = new TextBlock
            {
                Text = _config.differentialLimit.ToString(),
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 8, 0),
                ToolTip = I18n.T("RetentionDiffDesc")
            };
            retRow.Children.Add(_retentionDiffText);

            var btnPlusDiff = CreateStepperButton("+", () =>
            {
                if (_config.differentialLimit < 10)
                {
                    _config.differentialLimit++;
                    _retentionDiffText.Text = _config.differentialLimit.ToString();
                    BackupEngine.SaveConfig(_config);
                }
            });
            btnPlusDiff.ToolTip = I18n.T("RetentionDiffDesc");
            retRow.Children.Add(btnPlusDiff);

            bkpStack.Children.Add(retRow);

            // Format row
            var fmtRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
            var lblFmt = CreateLabel("FormatLabel");
            lblFmt.ToolTip = I18n.T("FormatDesc");
            fmtRow.Children.Add(lblFmt);

            _formatCombo = new ComboBox
            {
                Background = new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                Foreground = _config.theme == "light" ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                FontSize = 13,
                Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = I18n.T("FormatDesc")
            };
            _formatCombo.Items.Add(I18n.T("FormatSimple"));
            _formatCombo.Items.Add(I18n.T("FormatZip"));
            _formatCombo.Items.Add(I18n.T("FormatBoth"));
            if (_config.backupFormat == "simple") _formatCombo.SelectedIndex = 0;
            else if (_config.backupFormat == "zip") _formatCombo.SelectedIndex = 1;
            else _formatCombo.SelectedIndex = 2;

            _formatCombo.SelectionChanged += (s, e) =>
            {
                if (_formatCombo.SelectedIndex == 0) _config.backupFormat = "simple";
                else if (_formatCombo.SelectedIndex == 1) _config.backupFormat = "zip";
                else _config.backupFormat = "both";
                BackupEngine.SaveConfig(_config);
            };
            fmtRow.Children.Add(_formatCombo);
            _comboBoxes.Add(_formatCombo);
            bkpStack.Children.Add(fmtRow);

            // Checkboxes
            _chkStartup = CreateCheckBox("AutoStartup", _config.autoOnStartup);
            _chkStartup.Margin = new Thickness(0, 12, 0, 0);
            _chkStartup.Click += (s, e) => { _config.autoOnStartup = _chkStartup.IsChecked == true; BackupEngine.SaveConfig(_config); ScheduleManager.UpdateTasks(_config); };
            bkpStack.Children.Add(_chkStartup);

            _chkShutdown = CreateCheckBox("AutoShutdown", _config.autoOnShutdown);
            _chkShutdown.Margin = new Thickness(0, 8, 0, 0);
            _chkShutdown.Click += (s, e) => { _config.autoOnShutdown = _chkShutdown.IsChecked == true; BackupEngine.SaveConfig(_config); ScheduleManager.UpdateTasks(_config); };
            bkpStack.Children.Add(_chkShutdown);

            _chkOnlyConstructive = CreateCheckBox("OnlyConstructive", _config.onlyConstructive);
            _chkOnlyConstructive.Margin = new Thickness(0, 8, 0, 0);
            _chkOnlyConstructive.Click += (s, e) => { _config.onlyConstructive = _chkOnlyConstructive.IsChecked == true; BackupEngine.SaveConfig(_config); };
            bkpStack.Children.Add(_chkOnlyConstructive);

            // Storage Path
            var pathRow = new Grid { Margin = new Thickness(0, 14, 0, 0) };
            pathRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pathRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pathRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var lblP = CreateLabel("StoragePathLabel");
            lblP.ToolTip = I18n.T("StoragePathDesc");
            Grid.SetColumn(lblP, 0);
            pathRow.Children.Add(lblP);

            _storagePathBox = new TextBox
            {
                Text = _config.backupFolder,
                FontSize = 13,
                Background = new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(65, 75, 95)),
                Padding = new Thickness(10, 6, 10, 6),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 12, 0),
                ToolTip = I18n.T("StoragePathDesc")
            };
            _storagePathBox.TextChanged += (s, e) => { _config.backupFolder = _storagePathBox.Text; BackupEngine.SaveConfig(_config); };
            Grid.SetColumn(_storagePathBox, 1);
            pathRow.Children.Add(_storagePathBox);
            _textBoxes.Add(_storagePathBox);

            var btnBrowseP = CreateStyledButton(I18n.T("BtnBrowse"), Color.FromRgb(35, 41, 58), Brushes.White, 13.5, false);
            btnBrowseP.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog())
                {
                    fbd.SelectedPath = _config.backupFolder;
                    if (fbd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        _storagePathBox.Text = fbd.SelectedPath;
                    }
                }
            };
            Grid.SetColumn(btnBrowseP, 2);
            pathRow.Children.Add(btnBrowseP);
            _locButtons.Add(new Tuple<Button, string>(btnBrowseP, "BtnBrowse"));
            _btnBrowseStorage = btnBrowseP;

            bkpStack.Children.Add(pathRow);
            bkpBox.Child = bkpStack;
            contentStack.Children.Add(bkpBox);

            // Section 4: Manifest (PCGamingWiki 12 500+ Games)
            contentStack.Children.Add(CreateSectionHeaderWithInfo("SectionManifest", "InfoManifestTitle", "InfoManifestDesc"));
            var manBox = CreateSettingsBox();
            var manStack = new StackPanel { Orientation = Orientation.Vertical };

            var manUrlRow = new Grid();
            manUrlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            manUrlRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            string initialManUrl = !string.IsNullOrWhiteSpace(_config.manifestUrl)
                ? _config.manifestUrl
                : BackupEngine.DEFAULT_MANIFEST_URL;
            _config.manifestUrl = initialManUrl;

            _manifestUrlBox = new TextBox
            {
                Text = initialManUrl,
                FontSize = 13.5,
                Background = new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                Foreground = new SolidColorBrush(Color.FromRgb(209, 213, 219)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(65, 75, 95)),
                Padding = new Thickness(10, 6, 10, 6),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0)
            };
            _manifestUrlBox.TextChanged += (s, e) =>
            {
                string txt = _manifestUrlBox.Text.Trim();
                _config.manifestUrl = !string.IsNullOrEmpty(txt) ? txt : BackupEngine.DEFAULT_MANIFEST_URL;
                BackupEngine.SaveConfig(_config);
            };
            _manifestUrlBox.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_manifestUrlBox.Text))
                {
                    _manifestUrlBox.Text = BackupEngine.DEFAULT_MANIFEST_URL;
                    _config.manifestUrl = BackupEngine.DEFAULT_MANIFEST_URL;
                    BackupEngine.SaveConfig(_config);
                }
            };
            Grid.SetColumn(_manifestUrlBox, 0);
            manUrlRow.Children.Add(_manifestUrlBox);
            _textBoxes.Add(_manifestUrlBox);

            _btnUpdateManifest = CreateStyledButton("🔄 " + I18n.T("BtnUpdateManifest"), Color.FromRgb(35, 41, 58), Brushes.White, 13.5, false);
            _btnUpdateManifest.Click += async (s, e) =>
            {
                _btnUpdateManifest.IsEnabled = false;
                _btnUpdateManifest.Content = "⏳ Обновление...";
                bool ok = false;
                await Task.Run(() =>
                {
                    ok = BackupEngine.UpdateManifest(_config);
                });
                _btnUpdateManifest.IsEnabled = true;
                _btnUpdateManifest.Content = "🔄 " + I18n.T("BtnUpdateManifest");
                _manifestCheckedText.Text = I18n.T("ManifestChecked") + " " + _config.manifestLastChecked;
                _manifestUpdatedText.Text = I18n.T("ManifestUpdated") + " " + _config.manifestLastUpdated;
                if (ok)
                {
                    MessageBox.Show("Манифест успешно обновлен!\nБаза данных 12 500+ игр актуальна.", "Манифест", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Не удалось загрузить базу игр.\nПроверьте подключение к интернету или ссылку на манифест.", "Ошибка обновления", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };
            Grid.SetColumn(_btnUpdateManifest, 1);
            manUrlRow.Children.Add(_btnUpdateManifest);
            _locButtons.Add(new Tuple<Button, string>(_btnUpdateManifest, "BtnUpdateManifest"));

            manStack.Children.Add(manUrlRow);

            var manInfoRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            _manifestCheckedText = new TextBlock
            {
                Text = I18n.T("ManifestChecked") + " " + _config.manifestLastChecked,
                FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                Margin = new Thickness(0, 0, 20, 0)
            };
            manInfoRow.Children.Add(_manifestCheckedText);

            _manifestUpdatedText = new TextBlock
            {
                Text = I18n.T("ManifestUpdated") + " " + _config.manifestLastUpdated,
                FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175))
            };
            manInfoRow.Children.Add(_manifestUpdatedText);
            manStack.Children.Add(manInfoRow);

            manBox.Child = manStack;
            contentStack.Children.Add(manBox);

            // Section 5: Cloud Storage (Rclone)
            contentStack.Children.Add(CreateSectionHeaderWithInfo("SectionCloud", "InfoCloudTitle", "InfoCloudDesc"));
            var cloudBox = CreateSettingsBox();
            var clStack = new StackPanel { Orientation = Orientation.Vertical };

            // Row 1: Rclone executable path + Browse + Download
            var rclRow = new Grid();
            rclRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            rclRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rclRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            rclRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var lblRcl = CreateLabel("RcloneLabel");
            Grid.SetColumn(lblRcl, 0);
            rclRow.Children.Add(lblRcl);

            string detectedRcl = BackupEngine.FindRclonePath(_config);
            _rclonePathBox = new TextBox
            {
                Text = !string.IsNullOrEmpty(_config.rclonePath) ? _config.rclonePath : (detectedRcl ?? ""),
                FontSize = 13.5,
                Background = new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(65, 75, 95)),
                Padding = new Thickness(10, 6, 10, 6),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 10, 0),
                ToolTip = I18n.T("RclonePathDesc")
            };
            _rclonePathBox.TextChanged += (s, e) =>
            {
                _config.rclonePath = _rclonePathBox.Text.Trim();
                BackupEngine.SaveConfig(_config);
                BackupEngine.SyncScannerConfig(_config);
                UpdateRcloneStatusUI();
            };
            Grid.SetColumn(_rclonePathBox, 1);
            rclRow.Children.Add(_rclonePathBox);
            _textBoxes.Add(_rclonePathBox);

            var btnBrowseRcl = CreateStyledButton(I18n.T("BtnBrowseRclone"), Color.FromRgb(35, 41, 58), Brushes.White, 13.5, false);
            btnBrowseRcl.Margin = new Thickness(0, 0, 8, 0);
            btnBrowseRcl.Click += (s, e) =>
            {
                using (var ofd = new OpenFileDialog())
                {
                    ofd.Title = "Выберите исполняемый файл rclone.exe";
                    ofd.Filter = "Исполняемые файлы (*.exe)|*.exe|Все файлы (*.*)|*.*";
                    if (ofd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        _rclonePathBox.Text = ofd.FileName;
                    }
                }
            };
            Grid.SetColumn(btnBrowseRcl, 2);
            rclRow.Children.Add(btnBrowseRcl);
            _locButtons.Add(new Tuple<Button, string>(btnBrowseRcl, "BtnBrowseRclone"));

            _btnGetRclone = CreateStyledButton(I18n.T("BtnGetRclone"), Color.FromRgb(35, 41, 58), Brushes.White, 13.5, false);
            _btnGetRclone.Click += async (s, e) =>
            {
                var choice = MessageBox.Show(
                    I18n.CurrentLanguage == "en"
                        ? "Rclone is an open-source utility for backing up to Google Drive, OneDrive, Yandex, etc.\n\nWould you like to download rclone.exe automatically into the program folder?\n\n• Yes: Download automatically (1 click)\n• No: Open official download website\n• Cancel: Abort"
                        : "Rclone — бесплатная утилита для синхронизации бэкапов с Google Диск, Яндекс.Диск, OneDrive и др.\n\nСкачать rclone.exe автоматически в папку программы?\n\n• Да: Скачать автоматически (в 1 клик)\n• Нет: Открыть официальный сайт rclone.org\n• Отмена: Ничего не делать",
                    I18n.CurrentLanguage == "en" ? "Get Rclone" : "Получить Rclone",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question);

                if (choice == MessageBoxResult.Yes)
                {
                    _btnGetRclone.IsEnabled = false;
                    _btnGetRclone.Content = "⏳ Скачивание...";
                    bool ok = false;
                    string destExe = Path.Combine(BackupEngine.AppDir, "rclone.exe");
                    await Task.Run(() =>
                    {
                        try
                        {
                            System.Net.ServicePointManager.SecurityProtocol |= (System.Net.SecurityProtocolType)3072 | (System.Net.SecurityProtocolType)12288;
                            string zipUrl = "https://downloads.rclone.org/rclone-current-windows-amd64.zip";
                            string tempZip = Path.Combine(BackupEngine.AppDir, "rclone_temp.zip");
                            using (var wc = new System.Net.WebClient())
                            {
                                wc.Headers[System.Net.HttpRequestHeader.UserAgent] = "Savero/2.0";
                                wc.DownloadFile(zipUrl, tempZip);
                            }
                            using (var archive = System.IO.Compression.ZipFile.OpenRead(tempZip))
                            {
                                foreach (var entry in archive.Entries)
                                {
                                    if (entry.Name.Equals("rclone.exe", StringComparison.OrdinalIgnoreCase))
                                    {
                                        using (var entryStream = entry.Open())
                                        using (var outStream = File.Create(destExe))
                                        {
                                            entryStream.CopyTo(outStream);
                                        }
                                        ok = true;
                                        break;
                                    }
                                }
                            }
                            try { File.Delete(tempZip); } catch { }
                        }
                        catch (Exception ex)
                        {
                            BackupEngine.Log("Ошибка автоскачивания Rclone: " + ex.Message);
                        }
                    });
                    _btnGetRclone.IsEnabled = true;
                    _btnGetRclone.Content = I18n.T("BtnGetRclone");
                    if (ok && File.Exists(destExe))
                    {
                        _config.rclonePath = destExe;
                        BackupEngine.SaveConfig(_config);
                        _rclonePathBox.Text = destExe;
                        UpdateRcloneStatusUI();
                        MessageBox.Show(
                            I18n.CurrentLanguage == "en"
                                ? "Rclone successfully downloaded and ready to use!"
                                : "Rclone успешно скачан и готов к работе!",
                            "Rclone",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show(
                            I18n.CurrentLanguage == "en"
                                ? "Failed to download Rclone automatically. Opening official website..."
                                : "Не удалось скачать автоматически. Открываем официальный сайт...",
                            "Rclone",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        Process.Start("https://rclone.org/downloads/");
                    }
                }
                else if (choice == MessageBoxResult.No)
                {
                    Process.Start("https://rclone.org/downloads/");
                }
            };
            Grid.SetColumn(_btnGetRclone, 3);
            rclRow.Children.Add(_btnGetRclone);
            _locButtons.Add(new Tuple<Button, string>(_btnGetRclone, "BtnGetRclone"));

            clStack.Children.Add(rclRow);

            // Row 2: Status badge
            _rcloneStatusBorder = new Border
            {
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 10, 0, 10)
            };
            _rcloneStatusText = new TextBlock
            {
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold
            };
            _rcloneStatusBorder.Child = _rcloneStatusText;
            clStack.Children.Add(_rcloneStatusBorder);

            // Row 3: Remote dropdown and Arguments
            var rclSettingsGrid = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            rclSettingsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            rclSettingsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rclSettingsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            rclSettingsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var lblRemote = CreateLabel("CloudRemoteLabel");
            lblRemote.ToolTip = I18n.T("CloudRemoteDesc");
            Grid.SetColumn(lblRemote, 0);
            rclSettingsGrid.Children.Add(lblRemote);

            _rcloneRemotesCombo = new ComboBox
            {
                Background = new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                Foreground = _config.theme == "light" ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                FontSize = 13.5,
                Margin = new Thickness(10, 0, 20, 0),
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = I18n.T("CloudRemoteDesc")
            };
            _rcloneRemotesCombo.SelectionChanged += (s, e) =>
            {
                if (_rcloneRemotesCombo.SelectedItem != null)
                {
                    string sel = _rcloneRemotesCombo.SelectedItem.ToString();
                    if (!sel.StartsWith("("))
                    {
                        _config.rcloneRemote = sel;
                        BackupEngine.SaveConfig(_config);
                        BackupEngine.SyncScannerConfig(_config);
                    }
                }
            };
            Grid.SetColumn(_rcloneRemotesCombo, 1);
            rclSettingsGrid.Children.Add(_rcloneRemotesCombo);
            _comboBoxes.Add(_rcloneRemotesCombo);

            var lblArgs = CreateLabel("CloudArgsLabel");
            lblArgs.ToolTip = I18n.T("CloudArgsDesc");
            Grid.SetColumn(lblArgs, 2);
            rclSettingsGrid.Children.Add(lblArgs);

            _rcloneArgsBox = new TextBox
            {
                Text = _config.rcloneArgs ?? "--fast-list --ignore-checksum",
                FontSize = 13.5,
                Background = new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(65, 75, 95)),
                Padding = new Thickness(8, 5, 8, 5),
                Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = I18n.T("CloudArgsDesc")
            };
            _rcloneArgsBox.TextChanged += (s, e) =>
            {
                _config.rcloneArgs = _rcloneArgsBox.Text.Trim();
                BackupEngine.SaveConfig(_config);
                BackupEngine.SyncScannerConfig(_config);
            };
            Grid.SetColumn(_rcloneArgsBox, 3);
            rclSettingsGrid.Children.Add(_rcloneArgsBox);
            _textBoxes.Add(_rcloneArgsBox);

            clStack.Children.Add(rclSettingsGrid);

            // Row 4: Action buttons & Sync Checkbox
            var rclActionRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 0) };
            _btnSyncCloudNow = CreateStyledButton(I18n.T("BtnSyncCloudNow"), Color.FromRgb(35, 41, 58), Brushes.White, 13.5, false);
            _btnSyncCloudNow.Click += async (s, e) =>
            {
                _btnSyncCloudNow.IsEnabled = false;
                _btnSyncCloudNow.Content = "⏳ " + (I18n.CurrentLanguage == "ru" ? "Синхронизация..." : "Syncing...");
                bool ok = false;
                await Task.Run(() => { ok = BackupEngine.SyncCloud(_config, msg => BackupEngine.Log(msg)); });
                _btnSyncCloudNow.IsEnabled = true;
                _btnSyncCloudNow.Content = I18n.T("BtnSyncCloudNow");
                if (ok)
                {
                    MessageBox.Show("Синхронизация с облачным хранилищем успешно завершена!", "Облако", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Ошибка синхронизации с облаком. Проверьте настройки rclone и файл backup.log.", "Облако", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };
            rclActionRow.Children.Add(_btnSyncCloudNow);
            _locButtons.Add(new Tuple<Button, string>(_btnSyncCloudNow, "BtnSyncCloudNow"));

            _chkSyncCloudOnBackup = CreateCheckBox("ChkSyncCloudOnBackup", _config.syncCloudOnBackup);
            _chkSyncCloudOnBackup.Margin = new Thickness(20, 0, 0, 0);
            _chkSyncCloudOnBackup.VerticalAlignment = VerticalAlignment.Center;
            _chkSyncCloudOnBackup.Click += (s, e) =>
            {
                _config.syncCloudOnBackup = _chkSyncCloudOnBackup.IsChecked == true;
                BackupEngine.SaveConfig(_config);
            };
            rclActionRow.Children.Add(_chkSyncCloudOnBackup);

            clStack.Children.Add(rclActionRow);

            cloudBox.Child = clStack;
            contentStack.Children.Add(cloudBox);
            UpdateRcloneStatusUI();

            // Section 6: Roots (Game Libraries)
            contentStack.Children.Add(CreateSectionHeaderWithInfo("SectionRoots", "InfoRootsTitle", "InfoRootsDesc"));
            var rootsBox = CreateSettingsBox();
            var rootsMain = new StackPanel { Orientation = Orientation.Vertical };

            _rootsStack = new StackPanel { Orientation = Orientation.Vertical };
            rootsMain.Children.Add(_rootsStack);

            var btnAddRoot = CreateStyledButton(I18n.T("BtnAddRoot"), Color.FromRgb(35, 41, 58), Brushes.White, 13.5, false);
            btnAddRoot.Margin = new Thickness(0, 12, 0, 0);
            btnAddRoot.HorizontalAlignment = HorizontalAlignment.Left;
            btnAddRoot.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog())
                {
                    fbd.Description = "Выберите корневую папку с играми (Steam, Epic Games, GOG и др.):";
                    if (fbd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        string p = fbd.SelectedPath;
                        if (!_config.roots.Any(r => r.path.Equals(p, StringComparison.OrdinalIgnoreCase)))
                        {
                            string store = "other";
                            if (p.ToLower().Contains("steam")) store = "steam";
                            else if (p.ToLower().Contains("windowsapps")) store = "microsoft";
                            else if (p.ToLower().Contains("epic")) store = "epic";

                            _config.roots.Add(new RootFolder { store = store, path = p });
                            BackupEngine.SaveConfig(_config);
                            BackupEngine.SyncScannerConfig(_config);
                            RefreshRootsList();
                        }
                    }
                }
            };
            rootsMain.Children.Add(btnAddRoot);
            _locButtons.Add(new Tuple<Button, string>(btnAddRoot, "BtnAddRoot"));

            rootsBox.Child = rootsMain;
            contentStack.Children.Add(rootsBox);

            // Section 7: Exclusions
            contentStack.Children.Add(CreateSectionHeaderWithInfo("SectionExclusions", "InfoExclusionsTitle", "InfoExclusionsDesc"));
            var exclBox = CreateSettingsBox();
            var exclStack = new StackPanel { Orientation = Orientation.Vertical };

            var lblExP = CreateLabel("ExclusionPaths");
            lblExP.FontWeight = FontWeights.Bold;
            lblExP.Margin = new Thickness(0, 0, 0, 6);
            exclStack.Children.Add(lblExP);

            _exclusionPathsStack = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 10) };
            exclStack.Children.Add(_exclusionPathsStack);

            var exclPathBtns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
            var btnAddExFolder = CreateStyledButton(I18n.T("BtnAddExFolder"), Color.FromRgb(35, 41, 58), Brushes.White, 13.5, false);
            btnAddExFolder.Margin = new Thickness(0, 0, 8, 0);
            btnAddExFolder.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog())
                {
                    fbd.Description = "Выберите папку для исключения из резервной копии:";
                    if (fbd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        if (!_config.exclusionPaths.Contains(fbd.SelectedPath))
                        {
                            _config.exclusionPaths.Add(fbd.SelectedPath);
                            BackupEngine.SaveConfig(_config);
                            BackupEngine.SyncScannerConfig(_config);
                            RefreshExclusionsList();
                        }
                    }
                }
            };
            exclPathBtns.Children.Add(btnAddExFolder);
            _locButtons.Add(new Tuple<Button, string>(btnAddExFolder, "BtnAddExFolder"));

            var btnAddExFile = CreateStyledButton(I18n.T("BtnAddExFile"), Color.FromRgb(35, 41, 58), Brushes.White, 13.5, false);
            btnAddExFile.Margin = new Thickness(0, 0, 8, 0);
            btnAddExFile.Click += (s, e) =>
            {
                using (var ofd = new OpenFileDialog())
                {
                    ofd.Title = "Выберите файл для исключения из резервной копии:";
                    if (ofd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        if (!_config.exclusionPaths.Contains(ofd.FileName))
                        {
                            _config.exclusionPaths.Add(ofd.FileName);
                            BackupEngine.SaveConfig(_config);
                            BackupEngine.SyncScannerConfig(_config);
                            RefreshExclusionsList();
                        }
                    }
                }
            };
            exclPathBtns.Children.Add(btnAddExFile);
            _locButtons.Add(new Tuple<Button, string>(btnAddExFile, "BtnAddExFile"));

            var btnAddExManual = CreateStyledButton(I18n.T("BtnAddExManual"), Color.FromRgb(35, 41, 58), Brushes.White, 13.5, false);
            btnAddExManual.Click += (s, e) =>
            {
                var dlg = new PromptDialog("Добавить исключение пути", "Введите путь к папке, файлу или маску (например *.log, CrashDumps):", "", this, _config.theme == "light");
                if (dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.InputText))
                {
                    if (!_config.exclusionPaths.Contains(dlg.InputText))
                    {
                        _config.exclusionPaths.Add(dlg.InputText);
                        BackupEngine.SaveConfig(_config);
                        BackupEngine.SyncScannerConfig(_config);
                        RefreshExclusionsList();
                    }
                }
            };
            exclPathBtns.Children.Add(btnAddExManual);
            _locButtons.Add(new Tuple<Button, string>(btnAddExManual, "BtnAddExManual"));

            exclStack.Children.Add(exclPathBtns);

            var lblExR = CreateLabel("ExclusionRegistry");
            lblExR.FontWeight = FontWeights.Bold;
            lblExR.Margin = new Thickness(0, 0, 0, 6);
            exclStack.Children.Add(lblExR);

            _exclusionRegistryStack = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 10) };
            exclStack.Children.Add(_exclusionRegistryStack);

            var btnAddExReg = CreateStyledButton(I18n.T("BtnAddExRegistry"), Color.FromRgb(35, 41, 58), Brushes.White, 13.5, false);
            btnAddExReg.HorizontalAlignment = HorizontalAlignment.Left;
            btnAddExReg.Click += (s, e) =>
            {
                var dlg = new PromptDialog("Исключение реестра", "Введите ветку реестра Windows (например HKEY_CURRENT_USER\\Software\\GameName\\Temp):", "HKEY_CURRENT_USER\\Software\\", this, _config.theme == "light");
                if (dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.InputText))
                {
                    string norm = BackupEngine.NormalizeRegistryKey(dlg.InputText);
                    if (!_config.exclusionRegistry.Contains(norm))
                    {
                        _config.exclusionRegistry.Add(norm);
                        BackupEngine.SaveConfig(_config);
                        BackupEngine.SyncScannerConfig(_config);
                        RefreshExclusionsList();
                    }
                }
            };
            exclStack.Children.Add(btnAddExReg);
            _locButtons.Add(new Tuple<Button, string>(btnAddExReg, "BtnAddExRegistry"));

            exclBox.Child = exclStack;
            contentStack.Children.Add(exclBox);

            // Section 8: Redirects
            contentStack.Children.Add(CreateSectionHeaderWithInfo("SectionRedirects", "InfoRedirectsTitle", "InfoRedirectsDesc"));
            var redirBox = CreateSettingsBox();
            var redirStack = new StackPanel { Orientation = Orientation.Vertical };

            _chkRevRedir = CreateCheckBox("ReverseRedirects", _config.reverseRedirectsOnRestore);
            _chkRevRedir.Margin = new Thickness(0, 0, 0, 12);
            _chkRevRedir.Click += (s, e) =>
            {
                _config.reverseRedirectsOnRestore = _chkRevRedir.IsChecked == true;
                BackupEngine.SaveConfig(_config);
                BackupEngine.SyncScannerConfig(_config);
            };
            redirStack.Children.Add(_chkRevRedir);

            _redirectsStack = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 12) };
            redirStack.Children.Add(_redirectsStack);

            var btnAddRedirect = CreateStyledButton(I18n.T("BtnAddRedirect"), Color.FromRgb(35, 41, 58), Brushes.White, 13.5, false);
            btnAddRedirect.HorizontalAlignment = HorizontalAlignment.Left;
            btnAddRedirect.Click += (s, e) =>
            {
                var dlg = new AddRedirectDialog(this, _config.theme == "light");
                if (dlg.ShowDialog() == true)
                {
                    _config.redirects.Add(new RedirectRule(dlg.SourcePath, dlg.TargetPath));
                    BackupEngine.SaveConfig(_config);
                    BackupEngine.SyncScannerConfig(_config);
                    RefreshRedirectsList();
                }
            };
            redirStack.Children.Add(btnAddRedirect);
            _locButtons.Add(new Tuple<Button, string>(btnAddRedirect, "BtnAddRedirect"));

            redirBox.Child = redirStack;
            contentStack.Children.Add(redirBox);

            _otherView = new ScrollViewer
            {
                Content = contentStack,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Visibility = Visibility.Collapsed
            };
        }

        private void RefreshRootsList()
        {
            if (_rootsStack == null) return;
            _rootsStack.Children.Clear();

            bool isLight = _config.theme == "light";

            foreach (var root in _config.roots)
            {
                var row = new Grid { Margin = new Thickness(0, 4, 0, 4) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var txtPath = new TextBox
                {
                    Text = root.path,
                    FontSize = 13,
                    Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                    BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(65, 75, 95)),
                    Padding = new Thickness(8, 5, 8, 5),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 10, 0)
                };
                txtPath.TextChanged += (s, e) =>
                {
                    root.path = txtPath.Text;
                    BackupEngine.SaveConfig(_config);
                    BackupEngine.SyncScannerConfig(_config);
                };
                Grid.SetColumn(txtPath, 0);
                row.Children.Add(txtPath);
                _textBoxes.Add(txtPath);

                var comboStore = new ComboBox
                {
                    Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                    FontSize = 12.5,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 10, 0)
                };
                comboStore.Items.Add("Microsoft");
                comboStore.Items.Add("Steam");
                comboStore.Items.Add("Epic Games");
                comboStore.Items.Add("GOG");
                comboStore.Items.Add("Other (Другое)");

                string st = (root.store ?? "").ToLower();
                if (st == "microsoft") comboStore.SelectedIndex = 0;
                else if (st == "steam") comboStore.SelectedIndex = 1;
                else if (st == "epic") comboStore.SelectedIndex = 2;
                else if (st == "gog") comboStore.SelectedIndex = 3;
                else comboStore.SelectedIndex = 4;

                comboStore.SelectionChanged += (s, e) =>
                {
                    if (comboStore.SelectedIndex == 0) root.store = "microsoft";
                    else if (comboStore.SelectedIndex == 1) root.store = "steam";
                    else if (comboStore.SelectedIndex == 2) root.store = "epic";
                    else if (comboStore.SelectedIndex == 3) root.store = "gog";
                    else root.store = "other";
                    BackupEngine.SaveConfig(_config);
                    BackupEngine.SyncScannerConfig(_config);
                };
                Grid.SetColumn(comboStore, 1);
                row.Children.Add(comboStore);
                _comboBoxes.Add(comboStore);

                var btnDelete = new Button
                {
                    Content = "⛔",
                    ToolTip = "Удалить этот путь",
                    Background = isLight ? new SolidColorBrush(Color.FromRgb(254, 226, 226)) : new SolidColorBrush(Color.FromRgb(69, 26, 26)),
                    Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68)),
                    FontSize = 13,
                    Padding = new Thickness(10, 4, 10, 4),
                    BorderThickness = new Thickness(0),
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                btnDelete.Click += (s, e) =>
                {
                    _config.roots.Remove(root);
                    BackupEngine.SaveConfig(_config);
                    BackupEngine.SyncScannerConfig(_config);
                    RefreshRootsList();
                };
                Grid.SetColumn(btnDelete, 2);
                row.Children.Add(btnDelete);

                _rootsStack.Children.Add(row);
            }
        }

        private void UpdateRcloneStatusUI()
        {
            if (_rcloneStatusBorder == null || _rcloneStatusText == null) return;
            bool isLight = _config.theme == "light";

            string rclPath = BackupEngine.FindRclonePath(_config);
            if (!string.IsNullOrEmpty(rclPath) && File.Exists(rclPath))
            {
                string ver = BackupEngine.GetRcloneVersion(rclPath);
                string verDisplay = !string.IsNullOrEmpty(ver) ? ver : "доступен";
                _rcloneStatusText.Text = string.Format(I18n.T("RcloneFound"), verDisplay);
                _rcloneStatusText.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(21, 128, 61)) : new SolidColorBrush(Color.FromRgb(74, 222, 128));
                _rcloneStatusBorder.Background = isLight ? new SolidColorBrush(Color.FromRgb(240, 253, 244)) : new SolidColorBrush(Color.FromRgb(20, 45, 30));
                _rcloneStatusBorder.BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(187, 247, 208)) : new SolidColorBrush(Color.FromRgb(34, 197, 94));
                _rcloneStatusBorder.BorderThickness = new Thickness(1);

                if (_btnSyncCloudNow != null) _btnSyncCloudNow.IsEnabled = true;

                if (_rcloneRemotesCombo != null)
                {
                    _rcloneRemotesCombo.Items.Clear();
                    var remotes = BackupEngine.GetRcloneRemotes(rclPath);
                    if (remotes.Count > 0)
                    {
                        foreach (var rem in remotes) _rcloneRemotesCombo.Items.Add(rem);
                        if (!string.IsNullOrEmpty(_config.rcloneRemote) && _rcloneRemotesCombo.Items.Contains(_config.rcloneRemote))
                            _rcloneRemotesCombo.SelectedItem = _config.rcloneRemote;
                        else
                            _rcloneRemotesCombo.SelectedIndex = 0;
                    }
                    else
                    {
                        _rcloneRemotesCombo.Items.Add("(нет настроенных remotes)");
                        _rcloneRemotesCombo.SelectedIndex = 0;
                    }
                }
            }
            else
            {
                _rcloneStatusText.Text = I18n.T("RcloneNotFound");
                _rcloneStatusText.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(185, 28, 28)) : new SolidColorBrush(Color.FromRgb(248, 113, 113));
                _rcloneStatusBorder.Background = isLight ? new SolidColorBrush(Color.FromRgb(254, 242, 242)) : new SolidColorBrush(Color.FromRgb(45, 20, 20));
                _rcloneStatusBorder.BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(254, 202, 202)) : new SolidColorBrush(Color.FromRgb(239, 68, 68));
                _rcloneStatusBorder.BorderThickness = new Thickness(1);

                if (_btnSyncCloudNow != null) _btnSyncCloudNow.IsEnabled = false;
                if (_rcloneRemotesCombo != null)
                {
                    _rcloneRemotesCombo.Items.Clear();
                    _rcloneRemotesCombo.Items.Add("(rclone недоступен)");
                    _rcloneRemotesCombo.SelectedIndex = 0;
                }
            }
        }

        private void RefreshExclusionsList()
        {
            if (_exclusionPathsStack == null || _exclusionRegistryStack == null) return;
            _exclusionPathsStack.Children.Clear();
            _exclusionRegistryStack.Children.Clear();

            bool isLight = _config.theme == "light";

            // 1. Paths exclusions
            if (_config.exclusionPaths == null || _config.exclusionPaths.Count == 0)
            {
                _exclusionPathsStack.Children.Add(new TextBlock
                {
                    Text = I18n.T("NoExclusions"),
                    FontSize = 14,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(100, 116, 139)) : new SolidColorBrush(Color.FromRgb(160, 174, 192)),
                    Margin = new Thickness(4, 4, 0, 8)
                });
            }
            else
            {
                foreach (var path in _config.exclusionPaths.ToList())
                {
                    var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var pBorder = new Border
                    {
                        Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                        BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(65, 75, 95)),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(4),
                        Padding = new Thickness(10, 6, 10, 6),
                        Margin = new Thickness(0, 0, 8, 0)
                    };
                    var pText = new TextBlock
                    {
                        Text = "📁  " + path,
                        FontSize = 13.5,
                        Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    };
                    pBorder.Child = pText;
                    Grid.SetColumn(pBorder, 0);
                    row.Children.Add(pBorder);

                    var btnDel = new Button
                    {
                        Content = "⛔",
                        ToolTip = "Удалить исключение",
                        Background = isLight ? new SolidColorBrush(Color.FromRgb(254, 226, 226)) : new SolidColorBrush(Color.FromRgb(69, 26, 26)),
                        Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68)),
                        FontSize = 13.5,
                        Padding = new Thickness(10, 4, 10, 4),
                        BorderThickness = new Thickness(0),
                        Cursor = Cursors.Hand
                    };
                    string captured = path;
                    btnDel.Click += (s, e) =>
                    {
                        _config.exclusionPaths.Remove(captured);
                        BackupEngine.SaveConfig(_config);
                        BackupEngine.SyncScannerConfig(_config);
                        RefreshExclusionsList();
                    };
                    Grid.SetColumn(btnDel, 1);
                    row.Children.Add(btnDel);

                    _exclusionPathsStack.Children.Add(row);
                }
            }

            // 2. Registry exclusions
            if (_config.exclusionRegistry == null || _config.exclusionRegistry.Count == 0)
            {
                _exclusionRegistryStack.Children.Add(new TextBlock
                {
                    Text = I18n.T("NoExclusions"),
                    FontSize = 14,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(100, 116, 139)) : new SolidColorBrush(Color.FromRgb(160, 174, 192)),
                    Margin = new Thickness(4, 4, 0, 8)
                });
            }
            else
            {
                foreach (var reg in _config.exclusionRegistry.ToList())
                {
                    var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var rBorder = new Border
                    {
                        Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                        BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(65, 75, 95)),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(4),
                        Padding = new Thickness(10, 6, 10, 6),
                        Margin = new Thickness(0, 0, 8, 0)
                    };
                    var rText = new TextBlock
                    {
                        Text = "🔑  " + reg,
                        FontSize = 13.5,
                        Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    };
                    rBorder.Child = rText;
                    Grid.SetColumn(rBorder, 0);
                    row.Children.Add(rBorder);

                    var btnDel = new Button
                    {
                        Content = "⛔",
                        ToolTip = "Удалить исключение",
                        Background = isLight ? new SolidColorBrush(Color.FromRgb(254, 226, 226)) : new SolidColorBrush(Color.FromRgb(69, 26, 26)),
                        Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68)),
                        FontSize = 13.5,
                        Padding = new Thickness(10, 4, 10, 4),
                        BorderThickness = new Thickness(0),
                        Cursor = Cursors.Hand
                    };
                    string capturedReg = reg;
                    btnDel.Click += (s, e) =>
                    {
                        _config.exclusionRegistry.Remove(capturedReg);
                        BackupEngine.SaveConfig(_config);
                        BackupEngine.SyncScannerConfig(_config);
                        RefreshExclusionsList();
                    };
                    Grid.SetColumn(btnDel, 1);
                    row.Children.Add(btnDel);

                    _exclusionRegistryStack.Children.Add(row);
                }
            }
        }

        private void RefreshRedirectsList()
        {
            if (_redirectsStack == null) return;
            _redirectsStack.Children.Clear();

            bool isLight = _config.theme == "light";

            if (_config.redirects == null || _config.redirects.Count == 0)
            {
                _redirectsStack.Children.Add(new TextBlock
                {
                    Text = I18n.T("NoRedirects"),
                    FontSize = 14,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(100, 116, 139)) : new SolidColorBrush(Color.FromRgb(160, 174, 192)),
                    Margin = new Thickness(4, 4, 0, 8)
                });
                return;
            }

            foreach (var rule in _config.redirects.ToList())
            {
                var row = new Grid { Margin = new Thickness(0, 4, 0, 4) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var srcBorder = new Border
                {
                    Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                    BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(65, 75, 95)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(10, 6, 10, 6)
                };
                srcBorder.Child = new TextBlock
                {
                    Text = I18n.T("RedirectSource") + " " + rule.source,
                    FontSize = 12.5,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Grid.SetColumn(srcBorder, 0);
                row.Children.Add(srcBorder);

                var arrow = new TextBlock
                {
                    Text = "➔",
                    FontSize = 16,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(129, 140, 248)),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 0, 10, 0)
                };
                Grid.SetColumn(arrow, 1);
                row.Children.Add(arrow);

                var dstBorder = new Border
                {
                    Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                    BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(65, 75, 95)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(10, 6, 10, 6),
                    Margin = new Thickness(0, 0, 10, 0)
                };
                dstBorder.Child = new TextBlock
                {
                    Text = I18n.T("RedirectTarget") + " " + rule.target,
                    FontSize = 12.5,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Grid.SetColumn(dstBorder, 2);
                row.Children.Add(dstBorder);

                var btnDel = new Button
                {
                    Content = "⛔",
                    ToolTip = "Удалить правило",
                    Background = isLight ? new SolidColorBrush(Color.FromRgb(254, 226, 226)) : new SolidColorBrush(Color.FromRgb(69, 26, 26)),
                    Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68)),
                    FontSize = 13,
                    Padding = new Thickness(10, 4, 10, 4),
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand
                };
                var capturedRule = rule;
                btnDel.Click += (s, e) =>
                {
                    _config.redirects.Remove(capturedRule);
                    BackupEngine.SaveConfig(_config);
                    BackupEngine.SyncScannerConfig(_config);
                    RefreshRedirectsList();
                };
                Grid.SetColumn(btnDel, 3);
                row.Children.Add(btnDel);

                _redirectsStack.Children.Add(row);
            }
        }

        // ==========================================
        // LOCALIZATION & HELPERS
        // ==========================================
        private void UpdateLocalization()
        {
            Title = I18n.T("AppTitle");
            if (_appSubtitleText != null)
            {
                _appSubtitleText.Text = I18n.T("AppSubtitle");
                _appSubtitleText.ToolTip = I18n.T("AppSubtitle");
            }
            if (_lastBackupText != null) _lastBackupText.Text = I18n.T("LastBackupLabel") + " " + (_config.lastBackupTime ?? I18n.T("NeverBackedUp"));
            if (_itemsCountText != null) _itemsCountText.Text = I18n.T("TotalItemsLabel", _config.items.Count, _config.items.Count(x => x.enabled));

            if (_tabBtnBackup != null) _tabBtnBackup.ToolTip = I18n.T("TabBackupTip");
            if (_btnBackupNow != null) _btnBackupNow.ToolTip = I18n.T("BtnBackupNowTip");
            if (_btnOpenStorage != null) _btnOpenStorage.ToolTip = I18n.T("BtnOpenStorageTip");
            if (_tabBtnRestore != null) _tabBtnRestore.ToolTip = I18n.T("TabRestoreTip");
            if (_tabBtnAddProgram != null) _tabBtnAddProgram.ToolTip = I18n.T("TabAddProgramTip");
            if (_tabBtnScanner != null) _tabBtnScanner.ToolTip = I18n.T("TabScannerTip");
            if (_tabBtnOther != null) _tabBtnOther.ToolTip = I18n.T("TabOtherTip");

            foreach (var pair in _locTextBlocks)
            {
                pair.Item1.Text = I18n.T(pair.Item2);
            }
            foreach (var triple in _locCheckBoxes)
            {
                if (!string.IsNullOrEmpty(triple.Item2))
                {
                    triple.Item1.Content = I18n.T(triple.Item2);
                }
                if (!string.IsNullOrEmpty(triple.Item3))
                {
                    triple.Item1.ToolTip = I18n.T(triple.Item3);
                }
            }
            foreach (var pair in _locButtons)
            {
                if (pair.Item2 == "BtnUpdateManifest")
                    pair.Item1.Content = "🔄 " + I18n.T(pair.Item2);
                else
                    pair.Item1.Content = I18n.T(pair.Item2);
            }

            foreach (var item in _locInfoButtons)
            {
                item.Item1.ToolTip = I18n.T(item.Item3);
            }

            _btnFilterAll.Content = I18n.T("FilterAll");
            _btnFilterGames.Content = I18n.T("FilterGames");
            _btnFilterApps.Content = I18n.T("FilterApps");

            _formatCombo.Items[0] = I18n.T("FormatSimple");
            _formatCombo.Items[1] = I18n.T("FormatZip");
            _formatCombo.Items[2] = I18n.T("FormatBoth");

            if (_manifestCheckedText != null) _manifestCheckedText.Text = I18n.T("ManifestChecked") + " " + _config.manifestLastChecked;
            if (_manifestUpdatedText != null) _manifestUpdatedText.Text = I18n.T("ManifestUpdated") + " " + _config.manifestLastUpdated;

            RefreshCards();
        }

        private static Grid BuildAppLogoVisual(bool isLight)
        {
            var grid = new Grid
            {
                Width = 44,
                Height = 44,
                VerticalAlignment = VerticalAlignment.Center
            };

            var img = new Image
            {
                Source = WindowHelper.GetAppIcon(),
                Width = 44,
                Height = 44,
                Stretch = Stretch.Uniform
            };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            grid.Children.Add(img);

            return grid;
        }

        private static void UpdateAppLogoTheme(Grid logoGrid, bool isLight)
        {
        }

        private static UIElement BuildInfoIconVisual(bool isLight, bool isHovered)
        {
            var viewbox = new Viewbox
            {
                Width = 17,
                Height = 17,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            Brush brush;
            if (isLight)
            {
                brush = isHovered 
                    ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) 
                    : new SolidColorBrush(Color.FromRgb(100, 116, 139));
            }
            else
            {
                brush = isHovered 
                    ? new SolidColorBrush(Color.FromRgb(241, 245, 249)) 
                    : new SolidColorBrush(Color.FromRgb(148, 163, 184));
            }

            var path = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M11 17h2v-6h-2v6zm1-15C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm0 18c-4.41 0-8-3.59-8-8s3.59-8 8-8 8 3.59 8 8-3.59 8-8 8zM11 9h2V7h-2v2z"),
                Fill = brush
            };
            viewbox.Child = path;
            return viewbox;
        }

        private void UpdateInfoButtonAppearance(Button btn, bool isLight, bool isHovered)
        {
            if (isLight)
            {
                btn.Background = isHovered 
                    ? new SolidColorBrush(Color.FromArgb(35, 99, 102, 241)) 
                    : Brushes.Transparent;
            }
            else
            {
                btn.Background = isHovered 
                    ? new SolidColorBrush(Color.FromArgb(45, 129, 140, 248)) 
                    : Brushes.Transparent;
            }
            btn.Content = BuildInfoIconVisual(isLight, isHovered);
        }

        private Button CreateInfoIconButton(string infoTitleLocKey, string infoDescLocKey)
        {
            bool isLight = _config.theme == "light";

            var btn = new Button
            {
                Width = 26,
                Height = 26,
                Margin = new Thickness(10, 0, 0, 0),
                Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = I18n.T(infoDescLocKey),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                FocusVisualStyle = null
            };

            var template = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(13));
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            borderFactory.SetValue(Border.BorderThicknessProperty, new Thickness(0));

            var contentFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            contentFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            contentFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(contentFactory);

            template.VisualTree = borderFactory;
            btn.Template = template;

            UpdateInfoButtonAppearance(btn, isLight, false);

            btn.MouseEnter += (s, e) => UpdateInfoButtonAppearance(btn, _config.theme == "light", true);
            btn.MouseLeave += (s, e) => UpdateInfoButtonAppearance(btn, _config.theme == "light", false);

            btn.Click += (s, e) =>
            {
                ModernInfoDialog.Show(this, I18n.T(infoTitleLocKey), I18n.T(infoDescLocKey), _config);
            };

            return btn;
        }

        private FrameworkElement CreateSectionHeaderWithInfo(string titleLocKey, string infoTitleLocKey, string infoDescLocKey)
        {
            var panel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 20, 0, 8)
            };

            bool isLight = _config.theme == "light";

            var tb = new TextBlock
            {
                Text = I18n.T(titleLocKey),
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = isLight 
                    ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) 
                    : new SolidColorBrush(Color.FromRgb(241, 245, 249)),
                VerticalAlignment = VerticalAlignment.Center
            };
            _locTextBlocks.Add(new Tuple<TextBlock, string>(tb, titleLocKey));
            _sectionHeaderTexts.Add(tb);
            panel.Children.Add(tb);

            var infoBtn = CreateInfoIconButton(infoTitleLocKey, infoDescLocKey);
            _infoButtons.Add(infoBtn);
            _locInfoButtons.Add(new Tuple<Button, string, string>(infoBtn, infoTitleLocKey, infoDescLocKey));

            panel.Children.Add(infoBtn);
            return panel;
        }

        private TextBlock CreateLabel(string locKey)
        {
            bool isLight = _config.theme == "light";
            var tb = new TextBlock
            {
                Text = I18n.T(locKey),
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(51, 65, 85)) : new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                VerticalAlignment = VerticalAlignment.Center
            };
            _locTextBlocks.Add(new Tuple<TextBlock, string>(tb, locKey));
            _labels.Add(tb);
            return tb;
        }

        private Border CreateSettingsBox()
        {
            bool isLight = _config.theme == "light";
            var box = new Border
            {
                Background = isLight ? Brushes.White : new SolidColorBrush(Color.FromRgb(24, 27, 38)),
                BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(45, 50, 70)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(18, 14, 18, 14),
                Margin = new Thickness(0, 0, 0, 10)
            };
            _settingsBoxes.Add(box);
            return box;
        }

        private CheckBox CreateCheckBox(string locKey, bool isChecked, string tooltipLocKey = null)
        {
            bool isLight = _config.theme == "light";
            string tipKey = string.IsNullOrEmpty(tooltipLocKey) ? (locKey + "Desc") : tooltipLocKey;
            var chk = new CheckBox
            {
                Content = I18n.T(locKey),
                ToolTip = I18n.T(tipKey),
                IsChecked = isChecked,
                FontSize = 14,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : new SolidColorBrush(Color.FromRgb(241, 245, 249)),
                Cursor = Cursors.Hand,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _locCheckBoxes.Add(new Tuple<CheckBox, string, string>(chk, locKey, tipKey));
            _checkBoxes.Add(chk);
            return chk;
        }

        private CheckBox CreateMiniCheckBox(string label, bool isChecked, string tooltipLocKey, Action<bool> onChange)
        {
            bool isLight = _config.theme == "light";
            var chk = new CheckBox
            {
                Content = label,
                ToolTip = I18n.T(tooltipLocKey),
                IsChecked = isChecked,
                FontSize = 13.5,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(51, 65, 85)) : new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                Margin = new Thickness(0, 0, 18, 0),
                Cursor = Cursors.Hand,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            chk.Click += (s, e) =>
            {
                onChange(chk.IsChecked == true);
                BackupEngine.SaveConfig(_config);
                BackupEngine.SyncScannerConfig(_config);
            };
            _locCheckBoxes.Add(new Tuple<CheckBox, string, string>(chk, null, tooltipLocKey));
            _checkBoxes.Add(chk);
            return chk;
        }

        private Button CreateStepperButton(string text, Action onClick)
        {
            bool isLight = _config.theme == "light";
            Color defaultBg = isLight ? Color.FromRgb(241, 245, 249) : Color.FromRgb(35, 41, 58);
            Color defaultBorder = isLight ? Color.FromRgb(203, 213, 225) : Color.FromRgb(58, 66, 92);
            Color hoverBg = isLight ? Color.FromRgb(226, 232, 240) : Color.FromRgb(48, 56, 80);

            var btn = new Button
            {
                Content = text,
                Width = 32,
                Height = 32,
                Background = new SolidColorBrush(defaultBg),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : Brushes.White,
                BorderBrush = new SolidColorBrush(defaultBorder),
                BorderThickness = new Thickness(1),
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Cursor = System.Windows.Input.Cursors.Hand,
                Margin = new Thickness(8, 0, 0, 0)
            };

            var template = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));

            var contentFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            contentFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
            contentFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(contentFactory);

            template.VisualTree = borderFactory;
            btn.Template = template;

            btn.MouseEnter += (s, e) => { btn.Background = new SolidColorBrush(hoverBg); };
            btn.MouseLeave += (s, e) => { btn.Background = new SolidColorBrush(defaultBg); };

            btn.Click += (s, e) => onClick();
            return btn;
        }

        private Button CreateMiniButton(string text, Color bg)
        {
            bool isLight = _config.theme == "light";
            Color defaultBg = isLight ? Color.FromRgb(241, 245, 249) : Color.FromRgb(35, 41, 58);
            Color defaultBorder = isLight ? Color.FromRgb(203, 213, 225) : Color.FromRgb(58, 66, 92);
            return new Button
            {
                Content = text,
                Background = new SolidColorBrush(defaultBg),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : Brushes.White,
                BorderBrush = new SolidColorBrush(defaultBorder),
                BorderThickness = new Thickness(1),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(12, 5, 12, 5),
                Margin = new Thickness(8, 0, 0, 0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
        }

        private Button CreateStyledButton(string text, Color bg, Brush fg, double fontSize, bool isBold)
        {
            bool isLight = _config.theme == "light";
            Color defaultBg = isLight ? Color.FromRgb(241, 245, 249) : Color.FromRgb(35, 41, 58);
            Color defaultBorder = isLight ? Color.FromRgb(203, 213, 225) : Color.FromRgb(58, 66, 92);
            Color hoverBg = isLight ? Color.FromRgb(226, 232, 240) : Color.FromRgb(48, 56, 80);

            var btn = new Button
            {
                Content = text,
                Background = new SolidColorBrush(defaultBg),
                Foreground = fg ?? (isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : Brushes.White),
                BorderBrush = new SolidColorBrush(defaultBorder),
                BorderThickness = new Thickness(1),
                FontSize = fontSize > 0 ? fontSize : 14.5,
                FontWeight = isBold ? FontWeights.Bold : FontWeights.SemiBold,
                Padding = new Thickness(22, 11, 22, 11),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            var template = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            var contentFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            contentFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
            contentFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(contentFactory);

            template.VisualTree = borderFactory;
            btn.Template = template;

            btn.MouseEnter += (s, e) => { btn.Background = new SolidColorBrush(hoverBg); };
            btn.MouseLeave += (s, e) => { btn.Background = new SolidColorBrush(defaultBg); };

            return btn;
        }

        private Button CreateFilterPill(string locKey, string filterKey)
        {
            bool isLight = _config.theme == "light";
            bool isSelected = _currentFilter == filterKey;
            Brush activeBg = isLight ? new SolidColorBrush(Color.FromRgb(71, 85, 105)) : new SolidColorBrush(Color.FromRgb(49, 58, 86));
            Brush inactiveBg = isLight ? new SolidColorBrush(Color.FromRgb(241, 245, 249)) : new SolidColorBrush(Color.FromRgb(26, 30, 44));
            Brush inactiveFg = isLight ? new SolidColorBrush(Color.FromRgb(71, 85, 105)) : new SolidColorBrush(Color.FromRgb(148, 163, 184));

            var btn = new Button
            {
                Content = I18n.T(locKey),
                Tag = filterKey,
                Background = isSelected ? activeBg : inactiveBg,
                Foreground = isSelected ? Brushes.White : inactiveFg,
                BorderBrush = isSelected ? new SolidColorBrush(Color.FromRgb(75, 88, 122)) : new SolidColorBrush(Color.FromRgb(45, 50, 70)),
                BorderThickness = new Thickness(1),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(22, 11, 22, 11),
                Margin = new Thickness(6, 0, 0, 0),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            var template = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(22));
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            var contentFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            contentFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
            contentFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(contentFactory);

            template.VisualTree = borderFactory;
            btn.Template = template;

            btn.Click += (s, e) =>
            {
                _currentFilter = filterKey;
                RefreshCards();
                UpdateFilterButtonsTheme();
            };

            return btn;
        }

        private void UpdateNavPillsTheme()
        {
            if (_tabBtnBackup == null || _tabBtnOther == null) return;
            bool isLight = _config.theme == "light";
            Brush inactiveBg = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(26, 30, 44));
            Brush inactiveFg = isLight ? new SolidColorBrush(Color.FromRgb(51, 65, 85)) : new SolidColorBrush(Color.FromRgb(156, 163, 175));
            Brush activeBg = isLight ? new SolidColorBrush(Color.FromRgb(71, 85, 105)) : new SolidColorBrush(Color.FromRgb(49, 58, 86));

            _tabBtnBackup.Background = _activeTab == "BACKUP" ? activeBg : inactiveBg;
            _tabBtnBackup.Foreground = _activeTab == "BACKUP" ? Brushes.White : inactiveFg;

            _tabBtnOther.Background = _activeTab == "OTHER"
                ? new SolidColorBrush(Color.FromRgb(99, 102, 241))
                : (isLight ? new SolidColorBrush(Color.FromRgb(241, 245, 249)) : new SolidColorBrush(Color.FromRgb(30, 35, 52)));
            _tabBtnOther.BorderBrush = _activeTab == "OTHER"
                ? new SolidColorBrush(Color.FromRgb(129, 140, 248))
                : (isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(55, 65, 90)));
            _tabBtnOther.Foreground = _activeTab == "OTHER" ? Brushes.White : inactiveFg;

            if (_btnBackupNow != null) { _btnBackupNow.Background = inactiveBg; _btnBackupNow.Foreground = inactiveFg; }
            if (_btnOpenStorage != null) { _btnOpenStorage.Background = inactiveBg; _btnOpenStorage.Foreground = inactiveFg; }
            if (_tabBtnRestore != null) { _tabBtnRestore.Background = inactiveBg; _tabBtnRestore.Foreground = inactiveFg; }
            if (_tabBtnAddProgram != null) { _tabBtnAddProgram.Background = inactiveBg; _tabBtnAddProgram.Foreground = inactiveFg; }
            if (_tabBtnScanner != null) { _tabBtnScanner.Background = inactiveBg; _tabBtnScanner.Foreground = inactiveFg; }
        }

        private void UpdateFilterButtonsTheme()
        {
            if (_btnFilterAll == null || _btnFilterGames == null || _btnFilterApps == null) return;
            bool isLight = _config.theme == "light";
            Brush activeBg = isLight ? new SolidColorBrush(Color.FromRgb(71, 85, 105)) : new SolidColorBrush(Color.FromRgb(49, 58, 86));
            Brush inactiveBg = isLight ? new SolidColorBrush(Color.FromRgb(241, 245, 249)) : new SolidColorBrush(Color.FromRgb(26, 30, 44));
            Brush inactiveFg = isLight ? new SolidColorBrush(Color.FromRgb(71, 85, 105)) : new SolidColorBrush(Color.FromRgb(148, 163, 184));

            _btnFilterAll.Background = _currentFilter == "ALL" ? activeBg : inactiveBg;
            _btnFilterAll.Foreground = _currentFilter == "ALL" ? Brushes.White : inactiveFg;

            _btnFilterGames.Background = _currentFilter == "Game" ? activeBg : inactiveBg;
            _btnFilterGames.Foreground = _currentFilter == "Game" ? Brushes.White : inactiveFg;

            _btnFilterApps.Background = _currentFilter == "App" ? activeBg : inactiveBg;
            _btnFilterApps.Foreground = _currentFilter == "App" ? Brushes.White : inactiveFg;
        }

        private void ApplyTheme(string theme)
        {
            bool isLight = theme == "light";

            WindowHelper.ApplyTitleBarTheme(this, !isLight);

            Background = isLight ? new SolidColorBrush(Color.FromRgb(241, 245, 249)) : new SolidColorBrush(Color.FromRgb(15, 17, 23));
            Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White;

            if (_bgCanvas != null)
            {
                _bgCanvas.SetTheme(isLight);
            }

            if (_headerBorder != null)
            {
                _headerBorder.Background = isLight ? Brushes.White : new SolidColorBrush(Color.FromRgb(24, 27, 38));
                _headerBorder.BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(45, 50, 70));
            }
            if (_appLogoIcon != null)
            {
                UpdateAppLogoTheme(_appLogoIcon, isLight);
            }
            if (_appTitleText != null)
            {
                var tg = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
                if (isLight)
                {
                    tg.GradientStops.Add(new GradientStop(Color.FromRgb(37, 99, 235), 0.0));   // Blue-600
                    tg.GradientStops.Add(new GradientStop(Color.FromRgb(109, 40, 217), 0.5));   // Violet-700
                    tg.GradientStops.Add(new GradientStop(Color.FromRgb(124, 58, 237), 1.0));   // Violet-600
                }
                else
                {
                    tg.GradientStops.Add(new GradientStop(Color.FromRgb(96, 165, 250), 0.0));   // Sky Blue
                    tg.GradientStops.Add(new GradientStop(Color.FromRgb(167, 139, 250), 0.5));  // Violet
                    tg.GradientStops.Add(new GradientStop(Color.FromRgb(139, 92, 246), 1.0));   // Purple
                }
                tg.Freeze();
                _appTitleText.Foreground = tg;
            }
            if (_appSubtitleText != null)
            {
                _appSubtitleText.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(100, 116, 139)) : new SolidColorBrush(Color.FromRgb(156, 163, 175));
            }
            if (_lastBackupText != null)
            {
                _lastBackupText.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(51, 65, 85)) : new SolidColorBrush(Color.FromRgb(209, 213, 219));
            }
            if (_itemsCountText != null)
            {
                _itemsCountText.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(100, 116, 139)) : new SolidColorBrush(Color.FromRgb(156, 163, 175));
            }
            if (_trackedHeader != null)
            {
                _trackedHeader.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : new SolidColorBrush(Color.FromRgb(226, 232, 240));
            }

            UpdateNavPillsTheme();
            UpdateFilterButtonsTheme();

            foreach (var box in _settingsBoxes)
            {
                box.Background = isLight ? Brushes.White : new SolidColorBrush(Color.FromRgb(24, 27, 38));
                box.BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(45, 50, 70));
            }

            foreach (var tb in _sectionHeaderTexts)
            {
                tb.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : new SolidColorBrush(Color.FromRgb(241, 245, 249));
            }

            foreach (var btn in _infoButtons)
            {
                UpdateInfoButtonAppearance(btn, isLight, false);
            }

            foreach (var lbl in _labels)
            {
                lbl.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(51, 65, 85)) : new SolidColorBrush(Color.FromRgb(209, 213, 219));
            }

            foreach (var chk in _checkBoxes)
            {
                chk.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : new SolidColorBrush(Color.FromRgb(229, 231, 235));
            }

            foreach (var tb in _textBoxes)
            {
                tb.Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(28, 31, 44));
                tb.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White;
                tb.BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(65, 75, 95));
            }

            foreach (var cb in _comboBoxes)
            {
                cb.Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(22, 31, 46));
                cb.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White;
            }

            WindowHelper.ApplyControlStyles(this, !isLight);

            if (_retentionFullText != null)
                _retentionFullText.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White;
            if (_retentionDiffText != null)
                _retentionDiffText.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White;

            if (_manifestCheckedText != null)
                _manifestCheckedText.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(100, 116, 139)) : new SolidColorBrush(Color.FromRgb(156, 163, 175));
            if (_manifestUpdatedText != null)
                _manifestUpdatedText.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(100, 116, 139)) : new SolidColorBrush(Color.FromRgb(156, 163, 175));

            if (_btnBrowseStorage != null)
            {
                _btnBrowseStorage.Background = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(55, 65, 85));
                _btnBrowseStorage.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : Brushes.White;
            }

            RefreshCards();
            RefreshRootsList();
            RefreshExclusionsList();
            RefreshRedirectsList();
            UpdateRcloneStatusUI();
        }

        // ==========================================
        // REFRESH CARDS
        // ==========================================
        private void RefreshCards()
        {
            _cardsPanel.Children.Clear();

            var filtered = _config.items.Where(x =>
            {
                if (_currentFilter == "ALL") return true;
                return x.type == _currentFilter;
            }).ToList();

            bool isLight = _config.theme == "light";

            if (filtered.Count == 0)
            {
                var emptyBorder = new Border
                {
                    Background = isLight ? Brushes.White : new SolidColorBrush(Color.FromRgb(24, 27, 38)),
                    BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(45, 50, 70)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(30, 45, 30, 45),
                    Margin = new Thickness(0, 20, 0, 0),
                    Width = 840,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                var emptyStack = new StackPanel { Orientation = Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Center };
                emptyStack.Children.Add(new TextBlock
                {
                    Text = I18n.T("EmptyTitle"),
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                emptyStack.Children.Add(new TextBlock
                {
                    Text = I18n.T("EmptySubtitle"),
                    FontSize = 13.5,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(71, 85, 105)) : new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 10, 0, 0)
                });
                emptyBorder.Child = emptyStack;
                _cardsPanel.Children.Add(emptyBorder);
            }
            else
            {
                foreach (var item in filtered)
                {
                    var card = CreateItemCard(item);
                    _cardsPanel.Children.Add(card);
                }
            }

            int enabledCount = _config.items.Count(x => x.enabled);
            _itemsCountText.Text = I18n.T("TotalItemsLabel", _config.items.Count, enabledCount);
        }

        private Border CreateItemCard(BackupItem item)
        {
            bool isLight = _config.theme == "light";

            var cardBorder = new Border
            {
                Background = isLight ? Brushes.White : new SolidColorBrush(Color.FromRgb(24, 27, 38)),
                BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(45, 50, 70)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(20, 16, 20, 16),
                Margin = new Thickness(0, 0, 0, 12),
                Width = 840,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Checkbox
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Type badge
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Info
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Actions

            // Checkbox
            var chk = new CheckBox
            {
                IsChecked = item.enabled,
                ToolTip = I18n.T("CardChkDesc"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 18, 0),
                Cursor = System.Windows.Input.Cursors.Hand,
                LayoutTransform = new ScaleTransform(1.25, 1.25)
            };
            chk.Click += (s, e) =>
            {
                item.enabled = chk.IsChecked == true;
                BackupEngine.SaveConfig(_config);
                int enabledCount = _config.items.Count(x => x.enabled);
                _itemsCountText.Text = I18n.T("TotalItemsLabel", _config.items.Count, enabledCount);
            };
            grid.Children.Add(chk);

            // Type Badge
            bool isGame = item.type == "Game";
            var typeBadge = new Border
            {
                Background = isGame 
                    ? (isLight ? new SolidColorBrush(Color.FromRgb(220, 252, 231)) : new SolidColorBrush(Color.FromRgb(6, 78, 59))) 
                    : (isLight ? new SolidColorBrush(Color.FromRgb(243, 232, 255)) : new SolidColorBrush(Color.FromRgb(76, 29, 149))),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 0, 18, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = isGame ? I18n.T("CardGameBadge") : I18n.T("CardAppBadge"),
                    FontSize = 11.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = isGame 
                        ? (isLight ? new SolidColorBrush(Color.FromRgb(22, 101, 52)) : new SolidColorBrush(Color.FromRgb(52, 211, 153))) 
                        : (isLight ? new SolidColorBrush(Color.FromRgb(107, 33, 168)) : new SolidColorBrush(Color.FromRgb(196, 181, 253)))
                }
            };
            Grid.SetColumn(typeBadge, 1);
            grid.Children.Add(typeBadge);

            // Info Panel
            var infoPanel = new StackPanel { Orientation = Orientation.Vertical, VerticalAlignment = VerticalAlignment.Center };
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal };

            titleRow.Children.Add(new TextBlock
            {
                Text = item.name,
                FontSize = 16.5,
                FontWeight = FontWeights.Bold,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White
            });

            if (item.lastSize > 0)
            {
                titleRow.Children.Add(new TextBlock
                {
                    Text = string.Format("  ({0:F2} KB)", item.lastSize / 1024.0),
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(22, 101, 52)) : new SolidColorBrush(Color.FromRgb(52, 211, 153)),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }

            infoPanel.Children.Add(titleRow);

            if (!string.IsNullOrEmpty(item.description))
            {
                infoPanel.Children.Add(new TextBlock
                {
                    Text = item.description,
                    FontSize = 13,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(71, 85, 105)) : new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                    Margin = new Thickness(0, 3, 0, 0)
                });
            }

            // Path preview
            if (item.paths != null && item.paths.Count > 0)
            {
                string pathPreview = string.Join("; ", item.paths.ToArray());
                if (pathPreview.Length > 75) pathPreview = pathPreview.Substring(0, 72) + "...";

                infoPanel.Children.Add(new TextBlock
                {
                    Text = "📁 " + pathPreview,
                    FontSize = 11.5,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(37, 99, 235)) : new SolidColorBrush(Color.FromRgb(96, 165, 250)),
                    Margin = new Thickness(0, 4, 0, 0),
                    ToolTip = string.Join(Environment.NewLine, item.paths.ToArray())
                });
            }

            // Registry keys preview
            if (item.registryKeys != null && item.registryKeys.Count > 0)
            {
                string regPreview = string.Join("; ", item.registryKeys.ToArray());
                if (regPreview.Length > 75) regPreview = regPreview.Substring(0, 72) + "...";

                infoPanel.Children.Add(new TextBlock
                {
                    Text = "🔑 " + regPreview,
                    FontSize = 11.5,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(180, 83, 9)) : new SolidColorBrush(Color.FromRgb(251, 191, 36)),
                    Margin = new Thickness(0, 3, 0, 0),
                    ToolTip = string.Join(Environment.NewLine, item.registryKeys.ToArray())
                });
            }

            Grid.SetColumn(infoPanel, 2);
            grid.Children.Add(infoPanel);

            // Actions panel
            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            // Open Backup Folder Button
            var btnBackupFolder = new Button
            {
                Content = "📦",
                ToolTip = I18n.T("CardOpenBackupTip"),
                Background = isLight ? new SolidColorBrush(Color.FromRgb(224, 231, 255)) : new SolidColorBrush(Color.FromRgb(45, 55, 75)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(67, 56, 202)) : new SolidColorBrush(Color.FromRgb(147, 197, 253)),
                FontSize = 16.5,
                Padding = new Thickness(14, 9, 14, 9),
                Margin = new Thickness(0, 0, 10, 0),
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnBackupFolder.Click += (s, e) =>
            {
                string storageRoot = BackupEngine.GetStorageRoot(_config);
                string safeName = BackupEngine.SanitizeFileName(item.name);
                string bDir = Path.Combine(storageRoot, item.type + "s", safeName);
                if (!Directory.Exists(bDir)) Directory.CreateDirectory(bDir);
                OpenInExplorer(bDir);
            };
            actions.Children.Add(btnBackupFolder);

            // Open Source Folder Button
            var btnOpen = new Button
            {
                Content = "📂",
                ToolTip = I18n.T("CardOpenLiveTip"),
                Background = isLight ? new SolidColorBrush(Color.FromRgb(241, 245, 249)) : new SolidColorBrush(Color.FromRgb(38, 44, 62)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : Brushes.White,
                FontSize = 16.5,
                Padding = new Thickness(14, 9, 14, 9),
                Margin = new Thickness(0, 0, 10, 0),
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnOpen.Click += (s, e) =>
            {
                if (item.paths != null && item.paths.Count > 0)
                {
                    string target = item.paths.FirstOrDefault(p =>
                    {
                        string exp = Environment.ExpandEnvironmentVariables(p);
                        return Directory.Exists(exp) || File.Exists(exp);
                    }) ?? item.paths[0];

                    OpenInExplorer(target);
                }
                else
                {
                    MessageBox.Show(I18n.T("CardOnlyRegistryNote"), "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            };
            actions.Children.Add(btnOpen);

            // Delete item Button
            var btnDelete = new Button
            {
                Content = "🗑",
                ToolTip = I18n.T("CardDeleteTip"),
                Background = isLight ? new SolidColorBrush(Color.FromRgb(254, 226, 226)) : new SolidColorBrush(Color.FromRgb(69, 26, 26)),
                Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68)),
                FontSize = 16.5,
                Padding = new Thickness(14, 9, 14, 9),
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnDelete.Click += (s, e) =>
            {
                var res = MessageBox.Show(I18n.T("CardDeleteConfirm", item.name), I18n.T("CardDeleteTitle"), MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res == MessageBoxResult.Yes)
                {
                    _config.items.Remove(item);
                    BackupEngine.SaveConfig(_config);
                    try
                    {
                        string storageRoot = BackupEngine.GetStorageRoot(_config);
                        string safeName = BackupEngine.SanitizeFileName(item.name);
                        string itemBackupDir = Path.Combine(storageRoot, item.type + "s", safeName);
                        if (Directory.Exists(itemBackupDir))
                        {
                            Directory.Delete(itemBackupDir, true);
                        }
                    }
                    catch { }
                    RefreshCards();
                }
            };
            actions.Children.Add(btnDelete);

            Grid.SetColumn(actions, 3);
            grid.Children.Add(actions);

            cardBorder.Child = grid;
            return cardBorder;
        }

        private void OpenInExplorer(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            string expanded = Environment.ExpandEnvironmentVariables(path.Trim());

            try
            {
                if (File.Exists(expanded))
                {
                    // Open folder with file highlighted
                    Process.Start("explorer.exe", string.Format("/select,\"{0}\"", expanded));
                    return;
                }

                if (Directory.Exists(expanded))
                {
                    // Open folder directly via ShellExecute (immune to spaces, commas, special characters)
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = expanded,
                        UseShellExecute = true
                    });
                    return;
                }

                // If path doesn't exist yet, check parent directory
                string parent = Path.GetDirectoryName(expanded);
                if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = parent,
                        UseShellExecute = true
                    });
                    return;
                }

                MessageBox.Show((I18n.CurrentLanguage == "en" ? "Folder does not exist yet:\n" : "Папка еще не создана на диске:\n") + expanded, 
                    I18n.CurrentLanguage == "en" ? "Information" : "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show((I18n.CurrentLanguage == "en" ? "Failed to open folder:\n" : "Не удалось открыть проводник:\n") + ex.Message, 
                    I18n.CurrentLanguage == "en" ? "Error" : "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RunBackupAsync()
        {
            _progressBar.Visibility = Visibility.Visible;
            _progressBar.Value = 0;
            _actionStatusText.Text = "  •  " + I18n.T("StatusBackingUp");

            var dispatcher = Dispatcher.CurrentDispatcher;

            Action worker = () =>
            {
                BackupEngine.PerformBackup(_config, (msg, pct) =>
                {
                    dispatcher.Invoke(new Action(() =>
                    {
                        _actionStatusText.Text = "  •  " + msg;
                        _progressBar.Value = pct;
                    }));
                });

                dispatcher.Invoke(new Action(() =>
                {
                    _progressBar.Visibility = Visibility.Collapsed;
                    _lastBackupText.Text = I18n.T("LastBackupLabel") + " " + _config.lastBackupTime;
                    _actionStatusText.Text = "  •  " + I18n.T("StatusDone");
                    RefreshCards();
                    MessageBox.Show("Резервное копирование успешно завершено!\nВсе файлы, реестры и инструкции сохранены в " + _config.backupFolder, "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }));
            };

            worker.BeginInvoke(null, null);
        }

        private void OpenRestoreDialog()
        {
            var win = new RestoreWindow(_config);
            win.Owner = this;
            win.ShowDialog();
            RefreshCards();
        }

        private void OpenAddDialog()
        {
            var win = new AddItemWindow(_config);
            win.Owner = this;
            if (win.ShowDialog() == true)
            {
                RefreshCards();
            }
        }

        private void OpenAddProgramDialog()
        {
            var win = new AddProgramWindow(_config);
            win.Owner = this;
            if (win.ShowDialog() == true)
            {
                RefreshCards();
            }
        }

        private void OpenScannerDialog()
        {
            var win = new ScannerWindow(_config, (addedCount) =>
            {
                RefreshCards();
                MessageBox.Show(
                    string.Format("Успешно добавлено {0} новых игр с сохранениями!\n\nОни появились в главном списке. Нажмите «Создать бэкап сейчас», чтобы сохранить их.", addedCount),
                    "Сканер игр • Успех",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            });
            win.Owner = this;
            win.ShowDialog();
        }
    }

    // ==========================================
    // ADD ITEM WINDOW
    // ==========================================
    public class AddItemWindow : Window
    {
        private AppConfig _config;
        private TextBox _nameBox;
        private ComboBox _typeCombo;
        private TextBox _descBox;
        private TextBox _pathsBox;
        private TextBox _registryBox;

        public AddItemWindow(AppConfig cfg)
        {
            _config = cfg;
            bool isLight = _config.theme == "light";

            WindowHelper.ApplyTitleBarTheme(this, !isLight);

            Title = "Добавить игру или программу";
            Width = 690;
            Height = 840;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = isLight ? new SolidColorBrush(Color.FromRgb(241, 245, 249)) : new SolidColorBrush(Color.FromRgb(20, 23, 33));
            Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White;
            FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI, sans-serif");
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

            var panel = new StackPanel { Margin = new Thickness(24) };

            // ==========================================
            // БЛОК АВТОПОИСКА НАСТРОЕК ПРОГРАММЫ
            // ==========================================
            var autoCard = new Border
            {
                Background = isLight ? new SolidColorBrush(Color.FromRgb(240, 244, 255)) : new SolidColorBrush(Color.FromRgb(26, 32, 50)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(99, 102, 241)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(0, 0, 0, 18),
                AllowDrop = true
            };

            var autoStack = new StackPanel();

            var autoTitle = new TextBlock
            {
                Text = "🎯 Автопоиск данных программы по ярлыку (.lnk) или .exe",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : Brushes.White,
                Margin = new Thickness(0, 0, 0, 4)
            };
            autoStack.Children.Add(autoTitle);

            var autoSubtitle = new TextBlock
            {
                Text = "Перетащите сюда ярлык с рабочего стола или файл .exe — программа сама определит название, папки в AppData и ветки реестра:",
                FontSize = 12,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(100, 116, 139)) : new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            };
            autoStack.Children.Add(autoSubtitle);

            var btnAutoDetect = new Button
            {
                Content = "🚀 Выбрать ярлык (.lnk) или .exe для автопоиска данных",
                Height = 38,
                Background = isLight ? new SolidColorBrush(Color.FromRgb(224, 231, 255)) : new SolidColorBrush(Color.FromRgb(38, 46, 74)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 58, 138)) : new SolidColorBrush(Color.FromRgb(199, 210, 254)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(99, 102, 241)),
                BorderThickness = new Thickness(1),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Cursor = System.Windows.Input.Cursors.Hand,
                Padding = new Thickness(16, 0, 16, 0)
            };

            var autoStatus = new TextBlock
            {
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0),
                Visibility = Visibility.Collapsed
            };

            Action<string> runDetect = (filePath) =>
            {
                try
                {
                    var res = BackupEngine.DetectProgramData(filePath);
                    if (res != null)
                    {
                        if (!string.IsNullOrEmpty(res.SuggestedName)) _nameBox.Text = res.SuggestedName;
                        if (res.SuggestedType == "App") _typeCombo.SelectedIndex = 1;
                        else if (res.SuggestedType == "Game") _typeCombo.SelectedIndex = 0;

                        if (!string.IsNullOrEmpty(res.SuggestedDescription))
                            _descBox.Text = res.SuggestedDescription;

                        if (res.Paths != null && res.Paths.Count > 0)
                        {
                            _pathsBox.Text = string.Join(Environment.NewLine, res.Paths);
                        }

                        if (res.RegistryKeys != null && res.RegistryKeys.Count > 0)
                        {
                            _registryBox.Text = string.Join(Environment.NewLine, res.RegistryKeys);
                        }

                        autoStatus.Text = res.StatusMessage;
                        autoStatus.Visibility = Visibility.Visible;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка автопоиска: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };

            btnAutoDetect.Click += (s, e) =>
            {
                using (var ofd = new OpenFileDialog())
                {
                    ofd.Filter = "Ярлыки и программы (*.lnk;*.exe)|*.lnk;*.exe|Все файлы (*.*)|*.*";
                    string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                    if (Directory.Exists(desktop)) ofd.InitialDirectory = desktop;

                    if (ofd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        runDetect(ofd.FileName);
                    }
                }
            };

            autoCard.Drop += (s, e) =>
            {
                if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
                {
                    var files = (string[])e.Data.GetData(System.Windows.DataFormats.FileDrop);
                    if (files != null && files.Length > 0)
                    {
                        runDetect(files[0]);
                    }
                }
            };
            autoCard.DragOver += (s, e) =>
            {
                if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
                    e.Effects = System.Windows.DragDropEffects.Copy;
                else
                    e.Effects = System.Windows.DragDropEffects.None;
                e.Handled = true;
            };

            this.AllowDrop = true;
            this.Drop += (s, e) =>
            {
                if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
                {
                    var files = (string[])e.Data.GetData(System.Windows.DataFormats.FileDrop);
                    if (files != null && files.Length > 0)
                    {
                        runDetect(files[0]);
                    }
                }
            };
            this.DragOver += (s, e) =>
            {
                if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
                    e.Effects = System.Windows.DragDropEffects.Copy;
                else
                    e.Effects = System.Windows.DragDropEffects.None;
                e.Handled = true;
            };

            autoStack.Children.Add(btnAutoDetect);
            autoStack.Children.Add(autoStatus);
            autoCard.Child = autoStack;
            panel.Children.Add(autoCard);

            panel.Children.Add(new TextBlock { Text = "Название игры или программы:", FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5), Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White });
            _nameBox = new TextBox { Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(28, 31, 44)), Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White, BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(65, 75, 95)), FontSize = 13.5, Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 0, 12) };
            panel.Children.Add(_nameBox);

            panel.Children.Add(new TextBlock { Text = "Тип:", FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5), Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White });
            _typeCombo = new ComboBox { Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(22, 31, 46)), Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White, FontSize = 13.5, Margin = new Thickness(0, 0, 0, 12) };
            _typeCombo.Items.Add("Game (Игра)");
            _typeCombo.Items.Add("App (Программа)");
            _typeCombo.SelectedIndex = 0; // Default to Game in custom adder
            panel.Children.Add(_typeCombo);

            panel.Children.Add(new TextBlock { Text = "Описание (необязательно):", FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5), Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White });
            _descBox = new TextBox { Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(28, 31, 44)), Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White, BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(65, 75, 95)), FontSize = 13.5, Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 0, 12) };
            panel.Children.Add(_descBox);

            panel.Children.Add(new TextBlock { Text = "📁 Пути к сохранениям или папкам данных (каждый путь с новой строки):", FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5), Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White });

            // Green Callout Tip Box
            var tipBorder = new Border
            {
                BorderBrush = new SolidColorBrush(Color.FromRgb(16, 185, 129)), // Emerald-500
                BorderThickness = new Thickness(3.5, 0, 0, 0),
                Background = isLight 
                    ? new SolidColorBrush(Color.FromArgb(40, 16, 185, 129)) 
                    : new SolidColorBrush(Color.FromArgb(32, 16, 185, 129)),
                CornerRadius = new CornerRadius(0, 6, 6, 0),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 6, 0, 12)
            };
            var tipStack = new StackPanel { Orientation = Orientation.Vertical };
            var tipHeader = new TextBlock
            {
                Text = "СОВЕТ ДЛЯ ПРОГРАММ",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(5, 150, 105)) : new SolidColorBrush(Color.FromRgb(52, 211, 153)),
                Margin = new Thickness(0, 0, 0, 4)
            };
            tipStack.Children.Add(tipHeader);
            var tipText = new TextBlock
            {
                Text = "Для программ указывайте папки настроек (в AppData, Документах или реестре).\nИспользуйте кнопку автопоиска выше — программа сама найдёт и подставит их!",
                FontSize = 12.5,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 18
            };
            tipStack.Children.Add(tipText);
            tipBorder.Child = tipStack;
            panel.Children.Add(tipBorder);

            Action updateTip = () =>
            {
                bool isApp = _typeCombo.SelectedIndex == 1;
                autoCard.Visibility = isApp ? Visibility.Visible : Visibility.Collapsed;
                if (isApp)
                {
                    tipHeader.Text = "СОВЕТ ДЛЯ ПРОГРАММ";
                    tipText.Text = "Для программ указывайте папки настроек (в AppData, Документах или реестре).\nИспользуйте кнопку автопоиска выше — программа сама найдёт и подставит их!";
                }
                else
                {
                    tipHeader.Text = "СОВЕТ ДЛЯ ИГР";
                    tipText.Text = "Указывайте папку с самими сейвами или конфигами, а не всю установленную игру (на 20–50 ГБ).\nДля автоматического поиска сохранений торрент- и Steam-игр используйте «1. Сканер игр».";
                }
            };
            _typeCombo.SelectionChanged += (s, e) => updateTip();
            updateTip();

            _pathsBox = new TextBox { Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(28, 31, 44)), Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White, BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(65, 75, 95)), FontSize = 13, Height = 80, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 0, 8) };
            panel.Children.Add(_pathsBox);

            var pathButtons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
            var btnAddFolder = new Button { Content = "📁 Выбрать папку...", Background = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(45, 50, 70)), Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : Brushes.White, Padding = new Thickness(14, 6, 14, 6), BorderThickness = new Thickness(0), Cursor = System.Windows.Input.Cursors.Hand };
            btnAddFolder.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog())
                {
                    if (fbd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        if (!string.IsNullOrEmpty(_pathsBox.Text)) _pathsBox.Text += Environment.NewLine;
                        _pathsBox.Text += fbd.SelectedPath;
                    }
                }
            };
            pathButtons.Children.Add(btnAddFolder);

            var btnAddFile = new Button { Content = "📄 Выбрать файл...", Background = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(45, 50, 70)), Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : Brushes.White, Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(10, 0, 0, 0), BorderThickness = new Thickness(0), Cursor = System.Windows.Input.Cursors.Hand };
            btnAddFile.Click += (s, e) =>
            {
                using (var ofd = new OpenFileDialog())
                {
                    if (ofd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        if (!string.IsNullOrEmpty(_pathsBox.Text)) _pathsBox.Text += Environment.NewLine;
                        _pathsBox.Text += ofd.FileName;
                    }
                }
            };
            pathButtons.Children.Add(btnAddFile);
            panel.Children.Add(pathButtons);

            panel.Children.Add(new TextBlock { Text = "🔑 Ветки реестра (необязательно, например HKEY_CURRENT_USER\\Software\\...):", FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5), Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White });
            _registryBox = new TextBox { Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(28, 31, 44)), Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White, BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(65, 75, 95)), FontSize = 13, Height = 60, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 0, 20) };
            panel.Children.Add(_registryBox);

            var btnSave = new Button
            {
                Content = "Сохранить",
                Background = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(35, 41, 58)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(58, 66, 92)),
                BorderThickness = new Thickness(1),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(24, 10, 24, 10),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnSave.Click += (s, e) =>
            {
                string name = (_nameBox.Text ?? "").Trim();
                if (string.IsNullOrEmpty(name))
                {
                    MessageBox.Show("Введите название!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var paths = (_pathsBox.Text ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => !string.IsNullOrEmpty(x)).ToList();
                var reg = (_registryBox.Text ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => !string.IsNullOrEmpty(x)).ToList();

                // Проверка: не указал ли пользователь корневую папку игры с .exe
                foreach (var p in paths)
                {
                    try
                    {
                        string exp = Environment.ExpandEnvironmentVariables(p);
                        if (Directory.Exists(exp))
                        {
                            var di = new DirectoryInfo(exp);
                            var exes = di.GetFiles("*.exe", SearchOption.TopDirectoryOnly);
                            if (exes.Length > 0)
                            {
                                var res = MessageBox.Show(
                                    string.Format("Внимание!\nПапка «{0}» содержит исполняемые файлы игры ({1}).\n\nПохоже, вы указали папку установки самой игры, а не сохранения.\nРезервное копирование всей игры может занять десятки гигабайт.\n\nВы уверены, что хотите добавить именно эту папку?", di.Name, exes[0].Name),
                                    "Предупреждение о папке игры",
                                    MessageBoxButton.YesNo,
                                    MessageBoxImage.Warning);
                                if (res == MessageBoxResult.No)
                                {
                                    return;
                                }
                                break;
                            }
                        }
                    }
                    catch { }
                }

                var item = new BackupItem
                {
                    id = BackupEngine.SanitizeFileName(name).ToLower().Replace(' ', '_'),
                    name = name,
                    type = _typeCombo.SelectedIndex == 0 ? "Game" : "App",
                    description = _descBox.Text ?? "",
                    paths = paths,
                    registryKeys = reg,
                    enabled = true,
                    lastBackup = "Ожидает бэкапа",
                    lastSize = 0
                };

                _config.items.Add(item);
                BackupEngine.SaveConfig(_config);
                DialogResult = true;
                Close();
            };
            panel.Children.Add(btnSave);

            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = panel
            };
            Content = scroll;
        }
    }

    // ==========================================
    // RESTORE WINDOW
    // ==========================================
    public class RestoreWindow : Window
    {
        private AppConfig _config;
        private List<CheckBox> _itemCheckboxes = new List<CheckBox>();

        public RestoreWindow(AppConfig cfg)
        {
            _config = cfg;
            bool isLight = _config.theme == "light";

            WindowHelper.ApplyTitleBarTheme(this, !isLight);

            Title = "Восстановление резервных копий";
            Width = 720;
            Height = 620;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = isLight ? new SolidColorBrush(Color.FromRgb(241, 245, 249)) : new SolidColorBrush(Color.FromRgb(20, 23, 33));
            Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White;
            FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI, sans-serif");
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

            var mainGrid = new Grid { Margin = new Thickness(26) };
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 16) };
            header.Children.Add(new TextBlock { Text = "Выберите игры и программы для восстановления:", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White });
            header.Children.Add(new TextBlock { Text = "Файлы сохранений и ветки реестра вернутся на исходные места.", FontSize = 13, Foreground = isLight ? new SolidColorBrush(Color.FromRgb(71, 85, 105)) : new SolidColorBrush(Color.FromRgb(156, 163, 175)), Margin = new Thickness(0, 4, 0, 0) });
            Grid.SetRow(header, 0);
            mainGrid.Children.Add(header);

            var stack = new StackPanel();
            foreach (var it in _config.items)
            {
                var chk = new CheckBox
                {
                    Content = string.Format("{0} ({1})", it.name, it.type == "Game" ? "Игра" : "Программа"),
                    ToolTip = I18n.T("RestoreItemChkDesc"),
                    IsChecked = true,
                    Tag = it.id,
                    FontSize = 14,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                    Margin = new Thickness(0, 6, 0, 6),
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                _itemCheckboxes.Add(chk);
                stack.Children.Add(chk);
            }

            var scroll = new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            Grid.SetRow(scroll, 1);
            mainGrid.Children.Add(scroll);

            var bottomBar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            var btnRestore = new Button
            {
                Content = "🔄 Восстановить выбранные",
                Background = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(35, 41, 58)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(58, 66, 92)),
                BorderThickness = new Thickness(1),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(22, 10, 22, 10),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnRestore.Click += (s, e) =>
            {
                var selectedIds = _itemCheckboxes.Where(x => x.IsChecked == true).Select(x => x.Tag as string).ToList();
                if (selectedIds.Count == 0)
                {
                    MessageBox.Show("Выберите хотя бы один элемент!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                btnRestore.IsEnabled = false;
                btnRestore.Content = "Восстановление...";

                BackupEngine.PerformRestore(_config, selectedIds);
                MessageBox.Show("Восстановление успешно завершено!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                Close();
            };
            bottomBar.Children.Add(btnRestore);

            var btnCancel = new Button { Content = "Отмена", Background = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(45, 50, 70)), Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : Brushes.White, FontSize = 14, Padding = new Thickness(18, 10, 18, 10), Margin = new Thickness(10, 0, 0, 0), BorderThickness = new Thickness(0), Cursor = System.Windows.Input.Cursors.Hand };
            btnCancel.Click += (s, e) => Close();
            bottomBar.Children.Add(btnCancel);

            Grid.SetRow(bottomBar, 2);
            mainGrid.Children.Add(bottomBar);

            Content = mainGrid;
        }
    }

    // ==========================================
    // PROMPT DIALOG
    // ==========================================
    public class PromptDialog : Window
    {
        public string InputText { get; private set; }
        private TextBox _inputBox;

        public PromptDialog(string title, string prompt, string defaultVal = "", Window owner = null, bool isLight = false)
        {
            WindowHelper.ApplyTitleBarTheme(this, !isLight);
            Title = title;
            Width = 540;
            Height = 220;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Owner = owner;
            ResizeMode = ResizeMode.NoResize;
            Background = isLight ? new SolidColorBrush(Color.FromRgb(241, 245, 249)) : new SolidColorBrush(Color.FromRgb(15, 17, 23));
            Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White;
            FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI, sans-serif");

            var mainGrid = new Grid { Margin = new Thickness(24) };
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var lbl = new TextBlock
            {
                Text = prompt,
                FontSize = 13,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(51, 65, 85)) : new SolidColorBrush(Color.FromRgb(209, 213, 219)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            };
            Grid.SetRow(lbl, 0);
            mainGrid.Children.Add(lbl);

            _inputBox = new TextBox
            {
                Text = defaultVal,
                FontSize = 13.5,
                Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(65, 75, 95)),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 16)
            };
            Grid.SetRow(_inputBox, 1);
            mainGrid.Children.Add(_inputBox);

            var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Grid.SetRow(btns, 2);

            var btnOk = new Button
            {
                Content = "OK",
                Width = 100,
                Height = 34,
                Background = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(35, 41, 58)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(58, 66, 92)),
                BorderThickness = new Thickness(1),
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 10, 0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnOk.Click += (s, e) =>
            {
                InputText = (_inputBox.Text ?? "").Trim();
                DialogResult = true;
            };

            var btnCancel = new Button
            {
                Content = "Отмена",
                Width = 90,
                Height = 34,
                Background = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(45, 50, 70)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : Brushes.White,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnCancel.Click += (s, e) => DialogResult = false;

            btns.Children.Add(btnOk);
            btns.Children.Add(btnCancel);
            mainGrid.Children.Add(btns);

            Content = mainGrid;
            Loaded += (s, e) => { _inputBox.Focus(); _inputBox.SelectAll(); };
        }
    }

    // ==========================================
    // ADD REDIRECT DIALOG
    // ==========================================
    public class AddRedirectDialog : Window
    {
        public string SourcePath { get; private set; }
        public string TargetPath { get; private set; }

        private TextBox _sourceBox;
        private TextBox _targetBox;

        public AddRedirectDialog(Window owner = null, bool isLight = false)
        {
            WindowHelper.ApplyTitleBarTheme(this, !isLight);
            Title = "Добавить перенаправление путей";
            Width = 620;
            Height = 300;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Owner = owner;
            ResizeMode = ResizeMode.NoResize;
            Background = isLight ? new SolidColorBrush(Color.FromRgb(241, 245, 249)) : new SolidColorBrush(Color.FromRgb(15, 17, 23));
            Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White;
            FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI, sans-serif");

            var mainGrid = new Grid { Margin = new Thickness(24) };
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Source
            var srcPanel = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 16) };
            srcPanel.Children.Add(new TextBlock
            {
                Text = "Исходный путь (Откуда):",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(51, 65, 85)) : new SolidColorBrush(Color.FromRgb(209, 213, 219)),
                Margin = new Thickness(0, 0, 0, 6)
            });
            var srcRow = new Grid();
            srcRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            srcRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _sourceBox = new TextBox
            {
                FontSize = 13,
                Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(65, 75, 95)),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetColumn(_sourceBox, 0);
            srcRow.Children.Add(_sourceBox);

            var btnBrowseSrc = new Button
            {
                Content = "📁 Обзор...",
                Padding = new Thickness(12, 6, 12, 6),
                Background = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(55, 65, 85)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : Brushes.White,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnBrowseSrc.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog())
                {
                    fbd.Description = "Выберите исходную папку для перенаправления:";
                    if (fbd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                        _sourceBox.Text = fbd.SelectedPath;
                }
            };
            Grid.SetColumn(btnBrowseSrc, 1);
            srcRow.Children.Add(btnBrowseSrc);
            srcPanel.Children.Add(srcRow);
            Grid.SetRow(srcPanel, 0);
            mainGrid.Children.Add(srcPanel);

            // Target
            var dstPanel = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 0, 0, 20) };
            dstPanel.Children.Add(new TextBlock
            {
                Text = "Целевой путь (Куда подменять):",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(51, 65, 85)) : new SolidColorBrush(Color.FromRgb(209, 213, 219)),
                Margin = new Thickness(0, 0, 0, 6)
            });
            var dstRow = new Grid();
            dstRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dstRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _targetBox = new TextBox
            {
                FontSize = 13,
                Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(28, 31, 44)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(65, 75, 95)),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetColumn(_targetBox, 0);
            dstRow.Children.Add(_targetBox);

            var btnBrowseDst = new Button
            {
                Content = "📁 Обзор...",
                Padding = new Thickness(12, 6, 12, 6),
                Background = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(55, 65, 85)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : Brushes.White,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnBrowseDst.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog())
                {
                    fbd.Description = "Выберите целевую папку подмены:";
                    if (fbd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                        _targetBox.Text = fbd.SelectedPath;
                }
            };
            Grid.SetColumn(btnBrowseDst, 1);
            dstRow.Children.Add(btnBrowseDst);
            dstPanel.Children.Add(dstRow);
            Grid.SetRow(dstPanel, 1);
            mainGrid.Children.Add(dstPanel);

            // Action Buttons
            var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
            Grid.SetRow(btns, 2);

            var btnSave = new Button
            {
                Content = "Сохранить правило",
                Width = 160,
                Height = 34,
                Background = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(35, 41, 58)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(58, 66, 92)),
                BorderThickness = new Thickness(1),
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 10, 0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnSave.Click += (s, e) =>
            {
                string src = (_sourceBox.Text ?? "").Trim();
                string dst = (_targetBox.Text ?? "").Trim();
                if (string.IsNullOrEmpty(src) || string.IsNullOrEmpty(dst))
                {
                    MessageBox.Show("Пожалуйста, заполните оба пути (Откуда и Куда).", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                SourcePath = src;
                TargetPath = dst;
                DialogResult = true;
            };

            var btnCancel = new Button
            {
                Content = "Отмена",
                Width = 90,
                Height = 34,
                Background = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(45, 50, 70)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : Brushes.White,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnCancel.Click += (s, e) => DialogResult = false;

            btns.Children.Add(btnSave);
            btns.Children.Add(btnCancel);
            mainGrid.Children.Add(btns);

            Content = mainGrid;
        }
    }

    // ==========================================
    // SCHEDULE MANAGER
    // ==========================================
    public static class ScheduleManager
    {
        public static void UpdateTasks(AppConfig cfg)
        {
            string exePath = null;
            try
            {
                var proc = Process.GetCurrentProcess();
                if (proc != null && proc.MainModule != null)
                    exePath = proc.MainModule.FileName;
            }
            catch { }
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
            {
                exePath = Path.Combine(BackupEngine.AppDir, "Savero.exe");
            }

            if (cfg.autoOnStartup)
            {
                try
                {
                    string args = string.Format("/create /tn \"Savero_Startup\" /tr \"\\\"{0}\\\" --silent\" /sc onlogon /f", exePath);
                    Process.Start(new ProcessStartInfo("schtasks.exe", args) { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true });
                    Process.Start(new ProcessStartInfo("schtasks.exe", "/delete /tn \"Backuper_Startup\" /f") { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true });
                    BackupEngine.Log("Зарегистрирована задача автозапуска: Savero_Startup");

                    // Разрешаем выполнение от батареи (для ноутбуков)
                    string psCmd = "$t = Get-ScheduledTask -TaskName 'Savero_Startup' -ErrorAction SilentlyContinue; if ($t) { $t.Settings.DisallowStartIfOnBatteries = $false; $t.Settings.StopIfGoingOnBatteries = $false; Set-ScheduledTask $t }";
                    Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -Command \"" + psCmd + "\"") { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true });
                }
                catch { }
            }
            else
            {
                try
                {
                    Process.Start(new ProcessStartInfo("schtasks.exe", "/delete /tn \"Savero_Startup\" /f") { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true });
                    Process.Start(new ProcessStartInfo("schtasks.exe", "/delete /tn \"Backuper_Startup\" /f") { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true });
                }
                catch { }
            }

            if (cfg.autoOnShutdown)
            {
                try
                {
                    string args = string.Format("/create /tn \"Savero_Shutdown\" /tr \"\\\"{0}\\\" --silent\" /sc onevent /ec System /mo \"*[System[(EventID=1074)]]\" /f", exePath);
                    Process.Start(new ProcessStartInfo("schtasks.exe", args) { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true });
                    Process.Start(new ProcessStartInfo("schtasks.exe", "/delete /tn \"Backuper_Shutdown\" /f") { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true });
                    BackupEngine.Log("Зарегистрирована задача завершения: Savero_Shutdown");

                    // Разрешаем выполнение от батареи (для ноутбуков)
                    string psCmd = "$t = Get-ScheduledTask -TaskName 'Savero_Shutdown' -ErrorAction SilentlyContinue; if ($t) { $t.Settings.DisallowStartIfOnBatteries = $false; $t.Settings.StopIfGoingOnBatteries = $false; Set-ScheduledTask $t }";
                    Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -Command \"" + psCmd + "\"") { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true });
                }
                catch { }
            }
            else
            {
                try
                {
                    Process.Start(new ProcessStartInfo("schtasks.exe", "/delete /tn \"Savero_Shutdown\" /f") { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true });
                    Process.Start(new ProcessStartInfo("schtasks.exe", "/delete /tn \"Backuper_Shutdown\" /f") { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true });
                }
                catch { }
            }
        }
    }

    // ==========================================
    // APP ENTRY POINT
    // ==========================================
    public class App
    {
        [STAThread]
        public static void Main(string[] args)
        {
            try
            {
                bool isSilent = args.Any(x => x.ToLower() == "--silent" || x.ToLower() == "--auto" || x.ToLower() == "-s" || x.ToLower() == "--startup" || x.ToLower() == "--shutdown");

                if (isSilent)
                {
                    var cfg = BackupEngine.LoadConfig();
                    ScheduleManager.UpdateTasks(cfg);
                    BackupEngine.SyncScannerConfig(cfg);
                    BackupEngine.PerformBackup(cfg);
                    return;
                }

                var app = new System.Windows.Application();
                var window = new MainWindow();
                app.Run(window);
            }
            catch (Exception ex)
            {
                BackupEngine.Log("CRITICAL MAIN ERROR: " + ex.ToString());
            }
        }
    }
}
