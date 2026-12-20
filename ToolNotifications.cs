using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Tools365;

internal static class ToolNotifications
{
    private static readonly ConditionalWeakTable<InfoBar, DispatcherTimer> Timers = new();

    // Rearm even when an action produces exactly the same message a second time.
    public static void ShowForAction(this InfoBar bar)
    {
        if (bar.Parent is Grid host)
        {
            foreach (var other in host.Children.OfType<InfoBar>())
            {
                if (other != bar && other.IsOpen)
                    other.IsOpen = false;
            }
        }

        var timer = Timers.GetValue(bar, CreateTimer);
        timer.Stop();
        bar.Visibility = Visibility.Visible;
        bar.Shadow ??= new ThemeShadow();
        bar.Translation = new Vector3(0, 0, 32);
        bar.IsOpen = true;
        timer.Start();
    }

    private static DispatcherTimer CreateTimer(InfoBar bar)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) };
        timer.Tick += (_, _) => bar.IsOpen = false;
        // WinUI closes the template content, but the shadow belongs to the outer control.
        // Cover timer expiry, replacement and direct IsOpen changes from the tools.
        bar.Closed += (_, _) =>
        {
            timer.Stop();
            bar.Shadow = null;
            bar.Translation = Vector3.Zero;
            bar.Visibility = Visibility.Collapsed;
        };
        bar.Unloaded += (_, _) =>
        {
            timer.Stop();
            bar.IsOpen = false;
        };
        return timer;
    }
}
