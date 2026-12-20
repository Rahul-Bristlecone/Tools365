using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Tools365;

// Keep both brushes as theme resources so WinUI can handle theme and contrast changes.
public sealed class CardSurface : DependencyObject
{
    public static readonly DependencyProperty AcrylicProperty = DependencyProperty.RegisterAttached(
        "Acrylic", typeof(Brush), typeof(CardSurface), new PropertyMetadata(null, OnBrushChanged));

    public static Brush? GetAcrylic(DependencyObject element) => (Brush?)element.GetValue(AcrylicProperty);
    public static void SetAcrylic(DependencyObject element, Brush value) => element.SetValue(AcrylicProperty, value);

    private static readonly HashSet<FrameworkElement> LoadedCards = [];
    private static bool _useAcrylic;

    internal static void SetMaterial(bool useAcrylic)
    {
        _useAcrylic = useAcrylic;
        foreach (var card in LoadedCards)
            Apply(card);
    }

    private static void OnBrushChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var card = (FrameworkElement)sender;
        if (args.OldValue == null)
        {
            card.Loaded += OnLoaded;
            card.Unloaded += OnUnloaded;
        }
        if (card.IsLoaded)
            OnLoaded(card, null);
    }

    private static void OnLoaded(object sender, RoutedEventArgs? args)
    {
        var card = (FrameworkElement)sender;
        LoadedCards.Add(card);
        Apply(card);
    }

    private static void OnUnloaded(object sender, RoutedEventArgs args) =>
        LoadedCards.Remove((FrameworkElement)sender);

    private static void Apply(FrameworkElement card)
    {
        var property = Border.BackgroundProperty;
        if (_useAcrylic)
            card.SetValue(property, GetAcrylic(card));
        else
            card.ClearValue(property); // Reveal the style's original Mica-mode fill.
    }
}
