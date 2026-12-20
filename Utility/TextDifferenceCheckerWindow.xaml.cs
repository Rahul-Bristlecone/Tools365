using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;

namespace Tools365.Utility;

public sealed partial class TextDifferenceCheckerWindow : Window
{
    public TextDifferenceCheckerWindow()
    {
        InitializeComponent();
        ToolWindowLayout.InitializeEditor(this);
    }

    private int _revision;

    private void Changed(object sender, RoutedEventArgs e)
    {
        _revision++;
        if (ResultPanel != null)
            ResultPanel.Visibility = Visibility.Collapsed;
    }

    private async void Compare(object sender, RoutedEventArgs e)
    {
        var original = OriginalBox.Text;
        var revised = RevisedBox.Text;
        if (original.Length + revised.Length == 0)
        {
            ValidationBar.Title = "Enter text in at least one field.";
            ValidationBar.ShowForAction();
            return;
        }

        int revision = _revision;
        bool ignoreCase = IgnoreCase.IsChecked == true;
        bool ignoreSpaces = IgnoreSpaces.IsChecked == true;
        ValidationBar.IsOpen = false;
        CompareButton.IsEnabled = false;
        try
        {
            var diff = await Task.Run(() => TextComparison.Compare(original, revised, ignoreCase, ignoreSpaces));
            if (revision != _revision)
                return;
            SummaryText.Text = diff.Added + diff.Removed == 0 ? "No differences" :
                $"+ {diff.Added} added   /   − {diff.Removed} removed";
            ShowReport(diff.Report);
            ToolWindowLayout.ShowResults(ResultPanel);
        }
        catch (Exception ex)
        {
            ValidationBar.Title = ex.Message;
            ValidationBar.ShowForAction();
        }
        finally
        {
            CompareButton.IsEnabled = true;
        }
    }

    private void ShowReport(string report)
    {
        ReportText.TextHighlighters.Clear();
        ReportText.Text = report.ReplaceLineEndings("\r");
        var added = new TextHighlighter
        {
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 209, 246, 218)),
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 21, 75, 43))
        };
        var removed = new TextHighlighter
        {
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 220, 220)),
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 116, 30, 43))
        };
        int start = 0;
        foreach (var line in ReportText.Text.Split('\r'))
        {
            var range = new TextRange { StartIndex = start, Length = line.Length };
            if (line.StartsWith('+'))
                added.Ranges.Add(range);
            else if (line.StartsWith('-'))
                removed.Ranges.Add(range);
            start += line.Length + 1;
        }
        if (added.Ranges.Count > 0)
            ReportText.TextHighlighters.Add(added);
        if (removed.Ranges.Count > 0)
            ReportText.TextHighlighters.Add(removed);
    }
}
