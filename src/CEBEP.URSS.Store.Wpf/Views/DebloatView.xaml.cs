using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using CEBEP.URSS.Store.Wpf.ViewModels;

namespace CEBEP.URSS.Store.Wpf.Views;

public sealed partial class DebloatView : UserControl
{
    public DebloatViewModel ViewModel => (DebloatViewModel)DataContext;

    public DebloatView()
    {
        InitializeComponent();
        Loaded += DebloatView_Loaded;
    }

    private void DebloatView_Loaded(object sender, RoutedEventArgs e)
    {
        // Build category chips
        BuildCategoryChips();
    }

    private void BuildCategoryChips()
    {
        CategoryChips.Children.Clear();

        var allChip = CreateChip("Tudo", "Tudo");
        CategoryChips.Children.Add(allChip);

        foreach (var cat in ViewModel.Categories)
        {
            var chip = CreateChip(cat.CategoryName, cat.CategoryName);
            CategoryChips.Children.Add(chip);
        }
    }

    private Button CreateChip(string label, string category)
    {
        var btn = new Button
        {
            Content = label,
            Style = (Style)Resources["TabButtonStyle"],
            Tag = category
        };
        btn.Click += CategoryChip_Click;
        return btn;
    }

    private void CategoryChip_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string category)
        {
            ViewModel.SelectedCategory = category;
        }
    }
}