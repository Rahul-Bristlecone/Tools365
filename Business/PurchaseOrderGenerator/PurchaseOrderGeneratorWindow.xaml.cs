using System.Globalization;
using System.Text;
using Microsoft.Windows.Storage.Pickers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Windows.ApplicationModel.DataTransfer;

namespace Tools365.Business.PurchaseOrderGenerator;

public sealed partial class PurchaseOrderGeneratorWindow : Window
{
    private int _lineItemCount;
    private string _document = string.Empty;
    private PurchaseOrderFormat Format => (PurchaseOrderFormat)FormatBox.SelectedIndex;

    public PurchaseOrderGeneratorWindow()
    {
        InitializeComponent();
        ToolWindowLayout.Initialize(this, 880, 1040);
        OrderDatePicker.Date = DateTimeOffset.Now.Date;
        PurchaseOrderNumberBox.Text = $"PO-{DateTime.Now:yyyyMMdd}-001";
        AddLineItem();

        PurchaseOrderNumberBox.TextChanging += SettingsChanged;
        SupplierBox.TextChanging += SettingsChanged;
        BuyerBox.TextChanging += SettingsChanged;
        CurrencyComboBox.SelectionChanged += SettingsChanged;
        OrderDatePicker.DateChanged += SettingsChanged;
        DeliveryDatePicker.DateChanged += SettingsChanged;
        TaxRateBox.ValueChanged += SettingsChanged;
        SenderBox.TextChanging += SettingsChanged;
        RecipientBox.TextChanging += SettingsChanged;
        TestInterchangeBox.Click += (_, _) => ClearResult();
        FormatBox.SelectionChanged += (_, _) =>
        {
            bool x12 = Format == PurchaseOrderFormat.X12;
            EdiOptions.Visibility = x12 || Format == PurchaseOrderFormat.Edifact ? Visibility.Visible : Visibility.Collapsed;
            TestInterchangeBox.Visibility = x12 ? Visibility.Visible : Visibility.Collapsed;
            EdiHint.Text = (x12 ? "ANSI X12 850 (004010) · Each (EA)" : "UN/EDIFACT ORDERS D.96A")
                + " · Enter both IDs for an interchange envelope or leave both blank for a standalone message.";
            if (_document.Length > 0)
                Generate();
            else
                ClearResult();
        };
    }

    private void AddLineButton_Click(object sender, RoutedEventArgs e)
    {
        if (_lineItemCount >= 100)
        {
            ShowValidation("A purchase order can contain up to 100 line items.");
            return;
        }

        AddLineItem();
        ClearResult();
    }

    private void GenerateButton_Click(object sender, RoutedEventArgs e) => Generate();

    private void Generate()
    {
        var lines = new List<PurchaseOrderLine>();
        foreach (var child in LineItemsPanel.Children)
        {
            if (child is not Grid row ||
                row.Children[0] is not TextBox descriptionBox ||
                row.Children[1] is not NumberBox quantityBox ||
                row.Children[2] is not NumberBox unitPriceBox)
            {
                continue;
            }

            lines.Add(new PurchaseOrderLine(descriptionBox.Text, quantityBox.Value, unitPriceBox.Value));
        }

        var result = PurchaseOrderBuilder.Build(
            PurchaseOrderNumberBox.Text,
            SupplierBox.Text,
            BuyerBox.Text,
            OrderDatePicker.Date,
            DeliveryDatePicker.Date,
            GetCurrencyCode(),
            TaxRateBox.Value,
            lines, Format, SenderBox.Text, RecipientBox.Text, TestInterchangeBox.IsChecked == true);

        if (!result.IsValid)
        {
            ShowValidation(result.ErrorMessage);
            return;
        }

        ValidationBar.IsOpen = false;
        _document = result.Document;
        OutputBox.Text = _document;
        TotalText.Text = $"{result.Total.ToString("N2", GetCurrencyCulture())} {GetCurrencyCode()}";
        CopyButton.IsEnabled = SaveButton.IsEnabled = true;
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        var package = new DataPackage();
        package.SetText(_document);
        Clipboard.SetContent(package);
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var format = Format;
        string content = _document;
        var (description, extension) = format switch
        {
            PurchaseOrderFormat.Json => ("JSON", ".json"),
            PurchaseOrderFormat.Xml => ("XML", ".xml"),
            PurchaseOrderFormat.Edifact => ("UN/EDIFACT", ".edi"),
            PurchaseOrderFormat.X12 => ("ANSI X12 850", ".edi"),
            _ => ("Plain text", ".txt")
        };
        SaveButton.IsEnabled = false;
        try
        {
            var number = PurchaseOrderNumberBox.Text.Trim();
            var picker = new FileSavePicker(AppWindow.Id)
            {
                SuggestedFileName = number.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
                    ? number : "PurchaseOrder"
            };
            picker.FileTypeChoices.Add(description, new[] { extension });
            var file = await picker.PickSaveFileAsync();
            if (file is null)
                return;

            // UNOC uses Latin-1. X12 is validated as ASCII and has the same bytes in UTF-8.
            var encoding = format == PurchaseOrderFormat.Edifact ? Encoding.Latin1 : new UTF8Encoding(false);
            await File.WriteAllTextAsync(file.Path, content, encoding);
            ValidationBar.Title = "Purchase order saved";
            ValidationBar.Message = Path.GetFileName(file.Path);
            ValidationBar.Severity = InfoBarSeverity.Success;
            ValidationBar.ShowForAction();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
            or System.Runtime.InteropServices.COMException)
        {
            ValidationBar.Title = "Unable to save purchase order";
            ValidationBar.Message = ex.Message;
            ValidationBar.Severity = InfoBarSeverity.Error;
            ValidationBar.ShowForAction();
        }
        finally
        {
            SaveButton.IsEnabled = _document.Length > 0;
        }
    }

    private void AddLineItem()
    {
        var row = new Grid { ColumnSpacing = 8 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var descriptionBox = new TextBox { PlaceholderText = "Item or service description" };
        AutomationProperties.SetName(descriptionBox, $"Line item {_lineItemCount + 1} description");
        Grid.SetColumn(descriptionBox, 0);

        var quantityBox = new NumberBox
        {
            Value = 1,
            Minimum = 0.01,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact
        };
        AutomationProperties.SetName(quantityBox, $"Line item {_lineItemCount + 1} quantity");
        Grid.SetColumn(quantityBox, 1);

        var unitPriceBox = new NumberBox
        {
            Value = 0,
            Minimum = 0,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact
        };
        AutomationProperties.SetName(unitPriceBox, $"Line item {_lineItemCount + 1} unit price");
        Grid.SetColumn(unitPriceBox, 2);

        var removeButton = new Button
        {
            Content = "Remove",
            IsEnabled = _lineItemCount > 0
        };
        AutomationProperties.SetName(removeButton, $"Remove line item {_lineItemCount + 1}");
        removeButton.Click += RemoveLineButton_Click;
        Grid.SetColumn(removeButton, 3);

        descriptionBox.TextChanging += SettingsChanged;
        quantityBox.ValueChanged += SettingsChanged;
        unitPriceBox.ValueChanged += SettingsChanged;
        row.Children.Add(descriptionBox);
        row.Children.Add(quantityBox);
        row.Children.Add(unitPriceBox);
        row.Children.Add(removeButton);
        LineItemsPanel.Children.Add(row);

        _lineItemCount++;
        UpdateRemoveButtons();
    }

    private void RemoveLineButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Parent is Grid row)
        {
            LineItemsPanel.Children.Remove(row);
            _lineItemCount--;
            UpdateRemoveButtons();
            ClearResult();
        }
    }

    private void UpdateRemoveButtons()
    {
        foreach (var child in LineItemsPanel.Children)
        {
            if (child is Grid row && row.Children[3] is Button removeButton)
            {
                removeButton.IsEnabled = _lineItemCount > 1;
            }
        }
    }

    // Invalidate synchronously so a queued TextChanged cannot erase a fresh preview.
    private void SettingsChanged(TextBox sender, TextBoxTextChangingEventArgs e) => ClearResult();

    private void SettingsChanged(object sender, SelectionChangedEventArgs e) => ClearResult();

    private void SettingsChanged(CalendarDatePicker sender, CalendarDatePickerDateChangedEventArgs args) => ClearResult();

    private void SettingsChanged(NumberBox sender, NumberBoxValueChangedEventArgs args) => ClearResult();

    private string GetCurrencyCode() =>
        CurrencyComboBox.SelectedIndex switch
        {
            0 => "INR",
            1 => "USD",
            2 => "EUR",
            3 => "GBP",
            _ => string.Empty
        };

    private CultureInfo GetCurrencyCulture() =>
        GetCurrencyCode() switch
        {
            "INR" => CultureInfo.GetCultureInfo("en-IN"),
            "EUR" => CultureInfo.GetCultureInfo("de-DE"),
            "GBP" => CultureInfo.GetCultureInfo("en-GB"),
            _ => CultureInfo.GetCultureInfo("en-US")
        };

    private void ClearResult()
    {
        _document = string.Empty;
        OutputBox.Text = string.Empty;
        TotalText.Text = "—";
        CopyButton.IsEnabled = SaveButton.IsEnabled = false;
        ValidationBar.IsOpen = false;
    }

    private void ShowValidation(string message)
    {
        ClearResult();
        ValidationBar.Severity = InfoBarSeverity.Warning;
        ValidationBar.Title = "Check the purchase order details";
        ValidationBar.Message = message;
        ValidationBar.ShowForAction();
    }
}
