using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace Tools365.Family.SubscriptionTracker;

public enum SubscriptionFrequency
{
    Weekly,
    Monthly,
    Quarterly,
    Yearly
}

public sealed class SubscriptionRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = string.Empty;

    public string Provider { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public SubscriptionFrequency Frequency { get; set; }

    public DateOnly NextRenewalDate { get; set; }

    public bool AutoRenew { get; set; }

    public bool IsActive { get; set; }

    public string Notes { get; set; } = string.Empty;
}

public sealed class SubscriptionViewModel
{
    public SubscriptionViewModel(SubscriptionRecord record, DateOnly today)
    {
        Id = record.Id;
        DisplayName = string.IsNullOrWhiteSpace(record.Provider)
            ? record.Name
            : $"{record.Name} · {record.Provider}";
        Details = $"{FormatCurrency(record.Price)} / {GetFrequencyText(record.Frequency)} · " +
            $"Next renewal {record.NextRenewalDate:dd MMM yyyy} · " +
            (record.AutoRenew ? "Auto-renew on" : "Auto-renew off");
        Notes = record.Notes;
        IsActive = record.IsActive;
        NextRenewalDate = record.NextRenewalDate;
        ActiveActionText = record.IsActive ? "Mark inactive" : "Reactivate";

        var daysUntilRenewal = record.NextRenewalDate.DayNumber - today.DayNumber;
        RenewalStatus = !record.IsActive
            ? "Inactive"
            : daysUntilRenewal < 0
                ? $"Renewal date passed {Math.Abs(daysUntilRenewal)} day{(daysUntilRenewal == -1 ? string.Empty : "s")} ago"
                : daysUntilRenewal == 0
                    ? "Renews today"
                    : daysUntilRenewal <= 7
                        ? $"Renews in {daysUntilRenewal} day{(daysUntilRenewal == 1 ? string.Empty : "s")}"
                        : "Active";
    }

    public string Id { get; }

    public string DisplayName { get; }

    public string Details { get; }

    public string Notes { get; }

    public string RenewalStatus { get; }

    public bool IsActive { get; }

    public DateOnly NextRenewalDate { get; }

    public string ActiveActionText { get; }

    public static string FormatCurrency(decimal amount) =>
        amount.ToString("C2", CultureInfo.GetCultureInfo("en-IN"));

    public static string GetFrequencyText(SubscriptionFrequency frequency) => frequency switch
    {
        SubscriptionFrequency.Weekly => "week",
        SubscriptionFrequency.Monthly => "month",
        SubscriptionFrequency.Quarterly => "3 months",
        SubscriptionFrequency.Yearly => "year",
        _ => throw new ArgumentOutOfRangeException(nameof(frequency))
    };

    public static decimal GetMonthlyEquivalent(SubscriptionRecord record) => record.Frequency switch
    {
        SubscriptionFrequency.Weekly => record.Price * 52m / 12m,
        SubscriptionFrequency.Monthly => record.Price,
        SubscriptionFrequency.Quarterly => record.Price / 3m,
        SubscriptionFrequency.Yearly => record.Price / 12m,
        _ => throw new ArgumentOutOfRangeException(nameof(record.Frequency))
    };
}

public sealed partial class SubscriptionTrackerWindow : Window
{
    private bool _closed;
    private readonly ObservableCollection<SubscriptionViewModel> _subscriptions = new();
    private readonly List<SubscriptionRecord> _records = new();
    private readonly string _statePath = Path.Combine(
        TrackerJsonContext.StorageDirectory,
        "subscription-tracker.json");
    private bool _storageReady;

    public SubscriptionTrackerWindow()
    {
        InitializeComponent();
        ToolWindowLayout.Initialize(this, 820, 860);
        Closed += (_, _) => _closed = true;
        AddSubscriptionButton.IsEnabled = false;

        FrequencyBox.ItemsSource = new[]
        {
            "Weekly",
            "Monthly",
            "Quarterly",
            "Yearly"
        };
        FrequencyBox.SelectedIndex = (int)SubscriptionFrequency.Monthly;
        RenewalDatePicker.Date = DateTimeOffset.Now.Date.AddMonths(1);
        RenewalDatePicker.MinDate = DateTimeOffset.Now.Date;
        SubscriptionsList.ItemsSource = _subscriptions;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e) => await LoadRecordsAsync();

    private async void AddSubscriptionButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_storageReady)
        {
            return;
        }

        var name = NameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            ShowMessage("Subscription name required", "Enter a name before adding a subscription.", InfoBarSeverity.Warning);
            return;
        }

        if (!double.IsFinite(PriceBox.Value) || PriceBox.Value <= 0 ||
            PriceBox.Value > (double)decimal.MaxValue)
        {
            ShowMessage("Check subscription price", "Enter a price greater than zero.", InfoBarSeverity.Warning);
            return;
        }

        if (FrequencyBox.SelectedIndex < 0 || RenewalDatePicker.Date is null)
        {
            ShowMessage("Complete the subscription details", "Choose a billing frequency and next renewal date.", InfoBarSeverity.Warning);
            return;
        }

        var record = new SubscriptionRecord
        {
            Name = name,
            Provider = ProviderBox.Text.Trim(),
            Price = decimal.Round((decimal)PriceBox.Value, 2),
            Frequency = (SubscriptionFrequency)FrequencyBox.SelectedIndex,
            NextRenewalDate = DateOnly.FromDateTime(RenewalDatePicker.Date.Value.LocalDateTime),
            AutoRenew = AutoRenewSwitch.IsOn,
            IsActive = ActiveSwitch.IsOn,
            Notes = NotesBox.Text.Trim()
        };

        _records.Add(record);
        RefreshList();
        if (!await SaveRecordsAsync())
        {
            return;
        }

        NameBox.Text = string.Empty;
        ProviderBox.Text = string.Empty;
        PriceBox.Value = 0;
        FrequencyBox.SelectedIndex = (int)SubscriptionFrequency.Monthly;
        RenewalDatePicker.Date = DateTimeOffset.Now.Date.AddMonths(1);
        AutoRenewSwitch.IsOn = true;
        ActiveSwitch.IsOn = true;
        NotesBox.Text = string.Empty;
        ShowMessage("Subscription added", $"{record.Name} was added to your tracker.", InfoBarSeverity.Success);
    }

    private async void MarkRenewedButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_storageReady || sender is not Button { Tag: string subscriptionId })
        {
            return;
        }

        var record = _records.FirstOrDefault(item => item.Id == subscriptionId);
        if (record is null || !record.IsActive)
        {
            return;
        }

        record.NextRenewalDate = record.Frequency switch
        {
            SubscriptionFrequency.Weekly => record.NextRenewalDate.AddDays(7),
            SubscriptionFrequency.Monthly => record.NextRenewalDate.AddMonths(1),
            SubscriptionFrequency.Quarterly => record.NextRenewalDate.AddMonths(3),
            SubscriptionFrequency.Yearly => record.NextRenewalDate.AddYears(1),
            _ => throw new ArgumentOutOfRangeException(nameof(record.Frequency))
        };

        RefreshList();
        if (await SaveRecordsAsync())
        {
            ShowMessage("Renewal updated", $"Next renewal for {record.Name} is {record.NextRenewalDate:dd MMM yyyy}.", InfoBarSeverity.Success);
        }
    }

    private async void ToggleActiveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_storageReady || sender is not Button { Tag: string subscriptionId })
        {
            return;
        }

        var record = _records.FirstOrDefault(item => item.Id == subscriptionId);
        if (record is null)
        {
            return;
        }

        record.IsActive = !record.IsActive;
        RefreshList();
        if (await SaveRecordsAsync())
        {
            ShowMessage(
                record.IsActive ? "Subscription reactivated" : "Subscription marked inactive",
                $"{record.Name} was updated in your tracker. This does not change the subscription with its provider.",
                InfoBarSeverity.Success);
        }
    }

    private async void RemoveSubscriptionButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_storageReady || sender is not Button { Tag: string subscriptionId })
        {
            return;
        }

        var record = _records.FirstOrDefault(item => item.Id == subscriptionId);
        if (record is null)
        {
            return;
        }

        var dialog = new ContentDialog
        {
            Title = "Remove subscription?",
            Content = $"Remove {record.Name} and its details from this device?",
            PrimaryButtonText = "Remove",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = SubscriptionsList.XamlRoot
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        _records.Remove(record);
        RefreshList();
        if (await SaveRecordsAsync())
        {
            ShowMessage("Subscription removed", $"{record.Name} was removed from your tracker.", InfoBarSeverity.Success);
        }
    }

    private async void ClearAllButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_storageReady || _records.Count == 0)
        {
            return;
        }

        var dialog = new ContentDialog
        {
            Title = "Clear all subscriptions?",
            Content = "This removes all tracked subscriptions from this device.",
            PrimaryButtonText = "Clear all",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = SubscriptionsList.XamlRoot
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        _records.Clear();
        RefreshList();
        if (await SaveRecordsAsync())
        {
            ShowMessage("Tracker cleared", "All subscriptions were removed.", InfoBarSeverity.Success);
        }
    }

    private async Task LoadRecordsAsync()
    {
        try
        {
            var records = await TrackerJsonContext.LoadAsync(_statePath, TrackerJsonContext.Default.Subscriptions);
            if (_closed)
                return;
            if (records is not null)
            {
                if (records.Any(record => !IsValidRecord(record)))
                {
                    throw new JsonException("The saved subscription list contains invalid records.");
                }

                _records.AddRange(records);
            }

            _storageReady = true;
            AddSubscriptionButton.IsEnabled = true;
            RefreshList();
        }
        catch (IOException ex)
        {
            ShowStorageError(ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowStorageError(ex);
        }
        catch (JsonException ex)
        {
            ShowStorageError(ex);
        }
    }

    private async Task<bool> SaveRecordsAsync()
    {
        if (!_storageReady)
        {
            return false;
        }

        try
        {
            var json = JsonSerializer.Serialize(_records, TrackerJsonContext.Default.Subscriptions);
            await File.WriteAllTextAsync(_statePath, json);
            return true;
        }
        catch (IOException ex)
        {
            ShowStorageError(ex);
            return false;
        }
        catch (UnauthorizedAccessException ex)
        {
            ShowStorageError(ex);
            return false;
        }
    }

    private void RefreshList()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var subscriptions = _records
            .Select(record => new SubscriptionViewModel(record, today))
            .OrderBy(subscription => !subscription.IsActive)
            .ThenBy(subscription => subscription.NextRenewalDate)
            .ToArray();

        _subscriptions.Clear();
        foreach (var subscription in subscriptions)
        {
            _subscriptions.Add(subscription);
        }

        var activeRecords = _records.Where(record => record.IsActive).ToArray();
        var dueSoonCount = activeRecords.Count(record =>
        {
            var daysUntilRenewal = record.NextRenewalDate.DayNumber - today.DayNumber;
            return daysUntilRenewal is >= 0 and <= 7;
        });
        SummaryText.Text = _records.Count == 0
            ? "No subscriptions tracked yet."
            : $"{_records.Count} tracked · {activeRecords.Length} active · {dueSoonCount} renew within 7 days";
        MonthlyTotalText.Text = $"Estimated monthly total: {SubscriptionViewModel.FormatCurrency(
            activeRecords.Sum(SubscriptionViewModel.GetMonthlyEquivalent))}";
        EmptyState.Visibility = _records.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ClearAllButton.IsEnabled = _records.Count > 0;
    }

    private static bool IsValidRecord(SubscriptionRecord record) =>
        !string.IsNullOrWhiteSpace(record.Id) &&
        !string.IsNullOrWhiteSpace(record.Name) &&
        record.Price > 0 &&
        Enum.IsDefined(record.Frequency);

    private void ShowStorageError(Exception exception)
    {
        if (_closed)
            return;
        _storageReady = false;
        NameBox.IsEnabled = false;
        ProviderBox.IsEnabled = false;
        PriceBox.IsEnabled = false;
        FrequencyBox.IsEnabled = false;
        RenewalDatePicker.IsEnabled = false;
        NotesBox.IsEnabled = false;
        AutoRenewSwitch.IsEnabled = false;
        ActiveSwitch.IsEnabled = false;
        AddSubscriptionButton.IsEnabled = false;
        ClearAllButton.IsEnabled = false;
        SubscriptionsList.IsEnabled = false;
        ShowMessage("Unable to load or save subscriptions", exception.Message, InfoBarSeverity.Error);
    }

    private void ShowMessage(string title, string message, InfoBarSeverity severity)
    {
        StatusBar.Title = title;
        StatusBar.Message = message;
        StatusBar.Severity = severity;
        StatusBar.ShowForAction();
    }
}
