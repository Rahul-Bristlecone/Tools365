using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Tools365.Pages;

namespace Tools365;

internal static class ToolWindowLayout
{
    private static readonly Windows.UI.ViewManagement.UISettings Settings = new();
    private static ScalarKeyFrameAnimation? _entrance;
    private static Window? _launcher;
    private static Window Launcher => _launcher ?? ((App)Application.Current).MainWindow;
    private static readonly Dictionary<Window, SizeInt32> OpenWindows = [];
    private static readonly Dictionary<(Windows.UI.Color, bool), Dictionary<string, Brush>> AccentPalettes = [];
    private static bool _useAcrylic;
    private static ThemePreference _theme;

    internal static void SetTheme(ThemePreference theme)
    {
        _theme = theme;
        foreach (var window in OpenWindows.Keys)
            ApplyTheme(window);
    }

    private static void ApplyTheme(Window window)
    {
        var (content, caption) = _theme switch
        {
            ThemePreference.Light => (ElementTheme.Light, TitleBarTheme.Light),
            ThemePreference.Dark => (ElementTheme.Dark, TitleBarTheme.Dark),
            _ => (ElementTheme.Default, TitleBarTheme.UseDefaultAppMode)
        };
        ((FrameworkElement)window.Content).RequestedTheme = content;
        window.AppWindow.TitleBar.PreferredTheme = caption;
    }

    internal static void RegisterBackdrop(Window window, SizeInt32 initialSize = default)
    {
        if (!OpenWindows.TryAdd(window, initialSize))
            return;

        window.Closed += (_, _) => OpenWindows.Remove(window);
        ((FrameworkElement)window.Content).UseLayoutRounding = true;
        ApplyTheme(window);
        ApplyBackdrop(window);
    }

    internal static void SetBackdrop(bool useAcrylic)
    {
        _useAcrylic = useAcrylic;
        CardSurface.SetMaterial(useAcrylic);
        foreach (var window in OpenWindows.Keys)
            ApplyBackdrop(window);
    }

    private static void ApplyBackdrop(Window window)
    {
        // Each window owns its backdrop. Keep the XAML default when it already matches.
        if (_useAcrylic && window.SystemBackdrop is not DesktopAcrylicBackdrop)
            window.SystemBackdrop = new DesktopAcrylicBackdrop();
        else if (!_useAcrylic && window.SystemBackdrop is not MicaBackdrop)
            window.SystemBackdrop = new MicaBackdrop();
    }

    // A desktop card can launch tools on another monitor or outlive the main window.
    internal static void LaunchFrom(Window source, Action open)
    {
        var previous = _launcher;
        _launcher = source;
        try { open(); }
        finally { _launcher = previous; }
    }

    public static void Activate(Window window, SolidColorBrush accent)
    {
        Prepare(window, accent);
        if (window.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
            presenter.Restore();
        window.Activate();
    }

    internal static void Prepare(Window window, SolidColorBrush accent)
    {
        if (!OpenWindows.TryGetValue(window, out var size) || size.Width == 0)
            return;

        var root = (FrameworkElement)window.Content;
        // Keep the accent local to this window. High contrast uses WinUI's system brushes.
        var themes = root.Resources.ThemeDictionaries;
        themes["Light"] = CreateAccentResources(accent, dark: false);
        themes["Dark"] = CreateAccentResources(accent, dark: true);
        PlaceWindow(window, size, GetViewer(root)?.Content as Grid);
        OpenWindows[window] = default;
    }

    private static ResourceDictionary CreateAccentResources(SolidColorBrush accent, bool dark)
    {
        // Share brushes within a category, but keep each window's theme dictionaries
        // independent so closing or changing one window cannot detach another's resources.
        var key = (accent.Color, dark);
        if (!AccentPalettes.TryGetValue(key, out var palette))
        {
            palette = CreateAccentPalette(accent, dark);
            AccentPalettes.Add(key, palette);
        }

        var resources = new ResourceDictionary();
        foreach (var (name, brush) in palette)
            resources[name] = brush;
        return resources;
    }

    private static Dictionary<string, Brush> CreateAccentPalette(SolidColorBrush accent, bool dark)
    {
        var hover = new SolidColorBrush(CategoryColorPalette.Darken(accent.Color, 0.08));
        var pressed = new SolidColorBrush(CategoryColorPalette.Darken(accent.Color, 0.16));
        var foreground = new SolidColorBrush(Microsoft.UI.Colors.White);
        var text = new SolidColorBrush(dark
            ? CategoryColorPalette.Lighten(accent.Color, 0.5)
            : CategoryColorPalette.Darken(accent.Color, 0.18));
        var resources = new Dictionary<string, Brush>
        {
            ["AccentFillColorDefaultBrush"] = accent,
            ["AccentFillColorSecondaryBrush"] = hover,
            ["AccentFillColorTertiaryBrush"] = pressed,
            ["AccentTextFillColorPrimaryBrush"] = text,
            ["TextControlBorderBrushFocused"] = CreateFocusBorder(accent.Color, dark),
            ["TextControlSelectionHighlightColor"] = accent,
            ["ComboBoxItemPillFillBrush"] = accent,
            ["ProgressBarForeground"] = accent,
            ["CalendarViewTodayBackground"] = accent,
            ["CalendarViewTodayHoverBackground"] = hover,
            ["CalendarViewTodayPressedBackground"] = pressed,
            ["CalendarViewTodayForeground"] = foreground,
            ["CalendarViewSelectedBorderBrush"] = accent,
            ["CalendarViewSelectedHoverBorderBrush"] = hover,
            ["CalendarViewSelectedForeground"] = text,
            ["CalendarViewSelectedHoverForeground"] = text,
            ["HyperlinkButtonForeground"] = text,
            ["HyperlinkButtonForegroundPointerOver"] = text,
            ["HyperlinkButtonForegroundPressed"] = text
        };

        // WinUI's built-in styles reference these state brushes by their own keys.
        foreach (var key in new[] { "AccentButtonBackground", "CheckBoxCheckBackgroundFillChecked",
            "CheckBoxCheckBackgroundStrokeChecked", "ToggleSwitchFillOn", "ToggleSwitchStrokeOn" })
        {
            resources[key] = accent;
            resources[key + "PointerOver"] = hover;
            resources[key + "Pressed"] = pressed;
        }
        foreach (var key in new[] { "AccentButtonForeground", "CheckBoxCheckGlyphForegroundChecked", "ToggleSwitchKnobFillOn" })
        {
            resources[key] = foreground;
            resources[key + "PointerOver"] = foreground;
            resources[key + "Pressed"] = foreground;
        }
        return resources;
    }

    // Keep the WinUI text field's thin neutral outline and two-pixel focus underline.
    private static LinearGradientBrush CreateFocusBorder(Windows.UI.Color accent, bool dark) => new()
    {
        MappingMode = BrushMappingMode.Absolute,
        StartPoint = new Windows.Foundation.Point(0, 0),
        EndPoint = new Windows.Foundation.Point(0, 2),
        RelativeTransform = new ScaleTransform { ScaleY = -1, CenterY = 0.5 },
        GradientStops = new GradientStopCollection
        {
            new GradientStop { Offset = 1, Color = accent },
            new GradientStop
            {
                Offset = 1,
                Color = dark
                    ? Windows.UI.Color.FromArgb(0x12, 255, 255, 255)
                    : Windows.UI.Color.FromArgb(0x0F, 0, 0, 0)
            }
        }
    };

    public static void ShowResults(FrameworkElement panel)
    {
        if (panel.Visibility == Visibility.Visible)
            return;

        panel.Visibility = Visibility.Visible;
        if (panel.IsLoaded)
            AnimateEntrance(panel);
    }

    public static void AnimateEntrance(FrameworkElement element)
    {
        if (!Settings.AnimationsEnabled)
            return;

        // Keep text and borders on their final pixels throughout the transition.
        // Start directly on the compositor, including for an already loaded view.
        var visual = ElementCompositionPreview.GetElementVisual(element);
        visual.IsPixelSnappingEnabled = true;
        var compositor = visual.Compositor;
        if (_entrance?.Compositor != compositor)
        {
            var ease = compositor.CreateCubicBezierEasingFunction(new Vector2(0.2f, 0), new Vector2(0.2f, 1));
            _entrance = compositor.CreateScalarKeyFrameAnimation();
            _entrance.Target = nameof(UIElement.Opacity);
            _entrance.Duration = TimeSpan.FromMilliseconds(145);
            _entrance.InsertKeyFrame(0, 0.78f);
            _entrance.InsertKeyFrame(1, 1, ease);
        }
        element.StartAnimation(_entrance);
    }

    private static ScrollViewer? GetViewer(FrameworkElement root) =>
        root as ScrollViewer ?? (root as Grid)?.Children.OfType<ScrollViewer>().FirstOrDefault();

    public static void InitializeEditor(Window window) => Initialize(window, 1080, 760);

    // Compact NumberBox arrows are a focus-driven popup. Labels and blank space
    // do not normally take focus, so clicking them would leave the popup open.
    private static void DismissSpinner(ScrollViewer viewer, DependencyObject? target)
    {
        if (viewer.XamlRoot == null)
            return;

        static NumberBox? FindNumberBox(DependencyObject? node)
        {
            while (node != null && node is not NumberBox)
                node = VisualTreeHelper.GetParent(node);
            return node as NumberBox;
        }

        var focused = FocusManager.GetFocusedElement(viewer.XamlRoot) as DependencyObject;
        if (FindNumberBox(focused) is not { SpinButtonPlacementMode: NumberBoxSpinButtonPlacementMode.Compact } box ||
            FindNumberBox(target) == box)
            return;

        // Let NumberBox commit through its normal LostFocus path. Keep the
        // scroll viewer out of the keyboard tab order after the transfer.
        bool tabStop = viewer.IsTabStop;
        viewer.IsTabStop = true;
        viewer.Focus(FocusState.Programmatic);
        viewer.IsTabStop = tabStop;
    }

    public static void ExpandToFit(Window window)
    {
        if (GetViewer((FrameworkElement)window.Content)?.Content is not Grid form || form.XamlRoot == null)
            return;

        // A user resize can opt out of automatic fitting. Still make room for
        // an explicitly requested preview without shrinking a larger window.
        form.UpdateLayout();
        double scale = form.XamlRoot.RasterizationScale;
        form.Measure(new Windows.Foundation.Size(form.ActualWidth, double.PositiveInfinity));
        SizeToContent(window.AppWindow, form.DesiredSize.Height, scale, growOnly: true);
    }

    private static void PlaceWindow(Window window, SizeInt32 size, Grid? form)
    {
        // The constructor has finished populating the form. Measure at the launcher's
        // DPI and commit the bounds once, before the first visible frame.
        var owner = Launcher;
        var scale = owner.Content.XamlRoot.RasterizationScale;
        var area = DisplayArea.GetFromWindowId(owner.AppWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        var appWindow = window.AppWindow;
        int width = Math.Min(area.Width, (int)Math.Round(size.Width * scale));
        int height = Math.Min(area.Height, (int)Math.Round(size.Height * scale));
        if (form is { MinHeight: 0 })
        {
            var outer = appWindow.Size;
            var client = appWindow.ClientSize;
            double availableWidth = (width - (outer.Width - client.Width)) / scale;
            form.VerticalAlignment = VerticalAlignment.Top;
            form.Measure(new Windows.Foundation.Size(Math.Max(form.MinWidth, availableWidth), double.PositiveInfinity));
            if (form.DesiredSize.Height > 0)
                height = Math.Min(area.Height, outer.Height - client.Height + (int)Math.Ceiling(form.DesiredSize.Height * scale));
        }

        var position = appWindow.Position;
        appWindow.MoveAndResize(new RectInt32(
            Math.Clamp(position.X, area.X, area.X + area.Width - width),
            Math.Clamp(position.Y, area.Y, area.Y + area.Height - height), width, height));

        // Editors and timelines have their own scrollable rows and fixed initial size.
        if (form is not { MinHeight: 0 })
            return;

        int automaticHeight = appWindow.Size.Height;
        form.SizeChanged += OnContentSizeChanged;
        window.Closed += (_, _) => form.SizeChanged -= OnContentSizeChanged;

        void OnContentSizeChanged(object sender, SizeChangedEventArgs args)
        {
            // Once the user chooses a different height, leave it under their control.
            if (Math.Abs(appWindow.Size.Height - automaticHeight) > 1)
            {
                form.SizeChanged -= OnContentSizeChanged;
                return;
            }
            SizeToContent(appWindow, args.NewSize.Height, form.XamlRoot?.RasterizationScale ?? scale);
            automaticHeight = appWindow.Size.Height;
        }
    }

    private static void SizeToContent(AppWindow appWindow, double contentHeight, double scale, bool growOnly = false)
    {
        if (contentHeight <= 0 || appWindow.Presenter is OverlappedPresenter { State: not OverlappedPresenterState.Restored })
            return;
        var area = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        int chrome = appWindow.Size.Height - appWindow.ClientSize.Height;
        int target = Math.Min(area.Height, chrome + (int)Math.Ceiling(contentHeight * scale));
        if (Math.Abs(target - appWindow.Size.Height) <= 1 || (growOnly && target < appWindow.Size.Height))
            return;
        var position = appWindow.Position;
        int top = Math.Clamp(position.Y, area.Y, area.Y + area.Height - target);
        appWindow.MoveAndResize(new RectInt32(position.X, top, appWindow.Size.Width, target));
    }

    public static void Initialize(Window window, int width, int height)
    {
        RegisterBackdrop(window, new SizeInt32(width, height));
        var root = (FrameworkElement)window.Content;
        var viewer = GetViewer(root);

        if (viewer?.Content is FrameworkElement form)
        {
            // Size the editable part of the native templates, leaving headers
            // and multiline editors free to measure their own content.
            var fieldHeight = Application.Current.Resources["FormFieldHeight"];
            root.Resources["TextControlThemeMinHeight"] = fieldHeight;
            root.Resources["ComboBoxMinHeight"] = fieldHeight;
            root.Resources["TextControlThemePadding"] = new Thickness(10, 6, 6, 8);
            root.Resources["ComboBoxPadding"] = new Thickness(12, 7, 0, 9);

            viewer.Background ??= new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            viewer.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, args) =>
                DismissSpinner(viewer, args.OriginalSource as DependencyObject)), true);
            window.Activated += (_, args) =>
            {
                if (args.WindowActivationState == WindowActivationState.Deactivated)
                    DismissSpinner(viewer, null);
            };

            // Let WinUI measure against the viewport on the first pass. Only switch
            // to a fixed content size when the window falls below the design minimum.
            form.MinWidth = Math.Max(0, width - 48);
            viewer.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            viewer.HorizontalScrollMode = ScrollMode.Auto;
            viewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            bool bounded = form.MinHeight > 0;
            if (bounded)
            {
                // Timelines and editors have their own scroller in the star row.
                viewer.VerticalContentAlignment = VerticalAlignment.Stretch;
                viewer.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            }
            viewer.SizeChanged += (_, e) =>
            {
                bool narrow = e.NewSize.Width < form.MinWidth;
                if (narrow != (viewer.HorizontalScrollBarVisibility == ScrollBarVisibility.Auto))
                {
                    form.Width = narrow ? form.MinWidth : double.NaN;
                    viewer.HorizontalScrollBarVisibility = narrow ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
                }
                bool shortWindow = e.NewSize.Height < form.MinHeight;
                if (bounded && shortWindow != (viewer.VerticalScrollBarVisibility == ScrollBarVisibility.Auto))
                {
                    form.Height = shortWindow ? form.MinHeight : double.NaN;
                    viewer.VerticalScrollBarVisibility = shortWindow ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
                }
            };
            form.Loaded += OnFormLoaded;

            void OnFormLoaded(object sender, RoutedEventArgs args)
            {
                form.Loaded -= OnFormLoaded;
                AnimateEntrance(form);
            }
        }
    }
}
