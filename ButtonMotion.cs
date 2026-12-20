using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.UI.ViewManagement;

namespace Tools365;

public enum MotionKind { None, Button, Card, Pill }

// Use WinUI's actual button states, including keyboard presses, drag-out and capture loss.
public sealed class ButtonMotion : DependencyObject
{
    public static readonly DependencyProperty KindProperty = DependencyProperty.RegisterAttached(
        "Kind", typeof(MotionKind), typeof(ButtonMotion),
        new PropertyMetadata(MotionKind.None, OnKindChanged));

    public static MotionKind GetKind(DependencyObject element) => (MotionKind)element.GetValue(KindProperty);
    public static void SetKind(DependencyObject element, MotionKind value) => element.SetValue(KindProperty, value);

    private static readonly UISettings Settings = new();
    private static readonly Vector3Transition Push = new() { Duration = TimeSpan.FromMilliseconds(60) };
    private static readonly Vector3Transition Release = new() { Duration = TimeSpan.FromMilliseconds(115) };

    private static void OnKindChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not ButtonBase button)
            return;

        button.Loaded -= OnLoaded;
        if (GetKind(button) != MotionKind.None)
            button.Loaded += OnLoaded;
    }

    private static void OnLoaded(object sender, RoutedEventArgs args)
    {
        var button = (ButtonBase)sender;
        var kind = GetKind(button);
        // The launch button sits behind the header and description. Move the entire card.
        var target = kind == MotionKind.Card && button.Parent is FrameworkElement parent ? parent : button;
        var pill = button as ToggleButton;
        var press = button.RegisterPropertyChangedCallback(ButtonBase.IsPressedProperty, Update);
        var enabled = button.RegisterPropertyChangedCallback(Control.IsEnabledProperty, Update);
        var selection = pill?.RegisterPropertyChangedCallback(ToggleButton.IsCheckedProperty, Update);
        button.Unloaded += OnUnloaded;
        if (pill?.IsChecked == true || button.IsPressed)
            ApplyState(false);

        void Update(DependencyObject sender, DependencyProperty property) => ApplyState(true);

        void ApplyState(bool animate)
        {
            // Preserve the native glyph raster and rounded outline. Selection changes only
            // shadow depth. A press travels one physical pixel even at fractional DPI.
            bool motion = Settings.AnimationsEnabled;
            bool down = motion && button.IsEnabled && button.IsPressed;
            float offset = down ? (float)(1 / (target.XamlRoot?.RasterizationScale ?? 1)) : 0;
            float depth = kind == MotionKind.Pill ? (pill?.IsChecked == true ? 86 : 0) : target.Translation.Z;
            target.TranslationTransition = animate && motion ? (down ? Push : Release) : null;
            target.Translation = new Vector3(0, offset, depth);
        }

        void OnUnloaded(object sender, RoutedEventArgs args)
        {
            button.Unloaded -= OnUnloaded;
            target.TranslationTransition = null;
            target.Translation = new Vector3(0, 0, pill != null ? 0 : target.Translation.Z);
            button.UnregisterPropertyChangedCallback(ButtonBase.IsPressedProperty, press);
            button.UnregisterPropertyChangedCallback(Control.IsEnabledProperty, enabled);
            if (selection.HasValue)
                pill!.UnregisterPropertyChangedCallback(ToggleButton.IsCheckedProperty, selection.Value);
        }
    }
}
