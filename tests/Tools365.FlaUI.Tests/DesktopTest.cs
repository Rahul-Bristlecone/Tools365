using System.Diagnostics;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;
using Xunit;

namespace Tools365.FlaUI.Tests;

public abstract class DesktopTest : IDisposable
{
    private readonly UIA3Automation _automation = new();
    private readonly string _testId = Guid.NewGuid().ToString("N");
    private Application _app;
    protected Window Main { get; private set; }

    protected DesktopTest()
    {
        var exe = Environment.GetEnvironmentVariable("TOOLS365_EXE");
        if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe))
            throw new InvalidOperationException("Set TOOLS365_EXE or run Run-Tests.ps1 first.");

        _app = Launch(exe);
        try
        {
            Main = WindowNamed("Tools365");
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private Application Launch(string exe) =>
        Application.Launch(new ProcessStartInfo(exe)
        {
            Environment = { ["TOOLS365_TEST_ID"] = _testId },
            WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(exe))!
        });

    protected void WaitForExit() => Until(() => _app.HasExited, "App did not exit");

    protected void ReopenLauncher()
    {
        using var second = Launch(Environment.GetEnvironmentVariable("TOOLS365_EXE")!);
        try
        {
            Until(() => second.HasExited, "A second launcher stayed open");
            Main = WindowNamed("Tools365");
        }
        finally
        {
            if (!second.HasExited)
                second.Close(killIfCloseFails: true);
        }
    }

    protected void RestartAfterClosingTools()
    {
        Main.Close();
        WaitForExit();
        var next = Launch(Environment.GetEnvironmentVariable("TOOLS365_EXE")!);
        _app.Dispose();
        _app = next;
        Main = WindowNamed("Tools365");
    }

    protected static void Until(Func<bool> condition, string reason, int seconds = 8)
    {
        var result = Retry.WhileFalse(condition, TimeSpan.FromSeconds(seconds), TimeSpan.FromMilliseconds(100));
        Assert.True(result.Success, reason);
    }

    protected Window WindowNamed(string title)
    {
        Window? found = null;
        Until(() => (found = _app.GetAllTopLevelWindows(_automation)
            .FirstOrDefault(w => string.Equals(w.Name, title, StringComparison.OrdinalIgnoreCase))) != null, $"Missing window: {title}", 20);
        return found!;
    }

    protected static AutomationElement ById(Window window, string id)
    {
        AutomationElement? element = null;
        Until(() => (element = window.FindFirstDescendant(cf => cf.ByAutomationId(id))) != null,
            $"Missing control: {id}");
        return element!;
    }

    protected static void Invoke(Window window, string name)
    {
        AutomationElement? button = null;
        Until(() => (button = window.FindFirstDescendant(cf =>
            cf.ByControlType(ControlType.Button).And(cf.ByName(name))))?.IsEnabled == true,
            $"Missing enabled button: {name}");
        button!.Patterns.Invoke.Pattern.Invoke();
    }

    protected static void PickFile(Window window, string button, string path)
    {
        Invoke(window, button);
        Until(() => window.ModalWindows.Length > 0, $"Missing file picker for {button}");
        var dialog = window.ModalWindows[0];
        AutomationElement? edit = null;
        Until(() => (edit = dialog.FindFirstDescendant(cf => cf.ByControlType(ControlType.Edit)
            .And(cf.ByAutomationId("1001").Or(cf.ByName("File name:")))))?.IsEnabled == true,
            $"Missing file name field for {button}");
        Assert.NotNull(edit);
        var filename = edit.AsTextBox();

        // Keep the final edit native so the Windows picker commits the path.
        dialog.Focus();
        Until(() =>
        {
            filename.Focus();
            return filename.Properties.HasKeyboardFocus.Value;
        }, "File picker did not focus the name field");
        Until(() =>
        {
            Assert.True(filename.Properties.HasKeyboardFocus.Value);
            filename.Text = path + "x";
            Keyboard.Type(VirtualKeyShort.END);
            Keyboard.Type(VirtualKeyShort.BACK);
            return filename.Text == path;
        }, $"File name was not entered for {button}", 20);
        Assert.True(filename.Properties.HasKeyboardFocus.Value);
        Assert.Equal(path, filename.Text);
        Keyboard.Type(VirtualKeyShort.ENTER);
    }

    protected void SelectCategory(string name) =>
        ById(Main, name + "Button").Patterns.Toggle.Pattern.Toggle();

    protected void CloseTool(Window window)
    {
        // Filter in UIA itself. Reading Name from a disappearing window can race
        // with WinUI destroying its automation provider.
        var title = window.Name;
        var desktop = _automation.GetDesktop();
        var processId = _app.ProcessId;
        window.Close();
        Until(() => desktop.FindFirstChild(cf => cf.ByProcessId(processId).And(cf.ByName(title))) == null,
            $"{title} stayed open");
        Assert.False(_app.HasExited, $"Tools365 exited when closing {title}");
    }

    public void Dispose()
    {
        try
        {
            if (_app.HasExited)
                return;
            // Tool windows are independent top-level windows. Closing the launcher
            // alone leaves the calculator process running.
            foreach (var tool in _app.GetAllTopLevelWindows(_automation).Where(w => w.Name != "Tools365" && !string.IsNullOrEmpty(w.Name)))
                tool.Close();
            Main?.Close();
            SpinWait.SpinUntil(() => _app.HasExited, TimeSpan.FromSeconds(5));
        }
        finally
        {
            if (!_app.HasExited)
                _app.Close(killIfCloseFails: true);
            _app.Dispose();
            _automation.Dispose();
        }
    }
}
