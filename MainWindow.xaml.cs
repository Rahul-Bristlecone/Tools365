using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Tools365.Pages;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Tools365;

public sealed partial class MainWindow : Window
{
    private readonly Dictionary<string, NavigationBrushSet> _navigationBrushes = new();
    private readonly Stack<ToggleButton> _history = new();
    private ToggleButton _selectedButton;
    private bool _isResettingSearch;
    private bool _searchQueued;
    private IEnumerable<ToggleButton> NavigationButtons =>
        CategoryButtons.Children.OfType<ToggleButton>().Prepend(HomeButton);

    public MainWindow()
    {
        InitializeComponent();
        InitializeNavigationBrushes();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        AppWindow.SetIcon("Assets/AppIcon.ico");

        StartOnHomeBox.IsChecked = Categories.StartOnHome;
        var themeOption = Categories.PreferredTheme switch
        {
            ThemePreference.Light => LightOption,
            ThemePreference.Dark => DarkOption,
            _ => SystemOption
        };
        themeOption.IsChecked = true;
        ToolWindowLayout.SetTheme(Categories.PreferredTheme);
        SystemOption.Checked += Theme_Checked;
        LightOption.Checked += Theme_Checked;
        DarkOption.Checked += Theme_Checked;
        ToolWindowLayout.SetBackdrop(Categories.UseAcrylic);
        ToolWindowLayout.RegisterBackdrop(this);
        (Categories.UseAcrylic ? AcrylicOption : MicaOption).IsChecked = true;
        MicaOption.Checked += Backdrop_Checked;
        AcrylicOption.Checked += Backdrop_Checked;
        _selectedButton = Categories.StartOnHome && Categories.HasStars ? HomeButton : FamilyButton;
        ShowCategory(_selectedButton);

        AppWindow.Closing += (_, args) =>
        {
            if (Categories.HasWidgets)
            {
                args.Cancel = true;
                AppWindow.Hide();
            }
        };
        Categories.LastWidgetClosed += () =>
        {
            if (!AppWindow.IsVisible)
                DispatcherQueue.TryEnqueue(Close);
        };
        Closed += (_, _) => Microsoft.Windows.AppLifecycle.AppInstance.GetCurrent().UnregisterKey();
    }

    private void TitleBar_BackRequested(TitleBar sender, object args)
    {
        if (Categories.IsGlobalSearch)
        {
            ClearSearch();
            ShowCategory(_selectedButton);
        }
        else if (_history.TryPop(out var previous))
        {
            ShowCategory(previous);
        }
    }

    private void ClearSearch()
    {
        if (GlobalSearchBox.Text.Length == 0)
            return;
        _isResettingSearch = true;
        GlobalSearchBox.Text = string.Empty;
        _isResettingSearch = false;
    }

    private void CategoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleButton button)
        {
            ClearSearch();
            if (button != _selectedButton)
                _history.Push(_selectedButton);
            ShowCategory(button);
        }
    }

    private void ShowCategory(ToggleButton button)
    {
        if (_selectedButton != button)
        {
            _selectedButton.IsChecked = false;
            Canvas.SetZIndex(_selectedButton, 0);
            _selectedButton.Shadow = null;
        }
        _selectedButton = button;
        button.IsChecked = true;
        Canvas.SetZIndex(button, 1);
        button.Shadow = (ThemeShadow)RootGrid.Resources["NavigationPillShadow"];
        AppTitleBar.IsBackButtonVisible = _history.Count > 0;
        Categories.ShowCategory((string)button.Tag);
    }

    private void GlobalSearchBox_TextChanged(object sender, TextChangedEventArgs args)
    {
        if (_isResettingSearch)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(GlobalSearchBox.Text))
        {
            if (Categories.IsGlobalSearch)
                ShowCategory(_selectedButton);
            return;
        }

        // Coalesce queued edits (including paste and IME updates) before
        // creating any card visuals. Clearing search cancels pending work.
        if (!_searchQueued)
            _searchQueued = DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, ApplySearch);
    }

    private void ApplySearch()
    {
        _searchQueued = false;
        var query = GlobalSearchBox.Text.Trim();
        if (query.Length == 0)
            return;
        AppTitleBar.IsBackButtonVisible = true;
        Categories.UpdateGlobalSearch(query);
    }

    private void CategoryButton_PointerEntered(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        if (sender is ToggleButton button)
        {
            button.Background = _navigationBrushes[(string)button.Tag].Hover;
        }
    }

    private void CategoryButton_PointerExited(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        if (sender is ToggleButton button)
        {
            button.Background = _navigationBrushes[(string)button.Tag].Fill;
        }
    }

    private void CategoryViewport_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Keep the same shadow as Home. Only clip horizontally when the row overflows.
        CategoryScroller.Clip = CategoryButtons.ActualWidth > CategoryScroller.ActualWidth
            ? new RectangleGeometry
            {
                Rect = new Windows.Foundation.Rect(0, -100, CategoryScroller.ActualWidth, CategoryScroller.ActualHeight + 200)
            }
            : null;
    }

    private void Theme_Checked(object sender, RoutedEventArgs e)
    {
        var theme = ReferenceEquals(sender, DarkOption) ? ThemePreference.Dark
            : ReferenceEquals(sender, LightOption) ? ThemePreference.Light : ThemePreference.System;
        ToolWindowLayout.SetTheme(theme);
        Categories.PreferredTheme = theme;
    }

    private void Backdrop_Checked(object sender, RoutedEventArgs e)
    {
        bool useAcrylic = ReferenceEquals(sender, AcrylicOption);
        ToolWindowLayout.SetBackdrop(useAcrylic);
        Categories.UseAcrylic = useAcrylic;
    }

    private void StartOnHome_Click(object sender, RoutedEventArgs e) =>
        Categories.StartOnHome = StartOnHomeBox.IsChecked == true;

    private void Navigation_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        HomeLabel.Visibility = e.NewSize.Width < 580 ? Visibility.Collapsed : Visibility.Visible;
        double remaining = e.NewSize.Width - CategoryButtons.DesiredSize.Width - HomeButton.DesiredSize.Width
            - 2 * ((Grid)sender).ColumnSpacing - SettingsButton.Width - 8;
        bool compact = remaining < 160;
        if (!compact)
        {
            if (SearchFlyout.IsOpen)
                SearchFlyout.Hide();
            WideSearch.Width = Math.Min(240, remaining);
        }
        WideSearch.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        CompactSearchButton.Visibility = compact ? Visibility.Visible : Visibility.Collapsed;
    }

    private void InitializeNavigationBrushes()
    {
        foreach (var button in NavigationButtons)
        {
            var category = (string)button.Tag;
            var color = CategoryColorPalette.GetColor(category);
            _navigationBrushes[category] = new NavigationBrushSet(
                new SolidColorBrush(color),
                new SolidColorBrush(CategoryColorPalette.Darken(color, 0.08)));
            button.Background = _navigationBrushes[category].Fill;
        }
    }

    private sealed record NavigationBrushSet(
        SolidColorBrush Fill,
        SolidColorBrush Hover);
}
