using Microsoft.UI.Xaml.Media;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Tools365.Pages;

public sealed class ToolCard : INotifyPropertyChanged
{
    public ToolCard(
        string title,
        string description,
        bool isConverter = false,
        bool isKubernetesCalculator = false,
        IEnumerable<ToolSubCard>? subCards = null)
    {
        Title = title;
        Description = description;
        IsConverter = isConverter;
        IsKubernetesCalculator = isKubernetesCalculator;
        SubCards = subCards?.ToArray() ?? Array.Empty<ToolSubCard>();
    }

    public SolidColorBrush AccentBrush { get; } = new();

    public string Title { get; }

    public string Description { get; }

    public bool IsStarred
    {
        get;
        internal set
        {
            field = value;
            OnPropertyChanged(nameof(StarGlyph));
            OnPropertyChanged(nameof(StarAction));
        }
    }

    public bool IsPinned
    {
        get;
        internal set
        {
            field = value;
            OnPropertyChanged(nameof(PinGlyph));
            OnPropertyChanged(nameof(PinAction));
        }
    }

    public string StarGlyph => IsStarred ? "\uE735" : "\uE734";
    public string StarAction => IsStarred ? $"Remove {Title} from Home" : $"Add {Title} to Home";
    public string PinGlyph => IsPinned ? "\uE77A" : "\uE718";
    public string PinAction => IsPinned ? $"Unpin {Title} from desktop" : $"Pin {Title} to desktop";

    public bool IsConverter { get; }

    public bool IsKubernetesCalculator { get; }

    public IReadOnlyList<ToolSubCard> SubCards { get; }

    public string SourceFormat { get; private set; } = "YAML";

    public string TargetFormat { get; private set; } = "JSON";

    public event PropertyChangedEventHandler? PropertyChanged;

    public void SwapFormats()
    {
        (SourceFormat, TargetFormat) = (TargetFormat, SourceFormat);
        OnPropertyChanged(nameof(SourceFormat));
        OnPropertyChanged(nameof(TargetFormat));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
