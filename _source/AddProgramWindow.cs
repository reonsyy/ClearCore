using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Button = System.Windows.Controls.Button;
using ComboBox = System.Windows.Controls.ComboBox;
using Cursors = System.Windows.Input.Cursors;
using DragDropEffects = System.Windows.DragDropEffects;
using DragEventArgs = System.Windows.DragEventArgs;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using MessageBox = System.Windows.MessageBox;
using OpenFileDialog = System.Windows.Forms.OpenFileDialog;
using Orientation = System.Windows.Controls.Orientation;
using TextBox = System.Windows.Controls.TextBox;

namespace SaveroApp
{
    public class AddProgramWindow : Window
    {
        private AppConfig _config;
        private TextBox _nameBox;
        private ComboBox _typeCombo;
        private TextBox _pathsBox;
        private TextBox _registryBox;
        private TextBox _descBox;
        private TextBlock _statusTb;
        private Border _statusCard;

        public AddProgramWindow(AppConfig cfg)
        {
            _config = cfg;
            bool isLight = _config != null && _config.theme == "light";

            WindowHelper.ApplyTitleBarTheme(this, !isLight);

            Title = I18n.CurrentLanguage == "en" ? "Add Item • Auto-Detect & Custom" : "Добавить элемент • Автопоиск и свой путь";
            Width = 690;
            Height = 730;
            MinWidth = 550;
            MinHeight = 520;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = isLight ? new SolidColorBrush(Color.FromRgb(241, 245, 249)) : new SolidColorBrush(Color.FromRgb(15, 20, 31));
            Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White;
            FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI, sans-serif");
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);
            AllowDrop = true;

            var rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Content
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Bottom Bar

            // Header Banner
            var headerCard = new Border
            {
                Margin = new Thickness(20, 18, 20, 12),
                CornerRadius = new CornerRadius(14),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(16, 14, 16, 14),
                Background = isLight
                    ? (Brush)new LinearGradientBrush(Color.FromRgb(255, 255, 255), Color.FromRgb(241, 245, 249), 45)
                    : (Brush)new LinearGradientBrush(Color.FromRgb(24, 34, 52), Color.FromRgb(17, 24, 38), 45),
                BorderBrush = isLight
                    ? new SolidColorBrush(Color.FromRgb(226, 232, 240))
                    : new SolidColorBrush(Color.FromRgb(38, 52, 75))
            };

            var hGrid = new Grid();
            hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            hGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Modern Icon Container
            var iconBorder = new Border
            {
                Width = 46,
                Height = 46,
                CornerRadius = new CornerRadius(13),
                Background = new LinearGradientBrush(Color.FromRgb(99, 102, 241), Color.FromRgb(59, 130, 246), 45),
                VerticalAlignment = VerticalAlignment.Center
            };
            var iconTb = new TextBlock
            {
                Text = "🚀",
                FontSize = 22,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            iconBorder.Child = iconTb;
            Grid.SetColumn(iconBorder, 0);
            hGrid.Children.Add(iconBorder);

            var titleStack = new StackPanel
            {
                Margin = new Thickness(14, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            var titleTb = new TextBlock
            {
                Text = I18n.CurrentLanguage == "en" ? "Add Program, Game, or Custom Path" : "Добавить программу, игру или свой путь",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : new SolidColorBrush(Color.FromRgb(248, 250, 252))
            };
            titleStack.Children.Add(titleTb);

            var subTb = new TextBlock
            {
                Text = I18n.CurrentLanguage == "en"
                    ? "Drag & drop a shortcut (.lnk) or .exe for auto-detection, or specify any folder, file, or registry key manually below"
                    : "Перетащите ярлык (.lnk) или .exe для автопоиска — либо просто заполните нужные пути и ветки реестра вручную ниже",
                FontSize = 12,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(100, 116, 139)) : new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                Margin = new Thickness(0, 3, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            titleStack.Children.Add(subTb);
            Grid.SetColumn(titleStack, 1);
            hGrid.Children.Add(titleStack);
            headerCard.Child = hGrid;
            Grid.SetRow(headerCard, 0);
            rootGrid.Children.Add(headerCard);

            // Scrollable Content
            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(20, 0, 20, 10)
            };
            var formStack = new StackPanel();

            // Big Interactive DropZone
            var dropZone = new Border
            {
                Background = isLight ? new SolidColorBrush(Color.FromRgb(240, 244, 255)) : new SolidColorBrush(Color.FromRgb(22, 30, 47)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(99, 102, 241)),
                BorderThickness = new Thickness(1.8),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(20, 18, 20, 18),
                Margin = new Thickness(0, 0, 0, 14),
                AllowDrop = true,
                Cursor = Cursors.Hand
            };
            var dropStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            var dropIcon = new TextBlock
            {
                Text = "⚡",
                FontSize = 26,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 4)
            };
            dropStack.Children.Add(dropIcon);

            var dropLabel = new TextBlock
            {
                Text = I18n.CurrentLanguage == "en" ? "Drag & Drop shortcut (.lnk) or .exe here" : "Перетащите ярлык программы (.lnk) или .exe файл сюда",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            dropStack.Children.Add(dropLabel);

            var btnSelectFile = new Button
            {
                Content = I18n.CurrentLanguage == "en" ? "📁 Select file (.lnk / .exe)..." : "📁 Выбрать ярлык (.lnk) или .exe файл...",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                Background = new SolidColorBrush(Color.FromRgb(99, 102, 241)),
                Padding = new Thickness(16, 7, 16, 7),
                Margin = new Thickness(0, 10, 0, 0),
                Cursor = Cursors.Hand,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var btnSelectTemplate = new ControlTemplate(typeof(Button));
            var bFact = new FrameworkElementFactory(typeof(Border));
            bFact.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            bFact.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bFact.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            var cpFact = new FrameworkElementFactory(typeof(ContentPresenter));
            cpFact.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cpFact.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bFact.AppendChild(cpFact);
            btnSelectTemplate.VisualTree = bFact;
            btnSelectFile.Template = btnSelectTemplate;
            dropStack.Children.Add(btnSelectFile);

            dropZone.Child = dropStack;
            formStack.Children.Add(dropZone);

            // Status Card
            _statusCard = new Border
            {
                Background = isLight ? new SolidColorBrush(Color.FromArgb(30, 16, 185, 129)) : new SolidColorBrush(Color.FromArgb(40, 16, 185, 129)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(100, 16, 185, 129)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 14),
                Visibility = Visibility.Collapsed
            };
            _statusTb = new TextBlock
            {
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(5, 150, 105)) : new SolidColorBrush(Color.FromRgb(52, 211, 153)),
                TextWrapping = TextWrapping.Wrap
            };
            _statusCard.Child = _statusTb;
            formStack.Children.Add(_statusCard);

            // Form inputs
            formStack.Children.Add(CreateFormLabel(I18n.CurrentLanguage == "en" ? "Name (program or game):" : "Название программы или игры:", isLight));
            _nameBox = CreateDarkTextBox(isLight);
            formStack.Children.Add(_nameBox);

            formStack.Children.Add(CreateFormLabel(I18n.CurrentLanguage == "en" ? "Category:" : "Тип элемента:", isLight));
            _typeCombo = new ComboBox
            {
                FontSize = 13.5,
                Margin = new Thickness(0, 0, 0, 10),
                Padding = new Thickness(8, 6, 8, 6),
                Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(22, 31, 46)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White
            };
            _typeCombo.Items.Add(I18n.CurrentLanguage == "en" ? "💻 App (Program)" : "💻 Программа (App)");
            _typeCombo.Items.Add(I18n.CurrentLanguage == "en" ? "🎮 Game" : "🎮 Игра (Game)");
            _typeCombo.SelectedIndex = 0;
            formStack.Children.Add(_typeCombo);

            formStack.Children.Add(CreateFormLabel(I18n.CurrentLanguage == "en" ? "Description (optional):" : "Описание (необязательно):", isLight));
            _descBox = CreateDarkTextBox(isLight);
            formStack.Children.Add(_descBox);

            var pathsHeaderDock = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            var lblPaths = CreateFormLabel(I18n.CurrentLanguage == "en" ? "📁 Save / data folders (one path per line):" : "📁 Пути к сохранениям или папкам данных (каждый путь с новой строки):", isLight);
            pathsHeaderDock.Children.Add(lblPaths);
            formStack.Children.Add(pathsHeaderDock);

            _pathsBox = CreateDarkTextBox(isLight);
            _pathsBox.Height = 90;
            _pathsBox.TextWrapping = TextWrapping.Wrap;
            _pathsBox.AcceptsReturn = true;
            _pathsBox.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            formStack.Children.Add(_pathsBox);

            // Buttons: Add folder, Add file
            var pathBtns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 10) };
            var btnAddFolder = CreateSecondaryButton(I18n.CurrentLanguage == "en" ? "📁 Select folder..." : "📁 Выбрать папку...", isLight);
            btnAddFolder.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog())
                {
                    if (fbd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        string current = _pathsBox.Text.Trim();
                        _pathsBox.Text = string.IsNullOrEmpty(current) ? fbd.SelectedPath : current + Environment.NewLine + fbd.SelectedPath;
                    }
                }
            };
            pathBtns.Children.Add(btnAddFolder);

            var btnAddFile = CreateSecondaryButton(I18n.CurrentLanguage == "en" ? "📄 Select file..." : "📄 Выбрать файл...", isLight);
            btnAddFile.Margin = new Thickness(8, 0, 0, 0);
            btnAddFile.Click += (s, e) =>
            {
                using (var ofd = new OpenFileDialog())
                {
                    ofd.Filter = "Все файлы (*.*)|*.*";
                    if (ofd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        string current = _pathsBox.Text.Trim();
                        _pathsBox.Text = string.IsNullOrEmpty(current) ? ofd.FileName : current + Environment.NewLine + ofd.FileName;
                    }
                }
            };
            pathBtns.Children.Add(btnAddFile);
            formStack.Children.Add(pathBtns);

            formStack.Children.Add(CreateFormLabel(I18n.CurrentLanguage == "en" ? "🔑 Registry keys (optional, e.g. HKEY_CURRENT_USER\\Software\\...):" : "🔑 Ветки реестра (необязательно, например HKEY_CURRENT_USER\\Software\\...):", isLight));
            _registryBox = CreateDarkTextBox(isLight);
            _registryBox.Height = 65;
            _registryBox.TextWrapping = TextWrapping.Wrap;
            _registryBox.AcceptsReturn = true;
            _registryBox.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            formStack.Children.Add(_registryBox);

            scroll.Content = formStack;
            Grid.SetRow(scroll, 1);
            rootGrid.Children.Add(scroll);

            // Bottom Bar
            var bottomBar = new Border
            {
                Padding = new Thickness(20, 12, 20, 14),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Background = isLight ? new SolidColorBrush(Color.FromRgb(241, 245, 249)) : new SolidColorBrush(Color.FromRgb(17, 24, 38)),
                BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(30, 41, 59))
            };
            var bDock = new DockPanel();

            var btnAdd = new Button
            {
                Content = I18n.CurrentLanguage == "en" ? "💾 Add to Backup List" : "💾 Добавить в бэкап",
                Width = 230,
                Height = 36,
                Cursor = Cursors.Hand,
                IsDefault = true,
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                FontSize = 13.0
            };
            var addTemplate = new ControlTemplate(typeof(Button));
            var addBorderFactory = new FrameworkElementFactory(typeof(Border));
            addBorderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            addBorderFactory.SetValue(Border.BackgroundProperty, new LinearGradientBrush(Color.FromRgb(2, 132, 199), Color.FromRgb(37, 99, 235), 45));
            var addCp = new FrameworkElementFactory(typeof(ContentPresenter));
            addCp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            addCp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            addBorderFactory.AppendChild(addCp);
            addTemplate.VisualTree = addBorderFactory;
            btnAdd.Template = addTemplate;

            btnAdd.Click += (s, e) => SaveProgramAndClose();
            DockPanel.SetDock(btnAdd, Dock.Right);
            bDock.Children.Add(btnAdd);

            var btnCancel = new Button
            {
                Content = I18n.CurrentLanguage == "en" ? "Cancel" : "Отмена",
                Width = 100,
                Height = 36,
                Cursor = Cursors.Hand,
                IsCancel = true,
                Background = Brushes.Transparent,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(100, 116, 139)) : new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                Margin = new Thickness(0, 0, 12, 0)
            };
            DockPanel.SetDock(btnCancel, Dock.Right);
            bDock.Children.Add(btnCancel);
            bottomBar.Child = bDock;
            Grid.SetRow(bottomBar, 2);
            rootGrid.Children.Add(bottomBar);

            Content = rootGrid;

            // Detection logic
            Action<string> runDetect = (filePath) =>
            {
                try
                {
                    var res = BackupEngine.DetectProgramData(filePath);
                    if (res != null)
                    {
                        if (!string.IsNullOrEmpty(res.SuggestedName)) _nameBox.Text = res.SuggestedName;
                        if (res.SuggestedType == "Game") _typeCombo.SelectedIndex = 1;
                        else _typeCombo.SelectedIndex = 0;
                        if (!string.IsNullOrEmpty(res.SuggestedDescription)) _descBox.Text = res.SuggestedDescription;
                        if (res.Paths != null && res.Paths.Count > 0)
                        {
                            _pathsBox.Text = string.Join(Environment.NewLine, res.Paths);
                        }
                        if (res.RegistryKeys != null && res.RegistryKeys.Count > 0)
                        {
                            _registryBox.Text = string.Join(Environment.NewLine, res.RegistryKeys);
                        }

                        _statusTb.Text = res.StatusMessage;
                        _statusCard.Visibility = Visibility.Visible;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка автопоиска: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };

            btnSelectFile.Click += (s, e) =>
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

            dropZone.MouseLeftButtonDown += (s, e) =>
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

            Action<DragEventArgs> handleDrop = (e) =>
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

            dropZone.Drop += (s, e) => handleDrop(e);
            dropZone.DragOver += (s, e) =>
            {
                e.Effects = e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
            };

            this.Drop += (s, e) => handleDrop(e);
            this.DragOver += (s, e) =>
            {
                e.Effects = e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
            };
        }

        private void SaveProgramAndClose()
        {
            string name = _nameBox.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show(I18n.CurrentLanguage == "en" ? "Please enter a name!" : "Пожалуйста, укажите название!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var paths = _pathsBox.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .Where(p => !string.IsNullOrEmpty(p))
                .ToList();

            var regKeys = _registryBox.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(r => r.Trim())
                .Where(r => !string.IsNullOrEmpty(r))
                .ToList();

            if (paths.Count == 0 && regKeys.Count == 0)
            {
                MessageBox.Show(I18n.CurrentLanguage == "en" ? "Please specify at least one data path or registry key!" : "Укажите хотя бы один путь к сохранениям/конфигам или ветку реестра!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var item = new BackupItem
            {
                id = BackupEngine.SanitizeFileName(name).ToLower().Replace(' ', '_'),
                name = name,
                type = _typeCombo.SelectedIndex == 1 ? "Game" : "App",
                description = _descBox.Text.Trim(),
                paths = paths,
                registryKeys = regKeys,
                enabled = true,
                lastBackup = I18n.CurrentLanguage == "en" ? "Pending backup" : "Ожидает бэкапа",
                lastSize = 0
            };

            var existing = _config.items.FirstOrDefault(x => x.name.Equals(item.name, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                var res = MessageBox.Show(
                    I18n.CurrentLanguage == "en" ? "Program already exists in backup list. Overwrite?" : "Программа с таким именем уже есть в списке бэкапа. Перезаписать?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (res != MessageBoxResult.Yes) return;
                _config.items.Remove(existing);
            }

            _config.items.Add(item);
            BackupEngine.SaveConfig(_config);
            DialogResult = true;
            Close();
        }

        private static TextBlock CreateFormLabel(string text, bool isLight)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                Margin = new Thickness(0, 4, 0, 4)
            };
        }

        private static TextBox CreateDarkTextBox(bool isLight)
        {
            return new TextBox
            {
                Background = isLight ? new SolidColorBrush(Color.FromRgb(248, 250, 252)) : new SolidColorBrush(Color.FromRgb(22, 31, 46)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(15, 23, 42)) : Brushes.White,
                BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(203, 213, 225)) : new SolidColorBrush(Color.FromRgb(45, 62, 83)),
                FontSize = 13.5,
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, 10)
            };
        }

        private static Button CreateSecondaryButton(string text, bool isLight)
        {
            var btn = new Button
            {
                Content = text,
                FontSize = 12.0,
                Padding = new Thickness(12, 6, 12, 6),
                Background = isLight ? new SolidColorBrush(Color.FromRgb(226, 232, 240)) : new SolidColorBrush(Color.FromRgb(30, 41, 59)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(30, 41, 59)) : new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                Cursor = Cursors.Hand
            };
            var t = new ControlTemplate(typeof(Button));
            var b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            b.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            b.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            var cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(cp);
            t.VisualTree = b;
            btn.Template = t;
            return btn;
        }
    }
}
