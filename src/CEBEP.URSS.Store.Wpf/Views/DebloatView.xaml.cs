using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using CEBEP.URSS.Store.Wpf.ViewModels;

namespace CEBEP.URSS.Store.Wpf.Views;

public sealed partial class DebloatView : UserControl
{
    public DebloatViewModel ViewModel => (DebloatViewModel)DataContext;

    public DebloatView()
    {
        InitializeComponent();
        Loaded += DebloatView_Loaded;
        Unloaded += DebloatView_Unloaded;
    }

    private void DebloatView_Loaded(object sender, RoutedEventArgs e)
    {
        ViewModel.Categories.CollectionChanged += Categories_CollectionChanged;
        BuildCategoryChips();
    }

    private void DebloatView_Unloaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is DebloatViewModel viewModel)
            viewModel.Categories.CollectionChanged -= Categories_CollectionChanged;
    }

    private void Categories_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        BuildCategoryChips();
    }

    private void BuildCategoryChips()
    {
        CategoryChips.Children.Clear();
        CategoryChips.Children.Add(CreateChip("Tudo", "Tudo"));

        foreach (var category in ViewModel.Categories)
            CategoryChips.Children.Add(CreateChip(category.CategoryName, category.CategoryName));
    }

    private Button CreateChip(string label, string category)
    {
        var style = Application.Current.TryFindResource("TabButtonStyle") as Style
            ?? throw new InvalidOperationException("O estilo TabButtonStyle não foi encontrado.");

        var button = new Button
        {
            Content = label,
            Style = style,
            Tag = category
        };
        button.Click += CategoryChip_Click;
        return button;
    }

    private void CategoryChip_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string category)
            ViewModel.SelectedCategory = category;
    }
}
