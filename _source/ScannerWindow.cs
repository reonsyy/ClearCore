using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SaveroApp
{
    public class ScannerWindow : Window
    {
        private AppConfig _config;
        private Action<int> _onGamesAdded;
        private List<DetectedGame> _detectedGames = new List<DetectedGame>();
        private StackPanel _cardsPanel;
        private Border _loadingBorder;
        private ScrollViewer _scrollViewer;
        private TextBlock _statsText;
        private TextBlock _selectionSummaryText;
        private Button _btnAddSelected;
        private TextBox _searchBox;

        public ScannerWindow(AppConfig config, Action<int> onGamesAdded)
        {
            _config = config;
            _onGamesAdded = onGamesAdded;

            Title = "🔍 Сканер сохранений игр • База 12 500+ игр";
            Width = 1060;
            Height = 780;
            MinWidth = 880;
            MinHeight = 600;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = new SolidColorBrush(Color.FromRgb(15, 17, 23)); // #0F1117
            Foreground = Brushes.White;
            FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI, sans-serif");
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            WindowHelper.ApplyTitleBarTheme(this, _config.theme != "light");

            BuildUI();
            Loaded += (s, e) => StartScanAsync();
        }

        private void BuildUI()
        {
            var mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Header
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: Filter & Action bar
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 2: Body (Loading or Cards)
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 3: Bottom action bar

            // ==========================================
            // 0. TOP HEADER
            // ==========================================
            var headerBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(24, 27, 38)), // #181B26
                BorderBrush = new SolidColorBrush(Color.FromRgb(45, 50, 70)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(30, 20, 30, 18)
            };

            var headerStack = new StackPanel { Orientation = Orientation.Vertical };
            headerStack.Children.Add(new TextBlock
            {
                Text = "🔍 Сканер сохранений игр",
                FontSize = 24,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(241, 245, 249))
            });
            headerStack.Children.Add(new TextBlock
            {
                Text = "База данных PCGamingWiki • Более 12 500 поддерживаемых игр • Автоматический поиск в Steam, библиотеках игр и AppData",
                FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                Margin = new Thickness(0, 4, 0, 0)
            });
            headerBorder.Child = headerStack;
            Grid.SetRow(headerBorder, 0);
            mainGrid.Children.Add(headerBorder);

            // ==========================================
            // 1. FILTER & CONTROLS BAR
            // ==========================================
            var filterBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(18, 21, 30)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(35, 40, 56)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(30, 12, 30, 12)
            };

            var filterGrid = new Grid();
            filterGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(300) }); // Search box
            filterGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Stats text
            filterGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Quick select buttons

            _searchBox = new TextBox
            {
                Background = new SolidColorBrush(Color.FromRgb(26, 30, 44)),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(55, 62, 85)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 6, 10, 6),
                FontSize = 13
            };
            _searchBox.TextChanged += (s, e) => FilterCards();
            Grid.SetColumn(_searchBox, 0);
            filterGrid.Children.Add(_searchBox);

            _statsText = new TextBlock
            {
                Text = "Поиск игр в системе...",
                FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(20, 0, 0, 0)
            };
            Grid.SetColumn(_statsText, 1);
            filterGrid.Children.Add(_statsText);

            var quickButtonsPanel = new StackPanel { Orientation = Orientation.Horizontal };
            var btnSelectAll = CreateMiniButton("Выбрать все новые", Color.FromRgb(45, 50, 70));
            btnSelectAll.Click += (s, e) => ToggleAllSelection(true);
            quickButtonsPanel.Children.Add(btnSelectAll);

            var btnDeselectAll = CreateMiniButton("Снять выбор", Color.FromRgb(35, 40, 56));
            btnDeselectAll.Margin = new Thickness(8, 0, 0, 0);
            btnDeselectAll.Click += (s, e) => ToggleAllSelection(false);
            quickButtonsPanel.Children.Add(btnDeselectAll);

            Grid.SetColumn(quickButtonsPanel, 2);
            filterGrid.Children.Add(quickButtonsPanel);

            filterBorder.Child = filterGrid;
            Grid.SetRow(filterBorder, 1);
            mainGrid.Children.Add(filterBorder);

            // ==========================================
            // 2. MAIN BODY (Loading or Cards List)
            // ==========================================
            var bodyGrid = new Grid();

            // 2.1 Loading View
            _loadingBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(15, 17, 23)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var loadStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Orientation = Orientation.Vertical };

            var pBar = new ProgressBar
            {
                IsIndeterminate = true,
                Width = 340,
                Height = 8,
                Foreground = new SolidColorBrush(Color.FromRgb(139, 92, 246)),
                Background = new SolidColorBrush(Color.FromRgb(35, 40, 56)),
                BorderThickness = new Thickness(0),
                Margin = new Thickness(0, 0, 0, 16)
            };
            loadStack.Children.Add(pBar);

            var loadText = new TextBlock
            {
                Text = "Сканирование дисков и реестра по базе 12 500+ игр...",
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            loadStack.Children.Add(loadText);

            var loadSubText = new TextBlock
            {
                Text = "Сверяем сохранения Steam, Epic Games, AppData и других игр...",
                FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 0)
            };
            loadStack.Children.Add(loadSubText);

            _loadingBorder.Child = loadStack;
            bodyGrid.Children.Add(_loadingBorder);

            // 2.2 Results List
            _cardsPanel = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(30, 20, 30, 20) };
            _scrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = _cardsPanel,
                Visibility = Visibility.Collapsed
            };
            bodyGrid.Children.Add(_scrollViewer);

            Grid.SetRow(bodyGrid, 2);
            mainGrid.Children.Add(bodyGrid);

            // ==========================================
            // 3. BOTTOM ACTION BAR
            // ==========================================
            var bottomBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(24, 27, 38)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(45, 50, 70)),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(30, 16, 30, 16)
            };

            var bottomGrid = new Grid();
            bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _selectionSummaryText = new TextBlock
            {
                Text = "Выбрано: 0 игр",
                FontSize = 14,
                FontWeight = FontWeights.Medium,
                Foreground = new SolidColorBrush(Color.FromRgb(209, 213, 219)),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_selectionSummaryText, 0);
            bottomGrid.Children.Add(_selectionSummaryText);

            var bottomButtonsPanel = new StackPanel { Orientation = Orientation.Horizontal };

            _btnAddSelected = CreateStyledButton("➕ Добавить выбранные в Savero", Color.FromRgb(35, 41, 58), Color.FromRgb(58, 66, 92), true, 14, new CornerRadius(8));
            _btnAddSelected.IsEnabled = false;
            _btnAddSelected.Click += (s, e) => AddSelectedGamesToSavero();
            bottomButtonsPanel.Children.Add(_btnAddSelected);

            var btnClose = CreateStyledButton("Закрыть", Color.FromRgb(45, 50, 70), Color.FromRgb(65, 75, 100), false, 14, new CornerRadius(8));
            btnClose.Margin = new Thickness(12, 0, 0, 0);
            btnClose.Click += (s, e) => Close();
            bottomButtonsPanel.Children.Add(btnClose);

            Grid.SetColumn(bottomButtonsPanel, 1);
            bottomGrid.Children.Add(bottomButtonsPanel);

            bottomBorder.Child = bottomGrid;
            Grid.SetRow(bottomBorder, 3);
            mainGrid.Children.Add(bottomBorder);

            Content = mainGrid;
        }

        private Button CreateMiniButton(string text, Color bg)
        {
            var btn = CreateStyledButton(text, bg, Color.FromRgb(55, 62, 85), false, 12, new CornerRadius(6));
            btn.Padding = new Thickness(14, 6, 14, 6);
            return btn;
        }

        private Button CreateStyledButton(string text, Color defaultBg, Color borderCol, bool isBold, double fontSize, CornerRadius cornerRadius)
        {
            var btn = new Button
            {
                Content = text,
                Background = new SolidColorBrush(defaultBg),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(borderCol),
                BorderThickness = new Thickness(1),
                FontSize = fontSize,
                FontWeight = isBold ? FontWeights.Bold : FontWeights.SemiBold,
                Padding = new Thickness(22, 10, 22, 10),
                Cursor = Cursors.Hand,
                FocusVisualStyle = null
            };

            var template = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.Name = "btnBorder";
            borderFactory.SetValue(Border.CornerRadiusProperty, cornerRadius);
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));

            var cpFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            cpFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cpFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(cpFactory);

            // Hover Trigger (only when enabled)
            var triggerHover = new MultiTrigger();
            triggerHover.Conditions.Add(new Condition(Button.IsMouseOverProperty, true));
            triggerHover.Conditions.Add(new Condition(Button.IsEnabledProperty, true));
            triggerHover.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(48, 56, 80)), "btnBorder"));
            triggerHover.Setters.Add(new Setter(Border.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(80, 92, 126)), "btnBorder"));
            template.Triggers.Add(triggerHover);

            // Disabled Trigger: Dark styled, never white!
            var triggerDisabled = new Trigger { Property = Button.IsEnabledProperty, Value = false };
            triggerDisabled.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(22, 27, 38)), "btnBorder"));
            triggerDisabled.Setters.Add(new Setter(Border.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(38, 44, 62)), "btnBorder"));
            triggerDisabled.Setters.Add(new Setter(Button.ForegroundProperty, new SolidColorBrush(Color.FromRgb(80, 90, 115))));
            template.Triggers.Add(triggerDisabled);

            template.VisualTree = borderFactory;
            btn.Template = template;
            return btn;
        }

        private async void StartScanAsync()
        {
            _loadingBorder.Visibility = Visibility.Visible;
            _scrollViewer.Visibility = Visibility.Collapsed;

            List<DetectedGame> scanned = null;
            await Task.Run(() =>
            {
                scanned = BackupEngine.ScanGames(_config);
            });

            _detectedGames = scanned ?? new List<DetectedGame>();
            _loadingBorder.Visibility = Visibility.Collapsed;
            _scrollViewer.Visibility = Visibility.Visible;

            RenderCards();
            UpdateStats();
        }

        private void RenderCards()
        {
            _cardsPanel.Children.Clear();
            string filter = (_searchBox.Text ?? "").Trim().ToLower();

            foreach (var game in _detectedGames)
            {
                if (!string.IsNullOrEmpty(filter) && !game.name.ToLower().Contains(filter))
                    continue;

                _cardsPanel.Children.Add(CreateGameCard(game));
            }
        }

        private void FilterCards()
        {
            RenderCards();
        }

        private UIElement CreateGameCard(DetectedGame game)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(24, 27, 38)), // #181B26
                BorderBrush = game.alreadyAdded ?
                    new SolidColorBrush(Color.FromRgb(35, 40, 56)) :
                    new SolidColorBrush(Color.FromRgb(45, 50, 70)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(0, 0, 0, 10),
                Opacity = game.alreadyAdded ? 0.75 : 1.0
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Checkbox
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Info

            // CheckBox
            var chk = new CheckBox
            {
                IsChecked = game.isSelected,
                IsEnabled = !game.alreadyAdded,
                ToolTip = I18n.T("ScannerGameChkDesc"),
                Cursor = System.Windows.Input.Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 16, 0)
            };
            chk.Checked += (s, e) => { game.isSelected = true; UpdateStats(); };
            chk.Unchecked += (s, e) => { game.isSelected = false; UpdateStats(); };
            Grid.SetColumn(chk, 0);
            grid.Children.Add(chk);

            var infoStack = new StackPanel { Orientation = Orientation.Vertical };

            // Title + Badges row
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(new TextBlock
            {
                Text = game.name,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center
            });

            // Size badge
            double mb = game.totalBytes / (1024.0 * 1024.0);
            string sizeStr = mb >= 1.0 ? string.Format("{0:F2} MB", mb) : string.Format("{0:F1} KB", game.totalBytes / 1024.0);
            var sizeBadge = CreateBadge(sizeStr, Color.FromRgb(30, 41, 59), Color.FromRgb(203, 213, 225));
            sizeBadge.Margin = new Thickness(10, 0, 0, 0);
            titleRow.Children.Add(sizeBadge);

            // Files count badge
            var filesBadge = CreateBadge(string.Format("{0} файлов", game.fileCount), Color.FromRgb(30, 41, 59), Color.FromRgb(148, 163, 184));
            filesBadge.Margin = new Thickness(8, 0, 0, 0);
            titleRow.Children.Add(filesBadge);

            // Status badge
            if (game.alreadyAdded)
            {
                var addedBadge = CreateBadge("● Уже в бэкапе", Color.FromRgb(30, 41, 59), Color.FromRgb(148, 163, 184));
                addedBadge.Margin = new Thickness(8, 0, 0, 0);
                titleRow.Children.Add(addedBadge);
            }
            else
            {
                var newBadge = CreateBadge("Новая игра", Color.FromRgb(35, 41, 58), Color.FromRgb(203, 213, 225));
                newBadge.Margin = new Thickness(8, 0, 0, 0);
                titleRow.Children.Add(newBadge);
            }

            infoStack.Children.Add(titleRow);

            // Paths & Registry preview
            var pathsStack = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(0, 8, 0, 0) };
            foreach (var p in game.paths.Take(3))
            {
                pathsStack.Children.Add(new TextBlock
                {
                    Text = "📁 " + p,
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                    Margin = new Thickness(0, 1, 0, 1),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
            }
            if (game.paths.Count > 3)
            {
                pathsStack.Children.Add(new TextBlock
                {
                    Text = string.Format("   ... и ещё папок: {0}", game.paths.Count - 3),
                    FontSize = 11,
                    Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128))
                });
            }

            foreach (var r in game.registryKeys.Take(2))
            {
                pathsStack.Children.Add(new TextBlock
                {
                    Text = "🔑 " + r,
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(234, 179, 8)),
                    Margin = new Thickness(0, 1, 0, 1),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
            }

            infoStack.Children.Add(pathsStack);

            Grid.SetColumn(infoStack, 1);
            grid.Children.Add(infoStack);

            border.Child = grid;
            return border;
        }

        private Border CreateBadge(string text, Color bg, Color fg)
        {
            var b = new Border
            {
                Background = new SolidColorBrush(bg),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(8, 2, 8, 2),
                VerticalAlignment = VerticalAlignment.Center
            };
            b.Child = new TextBlock
            {
                Text = text,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(fg)
            };
            return b;
        }

        private void ToggleAllSelection(bool select)
        {
            foreach (var g in _detectedGames)
            {
                if (!g.alreadyAdded) g.isSelected = select;
            }
            RenderCards();
            UpdateStats();
        }

        private void UpdateStats()
        {
            int totalFound = _detectedGames.Count;
            long totalBytes = _detectedGames.Sum(x => x.totalBytes);
            double totalMb = totalBytes / (1024.0 * 1024.0);

            int selectedCount = _detectedGames.Count(x => x.isSelected && !x.alreadyAdded);
            long selectedBytes = _detectedGames.Where(x => x.isSelected && !x.alreadyAdded).Sum(x => x.totalBytes);
            double selectedMb = selectedBytes / (1024.0 * 1024.0);

            _statsText.Text = string.Format("Найдено игр с сохранениями: {0} ({1:F1} MB) • В бэкапе: {2}",
                totalFound, totalMb, _detectedGames.Count(x => x.alreadyAdded));

            _selectionSummaryText.Text = string.Format("Выбрано для добавления: {0} игр ({1:F1} MB)", selectedCount, selectedMb);
            _btnAddSelected.Content = string.Format("➕ Добавить выбранные в Savero ({0})", selectedCount);
            _btnAddSelected.IsEnabled = selectedCount > 0;
        }

        private void AddSelectedGamesToSavero()
        {
            var toAdd = _detectedGames.Where(x => x.isSelected && !x.alreadyAdded).ToList();
            if (toAdd.Count == 0) return;

            int addedCount = 0;
            foreach (var g in toAdd)
            {
                var item = new BackupItem
                {
                    id = g.id,
                    name = g.name,
                    type = "Game",
                    enabled = true,
                    description = "Автоматически найдено через базу PCGamingWiki",
                    paths = g.paths,
                    registryKeys = g.registryKeys,
                    lastSize = g.totalBytes,
                    lastBackup = "Ожидает бэкапа"
                };

                _config.items.Add(item);
                addedCount++;
            }

            BackupEngine.SaveConfig(_config);

            if (_onGamesAdded != null)
            {
                _onGamesAdded(addedCount);
            }

            Close();
        }
    }
}
