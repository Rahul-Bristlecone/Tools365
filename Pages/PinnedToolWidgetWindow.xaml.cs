using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace Tools365.Pages;

public sealed partial class PinnedToolWidgetWindow : Window
{
    private ToolCard Card { get; }
    internal event Action? OpenRequested;
    internal event Action? UnpinRequested;
    internal event Action<DesktopPosition>? PositionChanged;

    public PinnedToolWidgetWindow(ToolCard card)
    {
        Card = card;
        InitializeComponent();
        Title = $"Tools365 - {card.Title}";
        AppWindow.SetIcon("Assets/AppIcon.ico");
        ToolWindowLayout.Initialize(this, 354, 240);
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
        }
    }

    internal void ShowCard(DesktopPosition? saved, IEnumerable<PinnedToolWidgetWindow> others)
    {
        ToolWindowLayout.Prepare(this, Card.AccentBrush);
        var area = (saved is null
            ? DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Nearest)
            : DisplayArea.GetFromPoint(new PointInt32(saved.X, saved.Y), DisplayAreaFallback.Nearest)).WorkArea;
        var size = AppWindow.Size;
        int right = area.X + Math.Max(0, area.Width - size.Width);
        int bottom = area.Y + Math.Max(0, area.Height - size.Height);
        var occupied = others.Select(w => (w.AppWindow.Position, w.AppWindow.Size)).ToArray();
        bool Available(int x, int y) => occupied.All(w =>
            x + size.Width <= w.Position.X || x >= w.Position.X + w.Size.Width ||
            y + size.Height <= w.Position.Y || y >= w.Position.Y + w.Size.Height);

        PointInt32 Placement()
        {
            if (saved != null)
                return new(Math.Clamp(saved.X, area.X, right), Math.Clamp(saved.Y, area.Y, bottom));

            // Fill gaps when a card was moved or unpinned. Cascade once the desktop is full.
            for (int x = right - 12; x >= area.X; x -= size.Width + 12)
                for (int y = area.Y + 12; y <= bottom; y += size.Height + 12)
                    if (Available(x, y))
                        return new(x, y);
            int offset = occupied.Length * 32;
            return new(area.X + offset % (right - area.X + 1), area.Y + offset % (bottom - area.Y + 1));
        }

        AppWindow.Move(Placement());
        if (saved == null)
            Activate();
        else
            AppWindow.Show(false);

        // A drag produces many position events. Persist once the window settles.
        var timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(300);
        timer.IsRepeating = false;
        DesktopPosition? pending = null;
        void Flush()
        {
            timer.Stop();
            if (pending != null)
                PositionChanged?.Invoke(pending);
            pending = null;
        }
        timer.Tick += (_, _) => Flush();
        AppWindow.Changed += (window, args) =>
        {
            if (!args.DidPositionChange || window.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized })
                return;
            pending = new(window.Position.X, window.Position.Y);
            timer.Start();
        };
        Closed += (_, _) => Flush();
    }

    private void OpenButton_Click(object sender, RoutedEventArgs e) => OpenRequested?.Invoke();
    private void UnpinButton_Click(object sender, RoutedEventArgs e) => UnpinRequested?.Invoke();
}
