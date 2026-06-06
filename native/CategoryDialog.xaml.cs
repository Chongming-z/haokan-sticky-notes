using System.Windows;
using WpfButton = System.Windows.Controls.Button;
using WpfBrush = System.Windows.Media.Brush;
using WpfBrushes = System.Windows.Media.Brushes;
using WpfBrushConverter = System.Windows.Media.BrushConverter;

namespace HaokanStickyNotes;

public partial class CategoryDialog : Window
{
    private static readonly string[] Colors =
    [
        "#F6E7A8", "#7DD3FC", "#FB7185", "#C084FC",
        "#86EFAC", "#FDBA74", "#F9A8D4", "#A7F3D0"
    ];

    public string CategoryName => NameBox.Text;
    public string CategoryColor { get; private set; } = Colors[0];

    public CategoryDialog()
        : this("新增分类", "新分类", Colors[0])
    {
    }

    public CategoryDialog(string title, string name, string color)
    {
        InitializeComponent();
        Title = title;
        NameBox.Text = name;
        CategoryColor = color;
        BuildColorButtons();
    }

    private void BuildColorButtons()
    {
        foreach (var color in Colors)
        {
            var button = new WpfButton
            {
                Width = 34,
                Height = 34,
                Margin = new Thickness(0, 0, 8, 8),
                Background = (WpfBrush)new WpfBrushConverter().ConvertFromString(color)!,
                BorderBrush = WpfBrushes.Transparent,
                Tag = color
            };
            button.Click += (_, _) => CategoryColor = (string)button.Tag;
            ColorPanel.Children.Add(button);
        }
    }

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
