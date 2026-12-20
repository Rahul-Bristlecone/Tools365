using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Tools365.Finance;

internal sealed class FinanceResults
{
    private readonly Border _panel;
    private readonly InfoBar _status;

    internal FinanceResults(Border panel, InfoBar status, params TextBox[] inputs)
    {
        _panel = panel;
        _status = status;
        foreach (var input in inputs)
            input.TextChanged += (_, _) => Clear();
    }

    internal void Clear()
    {
        _panel.Visibility = Visibility.Collapsed;
        _status.IsOpen = false;
    }

    internal void Warn(string title, string message)
    {
        _panel.Visibility = Visibility.Collapsed;
        _status.Title = title;
        _status.Message = message;
        _status.Severity = InfoBarSeverity.Warning;
        _status.ShowForAction();
    }

    internal void Show(string title)
    {
        ToolWindowLayout.ShowResults(_panel);
        _status.Title = title;
        _status.Message = string.Empty;
        _status.Severity = InfoBarSeverity.Success;
        _status.ShowForAction();
    }
}
