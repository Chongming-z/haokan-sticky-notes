using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using WpfBrush = System.Windows.Media.Brush;
using WpfBrushConverter = System.Windows.Media.BrushConverter;
using WpfButton = System.Windows.Controls.Button;
using WpfCheckBox = System.Windows.Controls.CheckBox;
using WpfColor = System.Windows.Media.Color;
using WpfColorConverter = System.Windows.Media.ColorConverter;
using WpfPolygon = System.Windows.Shapes.Polygon;
using WpfSolidColorBrush = System.Windows.Media.SolidColorBrush;
using WpfTextBox = System.Windows.Controls.TextBox;

namespace HaokanStickyNotes;

public partial class MainWindow : Window
{
    private readonly StickyNoteStore store;
    private readonly DispatcherTimer saveTimer;
    private bool isLoading;
    private bool isHistoryExpanded;
    private ThemePalette theme = ThemePalette.From("#F6E7A8", "#4A3B18");

    public StickyNote Note { get; }

    public MainWindow(StickyNoteStore store, StickyNote note)
    {
        this.store = store;
        Note = note;
        StartupLog.Write($"MainWindow constructing. Note={Note.Id}.");
        InitializeComponent();
        StartupLog.Write($"MainWindow XAML loaded. Note={Note.Id}.");

        saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        saveTimer.Tick += (_, _) =>
        {
            saveTimer.Stop();
            SaveDraft();
        };

        LoadNote();
        StartupLog.Write($"MainWindow note loaded. Note={Note.Id}.");
    }

    private void LoadNote()
    {
        isLoading = true;
        Left = Note.X;
        Top = Note.Y;
        Width = Note.Width;
        Height = Note.Height;
        Topmost = Note.IsTopmost;
        ApplyCategory(store.GetCategory(Note.CategoryId));
        RenderCategoryTabs();
        RenderItems();
        UpdatePinButton();
        isLoading = false;
    }

    private void RenderCategoryTabs()
    {
        TabPanel.Children.Clear();

        foreach (var category in store.Categories)
        {
            var tabShape = new WpfPolygon
            {
                Points = new System.Windows.Media.PointCollection([
                    new System.Windows.Point(2, 0),
                    new System.Windows.Point(46, 0),
                    new System.Windows.Point(46, 29),
                    new System.Windows.Point(34, 36),
                    new System.Windows.Point(2, 36)
                ]),
                Fill = GetBrush(category.Color),
                Stroke = new WpfSolidColorBrush(WpfColor.FromArgb(64, 70, 90, 110)),
                StrokeThickness = 0.5,
                Opacity = category.Id == Note.CategoryId ? 1 : 0.82
            };

            var tab = new Grid
            {
                Width = 48,
                Height = 36,
                Margin = new Thickness(0, 0, 0, 10),
                Cursor = System.Windows.Input.Cursors.Hand,
                Tag = category
            };
            tab.Children.Add(tabShape);

            tab.MouseLeftButtonUp += (_, _) =>
            {
                Note.CategoryId = category.Id;
                ApplyCategory(category);
                RenderCategoryTabs();
                RenderItems();
                SaveDraft();
            };
            tab.MouseRightButtonUp += (_, args) =>
            {
                args.Handled = true;
                OpenCategoryMenu(category, tab);
            };

            tab.Opacity = category.Id == Note.CategoryId ? 1 : 0.72;
            TabPanel.Children.Add(tab);
        }

        var addShape = new WpfPolygon
        {
            Points = new System.Windows.Media.PointCollection([
                new System.Windows.Point(2, 0),
                new System.Windows.Point(46, 0),
                new System.Windows.Point(46, 29),
                new System.Windows.Point(34, 36),
                new System.Windows.Point(2, 36)
            ]),
            Fill = GetBrush("#BCBEC4")
        };
        var addTab = new Grid
        {
            Width = 48,
            Height = 36,
            Margin = new Thickness(0, 0, 0, 10),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        addTab.Children.Add(addShape);
        addTab.Children.Add(new TextBlock
            {
                Text = "+",
                Foreground = GetBrush("#FFFFFF"),
                FontSize = 19,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
        addTab.MouseLeftButtonUp += (_, _) => AddCategory();
        TabPanel.Children.Add(addTab);
    }

    private void RenderItems()
    {
        ItemsPanel.Children.Clear();

        if (Note.HistoryItems.Count > 0)
        {
            ItemsPanel.Children.Add(CreateHistorySection());
        }

        foreach (var item in Note.Items)
        {
            ItemsPanel.Children.Add(CreateItemRow(item, isHistory: false));
        }
    }

    private FrameworkElement CreateHistorySection()
    {
        var section = new Border
        {
            Margin = new Thickness(6, 6, 6, 4),
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(6),
            Background = GetBrush(theme.HistoryBackground),
            BorderBrush = GetBrush(theme.HistoryBorder),
            BorderThickness = new Thickness(1),
            Opacity = 0.92
        };

        var stack = new StackPanel();
        var header = new Grid
        {
            Height = 26,
            Margin = new Thickness(8, 0, 8, 0),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        header.Children.Add(new TextBlock
        {
            Text = "已完成",
            Foreground = GetBrush(theme.QuietText),
            FontSize = 12,
            FontWeight = FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center
        });

        var count = new TextBlock
        {
            Text = $"{Note.HistoryItems.Count} 条",
            Foreground = GetBrush(theme.MutedText),
            FontSize = 10,
            VerticalAlignment = VerticalAlignment.Center
        };
        count.Margin = new Thickness(0, 0, 7, 0);
        Grid.SetColumn(count, 1);
        header.Children.Add(count);

        var chevron = new TextBlock
        {
            Text = isHistoryExpanded ? "⌃" : "⌄",
            Foreground = GetBrush(theme.MutedText),
            FontSize = 11,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(chevron, 2);
        header.Children.Add(chevron);
        header.MouseLeftButtonUp += (_, args) =>
        {
            isHistoryExpanded = !isHistoryExpanded;
            args.Handled = true;
            RenderItems();
        };
        stack.Children.Add(header);

        if (isHistoryExpanded)
        {
            foreach (var item in Note.HistoryItems)
            {
                stack.Children.Add(CreateItemRow(item, isHistory: true));
            }
        }

        section.Child = stack;
        return section;
    }

    private FrameworkElement CreateItemRow(StickyTodoItem item, bool isHistory)
    {
        var row = new Border
        {
            MinHeight = isHistory ? 48 : 58,
            Padding = new Thickness(6, isHistory ? 3 : 4, 6, isHistory ? 3 : 4),
            BorderThickness = new Thickness(0, 0, 0, 1),
            BorderBrush = GetBrush(isHistory ? theme.HistoryBorder : theme.Divider),
            Background = GetBrush(isHistory ? theme.HistoryBackground : theme.PageBackground),
            Tag = item,
            ContextMenu = CreateItemMenu(item, isHistory)
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(58) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var check = new TextBlock
        {
            Text = "○",
            FontSize = 16,
            Foreground = GetBrush(isHistory ? theme.MutedText : theme.QuietText),
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 0),
            Cursor = System.Windows.Input.Cursors.Hand,
            ToolTip = "标记完成"
        };
        check.MouseLeftButtonUp += (_, _) =>
        {
            if (isHistory)
            {
                RestoreHistoryItem(item);
            }
            else
            {
                CompleteItem(item);
            }
        };
        Grid.SetRowSpan(check, 2);
        grid.Children.Add(check);

        var meta = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            Opacity = isHistory ? 0.34 : 0.54
        };
        Grid.SetColumn(meta, 1);
        grid.Children.Add(meta);

        var date = new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(item.ScheduleText) ? item.UpdatedAt.ToString("yyyy-MM-dd HH:mm") : item.ScheduleText,
            FontSize = 12,
            FontWeight = FontWeights.Normal,
            Foreground = GetBrush(isHistory ? theme.MutedText : theme.QuietText)
        };
        meta.Children.Add(date);

        var rightDeck = new Grid
        {
            Margin = new Thickness(5, 0, 0, 0)
        };
        Grid.SetColumn(rightDeck, 2);
        Grid.SetRowSpan(rightDeck, 2);
        grid.Children.Add(rightDeck);

        var hoverButtons = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Opacity = 0,
            IsHitTestVisible = false
        };
        if (isHistory)
        {
            hoverButtons.Children.Add(CreateHoverButton("↺", "取消完成", () => RestoreHistoryItem(item), "#E8F6FF"));
            hoverButtons.Children.Add(CreateHoverButton("×", "删除", () => DeleteItem(item), "#FFF0F3"));
        }
        else
        {
            hoverButtons.Children.Add(CreateHoverButton("✓", "已完成", () => CompleteItem(item), "#EAF9F0"));
            hoverButtons.Children.Add(CreateHoverButton("×", "删除", () => DeleteItem(item), "#FFF0F3"));
        }
        rightDeck.Children.Add(hoverButtons);

        row.MouseEnter += (_, _) =>
        {
            row.Background = GetBrush(isHistory ? theme.HistoryHover : theme.RowHover);
            row.BorderBrush = GetBrush(theme.StrongBorder);
            hoverButtons.IsHitTestVisible = true;
            Fade(hoverButtons, 0.88);
        };
        row.MouseLeave += (_, _) =>
        {
            row.Background = GetBrush(isHistory ? theme.HistoryBackground : theme.PageBackground);
            row.BorderBrush = GetBrush(isHistory ? theme.HistoryBorder : theme.Divider);
            Fade(hoverButtons, 0);
            hoverButtons.IsHitTestVisible = false;
        };

        var text = new WpfTextBox
        {
            Text = item.Text,
            BorderThickness = new Thickness(0),
            Background = GetBrush("#00FFFFFF"),
            Foreground = isHistory ? GetBrush(theme.MutedText) : GetBrush(theme.BodyText),
            FontSize = isHistory ? 12 : 13.5,
            FontWeight = FontWeights.Normal,
            Margin = new Thickness(0, 4, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            ContextMenu = CreateItemMenu(item, isHistory),
            Opacity = isHistory ? 0.58 : 1
        };
        if (isHistory)
        {
            text.TextDecorations = TextDecorations.Strikethrough;
            ApplyStrikethrough(meta);
        }

        text.TextChanged += (_, _) =>
        {
            if (isLoading)
            {
                return;
            }

            item.Text = text.Text;
            item.UpdatedAt = DateTime.Now;
            ScheduleSave();
        };
        text.MouseDoubleClick += (_, _) => text.Focus();
        text.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter)
            {
                if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
                {
                    return;
                }

                AddItemAfter(item);
                args.Handled = true;
            }
            else if (args.Key == Key.Tab)
            {
                SwitchToNextCategory(item);
                args.Handled = true;
            }
        };
        Grid.SetColumn(text, 1);
        Grid.SetRow(text, 1);
        grid.Children.Add(text);

        row.Child = grid;
        return row;
    }

    private Border CreateHoverButton(string text, string tooltip, Action action, string background)
    {
        var glyph = new TextBlock
        {
            Text = text,
            Foreground = GetBrush(theme.QuietText),
            FontSize = 10.5,
            FontWeight = FontWeights.Normal,
            Opacity = 0.72,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var button = new Border
        {
            Width = 16,
            Height = 16,
            Margin = new Thickness(2, 0, 0, 0),
            CornerRadius = new CornerRadius(8),
            Background = GetBrush("#00FFFFFF"),
            BorderThickness = new Thickness(0),
            Cursor = System.Windows.Input.Cursors.Hand,
            ToolTip = tooltip,
            Child = glyph
        };

        button.MouseEnter += (_, _) => glyph.Opacity = 1;
        button.MouseLeave += (_, _) => glyph.Opacity = 0.72;

        button.MouseLeftButtonUp += (_, args) =>
        {
            action();
            args.Handled = true;
        };

        return button;
    }

    private static void ApplyStrikethrough(System.Windows.Controls.Panel panel)
    {
        foreach (var child in panel.Children.OfType<TextBlock>())
        {
            child.TextDecorations = TextDecorations.Strikethrough;
        }
    }

    private ContextMenu CreateItemMenu(StickyTodoItem item, bool isHistory)
    {
        var menu = new ContextMenu();
        if (isHistory)
        {
            AddMenuItem(menu, "恢复到当前提醒", () => RestoreHistoryItem(item));
            AddMenuItem(menu, "删除", () => DeleteItem(item));
        }
        else
        {
            AddMenuItem(menu, "新增一个提醒", () => AddItemAfter(item));
            AddMenuItem(menu, "编辑（双击）", () => FocusItem(item));
            AddMenuItem(menu, "标记完成（划线并进入历史）", () => CompleteItem(item));
            AddMenuItem(menu, "删除", () => DeleteItem(item));
            AddMenuItem(menu, "置顶（排在最前）", () => MoveItemToTop(item));
            AddMenuItem(menu, "快速排序", SortItems);
        }
        return menu;
    }

    private ContextMenu CreateEmptyMenu()
    {
        var menu = new ContextMenu();
        AddMenuItem(menu, "新增一个提醒", () => AddItemAfter(null));
        AddMenuItem(menu, "快速排序", SortItems);
        return menu;
    }

    private static void AddMenuItem(ContextMenu menu, string text, Action action)
    {
        var item = new MenuItem { Header = text };
        item.Click += (_, _) => action();
        menu.Items.Add(item);
    }

    private void AddItemAfter(StickyTodoItem? after)
    {
        var item = new StickyTodoItem { Text = "" };
        if (after is null)
        {
            Note.Items.Add(item);
        }
        else
        {
            var index = Note.Items.IndexOf(after);
            Note.Items.Insert(index < 0 ? Note.Items.Count : index + 1, item);
        }

        RenderItems();
        SaveDraft();
        Dispatcher.BeginInvoke(new Action(() => FocusItem(item)));
    }

    private void DeleteItem(StickyTodoItem item)
    {
        if (Note.HistoryItems.Remove(item))
        {
            RenderItems();
            SaveDraft();
            return;
        }

        Note.Items.Remove(item);

        RenderItems();
        SaveDraft();
    }

    private void CompleteItem(StickyTodoItem item)
    {
        if (!Note.Items.Remove(item))
        {
            return;
        }

        item.IsCompleted = true;
        item.UpdatedAt = DateTime.Now;
        Note.HistoryItems.Insert(0, item);
        RenderItems();
        SaveDraft();
    }

    private void RestoreHistoryItem(StickyTodoItem item)
    {
        if (!Note.HistoryItems.Remove(item))
        {
            return;
        }

        item.IsCompleted = false;
        item.UpdatedAt = DateTime.Now;
        Note.Items.Insert(0, item);
        RenderItems();
        SaveDraft();
    }

    private void MoveItemToTop(StickyTodoItem item)
    {
        if (!Note.Items.Remove(item))
        {
            return;
        }

        Note.Items.Insert(0, item);
        RenderItems();
        SaveDraft();
    }

    private void SortItems()
    {
        Note.Items = Note.Items
            .OrderBy(item => item.IsCompleted)
            .ThenByDescending(item => item.UpdatedAt)
            .ToList();
        RenderItems();
        SaveDraft();
    }

    private void FocusItem(StickyTodoItem item)
    {
        foreach (var row in ItemsPanel.Children.OfType<Border>())
        {
            if (row.Tag is not StickyTodoItem rowItem || rowItem.Id != item.Id)
            {
                continue;
            }

            var textBox = FindVisualChild<WpfTextBox>(row);
            textBox?.Focus();
            textBox?.SelectAll();
            break;
        }
    }

    private void SwitchToNextCategory(StickyTodoItem currentItem)
    {
        if (store.Categories.Count <= 1)
        {
            return;
        }

        var currentIndex = store.Categories
            .Select((category, index) => new { category, index })
            .FirstOrDefault(entry => entry.category.Id == Note.CategoryId)
            ?.index ?? 0;
        var nextCategory = store.Categories[(currentIndex + 1) % store.Categories.Count];

        Note.CategoryId = nextCategory.Id;
        ApplyCategory(nextCategory);
        RenderCategoryTabs();
        RenderItems();
        SaveDraft();
        Dispatcher.BeginInvoke(new Action(() => FocusItem(currentItem)));
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is T match)
            {
                return match;
            }

            var nested = FindVisualChild<T>(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private static T? FindVisualParent<T>(DependencyObject child) where T : DependencyObject
    {
        var current = child;
        while (current is not null)
        {
            if (current is T match)
            {
                return match;
            }

            current = System.Windows.Media.VisualTreeHelper.GetParent(current);
        }

        return null;
    }

    private void OnAddItemClick(object sender, RoutedEventArgs e)
    {
        AddItemAfter(null);
    }

    private void OnItemsAreaRightClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is FrameworkElement element && FindTaggedItem(element) is not null)
        {
            return;
        }

        var menu = CreateEmptyMenu();
        menu.PlacementTarget = ItemsScroll;
        menu.IsOpen = true;
        e.Handled = true;
    }

    private static StickyTodoItem? FindTaggedItem(DependencyObject? element)
    {
        while (element is not null)
        {
            if (element is FrameworkElement frameworkElement && frameworkElement.Tag is StickyTodoItem item)
            {
                return item;
            }

            element = System.Windows.Media.VisualTreeHelper.GetParent(element);
        }

        return null;
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (isLoading)
        {
            return;
        }

        ScheduleSave();
    }

    private void OnAddCategoryClick(object sender, RoutedEventArgs e)
    {
        AddCategory();
    }

    private void AddCategory()
    {
        var dialog = new CategoryDialog { Owner = this };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var category = store.AddCategory(dialog.CategoryName, dialog.CategoryColor);
        Note.CategoryId = category.Id;
        ApplyCategory(category);
        RenderCategoryTabs();
        SaveDraft();
    }

    private void EditCategory(StickyCategory category)
    {
        var dialog = new CategoryDialog("编辑标签", category.Name, category.Color) { Owner = this };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        store.UpdateCategory(category, dialog.CategoryName, dialog.CategoryColor);
        if (Note.CategoryId == category.Id)
        {
            ApplyCategory(category);
            RenderItems();
        }
        RenderCategoryTabs();
        SaveDraft();
    }

    private void OpenCategoryMenu(StickyCategory category, UIElement target)
    {
        var menu = new ContextMenu();
        AddMenuItem(menu, "编辑标签", () => EditCategory(category));
        AddMenuItem(menu, "新增标签", AddCategory);
        AddMenuItem(menu, "删除标签", () => DeleteCategory(category));
        menu.PlacementTarget = target;
        menu.IsOpen = true;
    }

    private void DeleteCategory(StickyCategory category)
    {
        if (store.Categories.Count <= 1)
        {
            System.Windows.MessageBox.Show("至少需要保留一个标签。", "好看便签");
            return;
        }

        var result = System.Windows.MessageBox.Show($"删除标签“{category.Name}”？", "好看便签", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        var wasCurrent = Note.CategoryId == category.Id;
        if (!store.DeleteCategory(category))
        {
            return;
        }

        if (wasCurrent)
        {
            Note.CategoryId = store.Categories.First().Id;
            ApplyCategory(store.GetCategory(Note.CategoryId));
            RenderItems();
        }

        RenderCategoryTabs();
        SaveDraft();
    }

    private void OnPinClick(object sender, RoutedEventArgs e)
    {
        Topmost = !Topmost;
        Note.IsTopmost = Topmost;
        UpdatePinButton();
        store.Save();
    }

    private void OnHeaderMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left ||
            e.OriginalSource is DependencyObject source && FindVisualParent<WpfButton>(source) is not null)
        {
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // DragMove can throw if the mouse is released between events.
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        if (System.Windows.Application.Current is App app)
        {
            app.EnsureTray();
        }

        Note.IsHidden = true;
        SaveDraft();
        Hide();
    }

    private void OnMenuClick(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu();
        AddMenuItem(menu, "新增一个提醒", () => AddItemAfter(null));
        AddMenuItem(menu, "新增分类", AddCategory);
        AddMenuItem(menu, Topmost ? "取消置顶" : "置顶", () =>
        {
            Topmost = !Topmost;
            Note.IsTopmost = Topmost;
            UpdatePinButton();
            SaveDraft();
        });
        AddMenuItem(menu, "隐藏", () =>
        {
            if (System.Windows.Application.Current is App app)
            {
                app.EnsureTray();
            }

            Note.IsHidden = true;
            SaveDraft();
            Hide();
        });
        AddMenuItem(menu, "退出", () => System.Windows.Application.Current.Shutdown());
        menu.PlacementTarget = sender as UIElement;
        menu.IsOpen = true;
    }

    private void OnExitClick(object sender, RoutedEventArgs e)
    {
        System.Windows.Application.Current.Shutdown();
    }

    protected override void OnLocationChanged(EventArgs e)
    {
        base.OnLocationChanged(e);
        SaveBounds();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        SaveBounds();
    }

    private void ScheduleSave()
    {
        saveTimer.Stop();
        saveTimer.Start();
    }

    private void SaveDraft()
    {
        Note.Title = store.GetCategory(Note.CategoryId).Name;
        Note.UpdatedAt = DateTime.Now;
        SaveBounds();
        store.Save();
    }

    private void SaveBounds()
    {
        if (!IsLoaded)
        {
            return;
        }

        Note.X = Left;
        Note.Y = Top;
        Note.Width = Width;
        Note.Height = Height;
    }

    private void ApplyCategory(StickyCategory category)
    {
        theme = ThemePalette.From(category.Color, category.TextColor);
        TitleBox.Text = category.Name;
        Shell.Background = GetBrush(theme.PageBackground);
        ItemsScroll.Background = GetBrush(theme.PageBackground);
        FooterBar.Background = GetBrush(theme.PageBackground);
        HeaderBar.Background = GetBrush(theme.HeaderBackground);
        Shell.BorderBrush = GetBrush(theme.Border);
        TitleBox.Foreground = GetBrush(theme.QuietText);
        ResizeLineA.Stroke = GetBrush(theme.StrongBorder);
        ResizeLineB.Stroke = GetBrush(theme.StrongBorder);
        ResizeLineC.Stroke = GetBrush(theme.StrongBorder);
        foreach (var line in new[] { PaperLineA, PaperLineB, PaperLineC, PaperLineD, PaperLineE, PaperLineF, PaperLineG, PaperLineH })
        {
            line.Stroke = GetBrush(theme.Divider);
        }
    }

    private void UpdatePinButton()
    {
        PinButton.Opacity = Topmost ? 1 : 0.42;
        PinButton.FontWeight = Topmost ? FontWeights.Black : FontWeights.SemiBold;
    }

    private static void Fade(UIElement element, double opacity)
    {
        var animation = new System.Windows.Media.Animation.DoubleAnimation
        {
            To = opacity,
            Duration = TimeSpan.FromMilliseconds(120),
            EasingFunction = new System.Windows.Media.Animation.QuadraticEase
            {
                EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut
            }
        };
        element.BeginAnimation(OpacityProperty, animation);
    }

    private static WpfBrush GetBrush(string color)
    {
        return (WpfBrush)new WpfBrushConverter().ConvertFromString(color)!;
    }

    private sealed record ThemePalette(
        string PageBackground,
        string HeaderBackground,
        string HistoryBackground,
        string HistoryHover,
        string RowHover,
        string Border,
        string Divider,
        string HistoryBorder,
        string StrongBorder,
        string HoverChrome,
        string BodyText,
        string QuietText,
        string MutedText)
    {
        public static ThemePalette From(string categoryColor, string textColor)
        {
            return new ThemePalette(
                PageBackground: BlendHex(categoryColor, "#FFFFFF", 0.42),
                HeaderBackground: BlendHex(categoryColor, "#7FB8EC", 0.48),
                HistoryBackground: BlendHex(categoryColor, "#FFFFFF", 0.34),
                HistoryHover: BlendHex(categoryColor, "#FFFFFF", 0.44),
                RowHover: BlendHex(categoryColor, "#FFFFFF", 0.52),
                Border: BlendHex(categoryColor, "#5E8DB0", 0.46),
                Divider: BlendHex(categoryColor, "#72A7CA", 0.46),
                HistoryBorder: BlendHex(categoryColor, "#6F9CBA", 0.42),
                StrongBorder: BlendHex(categoryColor, "#4F86AA", 0.36),
                HoverChrome: BlendHex(categoryColor, "#FFFFFF", 0.24),
                BodyText: "#101820",
                QuietText: BlendHex(textColor, "#4F86AA", 0.42),
                MutedText: BlendHex(textColor, "#7EA6C1", 0.28));
        }
    }

    private static string BlendHex(string first, string second, double firstWeight)
    {
        var a = ParseColor(first);
        var b = ParseColor(second);
        var red = (byte)((a.R * firstWeight) + (b.R * (1 - firstWeight)));
        var green = (byte)((a.G * firstWeight) + (b.G * (1 - firstWeight)));
        var blue = (byte)((a.B * firstWeight) + (b.B * (1 - firstWeight)));
        return $"#{red:X2}{green:X2}{blue:X2}";
    }

    private static WpfColor ParseColor(string value)
    {
        return (WpfColor)WpfColorConverter.ConvertFromString(value);
    }

    private static WpfBrush BlendBrush(string first, string second, double firstWeight)
    {
        static WpfColor Parse(string value)
        {
            return (WpfColor)WpfColorConverter.ConvertFromString(value);
        }

        var a = Parse(first);
        var b = Parse(second);
        var red = (byte)((a.R * firstWeight) + (b.R * (1 - firstWeight)));
        var green = (byte)((a.G * firstWeight) + (b.G * (1 - firstWeight)));
        var blue = (byte)((a.B * firstWeight) + (b.B * (1 - firstWeight)));
        return new WpfSolidColorBrush(WpfColor.FromRgb(red, green, blue));
    }
}
