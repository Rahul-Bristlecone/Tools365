using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Tools365.Education;
using Tools365.Education.GpaCalculator;
using Tools365.Education.IndianHistoryTimeline;
using Tools365.Education.NeetScoreCalculator;
using Tools365.Education.RadixConverter;
using Tools365.Education.SpaceMissionTimeline;
using Tools365.Education.UnitsConverter;
using Tools365.Business;
using Tools365.Business.SerialNumberGenerator;
using Tools365.Business.ProductSkuGenerator;
using Tools365.Business.CncFeedSpeedCalculator;
using Tools365.Business.PurchaseOrderGenerator;
using Tools365.Business.BusinessDocumentGenerator;
using Tools365.Business.FormatValidator;
using Tools365.Family;
using Tools365.Family.CookingRandomiser;
using Tools365.Family.ElectricityCostEstimator;
using Tools365.Family.FuelCostCalculator;
using Tools365.Family.NakshatraCalculator;
using Tools365.Family.RoomAreaVolumeCalculator;
using Tools365.Family.SolarPanelOutputEstimator;
using Tools365.Family.TripPackingChecklist;
using Tools365.Family.VaccinationReminder;
using Tools365.Family.ApplianceWarrantyTracker;
using Tools365.Family.SubscriptionTracker;
using Tools365.Family.VikramSamvatConverter;
using Tools365.Finance;
using Tools365.Health;
using Tools365.Health.BodyFatCalculator;
using Tools365.Health.IdealWeightCalculator;
using Tools365.Health.OvulationPeriodTracker;
using Tools365.Technology;
using Tools365.Technology.ApiResponseTimeCalculator;
using Tools365.Technology.CidrCalculator;
using Tools365.Technology.CronExpressionGenerator;
using Tools365.Technology.CurlGenerator;
using Tools365.Technology.DbConnectionStringGenerator;
using Tools365.Technology.JwtDecoder;
using Tools365.Technology.SslCertificateChecker;
using Tools365.Technology.TlsCertificateGenerator;
using Tools365.Technology.YamlJsonConverter;
using Tools365.Utility;
using Tools365.Utility.AgeCalculator;

namespace Tools365.Pages;

public sealed partial class CategoryPage : Page
{
    private readonly System.Collections.ObjectModel.ObservableCollection<ToolCard> _home = [];
    private readonly Dictionary<ToolCard, PinnedToolWidgetWindow> _widgets = new();
    private readonly CardPreferences _preferences;
    private readonly string _preferencesPath = AppContext.GetData("Tools365.TrackerDirectory") is string testDirectory
        ? Path.Combine(testDirectory, $"cards-{Environment.GetEnvironmentVariable("TOOLS365_TEST_ID")}.json")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Tools365", "cards.json");
    internal bool HasStars => _home.Count > 0;
    internal ThemePreference PreferredTheme
    {
        get => _preferences.Theme;
        set
        {
            _preferences.Theme = value;
            SavePreferences();
        }
    }
    internal bool UseAcrylic
    {
        get => _preferences.UseAcrylic;
        set
        {
            _preferences.UseAcrylic = value;
            SavePreferences();
        }
    }
    internal bool StartOnHome
    {
        get => _preferences.StartOnHome;
        set
        {
            _preferences.StartOnHome = value;
            SavePreferences();
        }
    }
    internal bool HasWidgets => _widgets.Count > 0;
    internal event Action? LastWidgetClosed;
    private readonly Dictionary<string, IReadOnlyList<ToolCard>> _catalog = new();
    private readonly Dictionary<string, ScrollViewer> _views = new();
    private readonly Dictionary<ToolCard, ContentPresenter> _searchResults = new();
    private readonly Queue<(ToolCard Card, int Index)> _pendingResults = new();
    private bool _batchQueued;
    private readonly DataTemplate _cardTemplate;
    private ScrollViewer? _activeView;
    private ToolCard[]? _allCards;
    public bool IsGlobalSearch => _activeView == SearchView;
    private BmiCalculatorWindow? _bmiWindow;
    private BodyFatCalculatorWindow? _bodyFatCalculatorWindow;
    private IdealWeightCalculatorWindow? _idealWeightCalculatorWindow;
    private OvulationPeriodTrackerWindow? _ovulationPeriodTrackerWindow;
    private AgeCalculatorWindow? _ageCalculatorWindow;
    private CagrCalculatorWindow? _cagrCalculatorWindow;
    private EpfCalculatorWindow? _epfCalculatorWindow;
    private GstCalculatorWindow? _gstCalculatorWindow;
    private GpaCalculatorWindow? _gpaCalculatorWindow;
    private UnitsConverterWindow? _unitsConverterWindow;
    private RadixConverterWindow? _radixConverterWindow;
    private NeetScoreCalculatorWindow? _neetScoreCalculatorWindow;
    private IndianHistoryTimelineWindow? _indianHistoryTimelineWindow;
    private SpaceMissionTimelineWindow? _spaceMissionTimelineWindow;
    private ElectricityCostEstimatorWindow? _electricityCostEstimatorWindow;
    private FuelCostCalculatorWindow? _fuelCostCalculatorWindow;
    private SolarPanelOutputEstimatorWindow? _solarPanelOutputEstimatorWindow;
    private VikramSamvatConverterWindow? _vikramSamvatConverterWindow;
    private CookingRandomiserWindow? _cookingRandomiserWindow;
    private TripPackingChecklistWindow? _tripPackingChecklistWindow;
    private VaccinationReminderWindow? _vaccinationReminderWindow;
    private ApplianceWarrantyTrackerWindow? _applianceWarrantyTrackerWindow;
    private SubscriptionTrackerWindow? _subscriptionTrackerWindow;
    private NakshatraCalculatorWindow? _nakshatraCalculatorWindow;
    private RoomAreaVolumeCalculatorWindow? _roomAreaVolumeCalculatorWindow;
    private KubernetesResourceCalculatorWindow? _kubernetesCalculatorWindow;
    private CidrCalculatorWindow? _cidrCalculatorWindow;
    private YamlJsonConverterWindow? _yamlJsonConverterWindow;
    private CronExpressionGeneratorWindow? _cronExpressionGeneratorWindow;
    private DbConnectionStringGeneratorWindow? _dbConnectionStringGeneratorWindow;
    private ApiResponseTimeCalculatorWindow? _apiResponseTimeCalculatorWindow;
    private CurlGeneratorWindow? _curlGeneratorWindow;
    private TlsCertificateGeneratorWindow? _tlsCertificateGeneratorWindow;
    private JwtDecoderWindow? _jwtDecoderWindow;
    private SslCertificateCheckerWindow? _sslCertificateCheckerWindow;
    private SerialNumberGeneratorWindow? _serialNumberGeneratorWindow;
    private ProductSkuGeneratorWindow? _productSkuGeneratorWindow;
    private CncFeedSpeedCalculatorWindow? _cncFeedSpeedCalculatorWindow;
    private PurchaseOrderGeneratorWindow? _purchaseOrderGeneratorWindow;
    private BusinessDocumentGeneratorWindow? _quotationMakerWindow;
    private BusinessDocumentGeneratorWindow? _invoiceMakerWindow;
    private BusinessFormatValidatorWindow? _businessFormatValidatorWindow;

    public CategoryPage()
    {
        InitializeComponent();
        _cardTemplate = (DataTemplate)Resources["ToolCardTemplate"];
        try
        {
            _preferences = CardPreferences.Load(_preferencesPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            _preferences = new();
            SaveError.Message = "Could not load your starred and pinned cards.";
            Loaded += (_, _) => SaveError.ShowForAction();
        }

        if (_preferences.Stars.Count > 0 || _preferences.Pins.Count > 0)
        {
            _allCards = GetAllCards();
            _preferences.MatchCatalogTitles(_allCards.Select(card => card.Title));
            foreach (var title in _preferences.Stars)
            {
                if (_allCards.FirstOrDefault(c => c.Title == title) is { IsStarred: false } card)
                {
                    card.IsStarred = true;
                    _home.Add(card);
                }
            }
            Loaded += RestoreWidgets;
        }
    }

    private void RestoreWidgets(object sender, RoutedEventArgs args)
    {
        Loaded -= RestoreWidgets;
        foreach (var card in _allCards!)
        {
            if (_preferences.Pins.TryGetValue(card.Title, out var position))
                ShowWidget(card, position);
        }
    }

    public void ShowCategory(string category)
    {
        // Build each category once, on demand. Collapsed views retain their templates
        // and scroll positions without participating in subsequent layout passes.
        if (!_views.TryGetValue(category, out var view))
        {
            view = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = new ItemsControl
                {
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    ItemsPanel = (ItemsPanelTemplate)Resources["CategoryPanelTemplate"],
                    ItemTemplate = _cardTemplate,
                    ItemsSource = category == "Home" ? _home : GetCards(category)
                }
            };
            _views.Add(category, view);
            CardViews.Children.Add(view);
        }

        EmptyState.Text = "Star a tool in any category to see it here.";
        EmptyState.Visibility = category == "Home" && !HasStars ? Visibility.Visible : Visibility.Collapsed;
        ShowView(view);
    }

    private void ShowView(ScrollViewer view)
    {
        if (_activeView == view)
            return;

        if (_activeView != null)
        {
            if (_activeView == SearchView)
                _pendingResults.Clear();
            _activeView.Loaded -= OnViewLoaded;
            _activeView.Visibility = Visibility.Collapsed;
        }
        _activeView = view;
        view.Visibility = Visibility.Visible;
        if (view.IsLoaded)
            ToolWindowLayout.AnimateEntrance(view);
        else
            view.Loaded += OnViewLoaded;
    }

    private void OnViewLoaded(object sender, RoutedEventArgs args)
    {
        var view = (ScrollViewer)sender;
        view.Loaded -= OnViewLoaded;
        if (view == _activeView)
            ToolWindowLayout.AnimateEntrance(view);
    }

    public void UpdateGlobalSearch(string searchText)
    {
        _allCards ??= GetAllCards();
        // Replace unfinished work on every edit. The insertion index counts
        // both cached presenters and earlier matches still in the queue.
        _pendingResults.Clear();
        int index = 0;
        bool found = false;
        foreach (var card in _allCards)
        {
            bool match = MatchesSearch(card, searchText);
            found |= match;
            if (!_searchResults.TryGetValue(card, out var presenter))
            {
                if (!match)
                    continue;
                _pendingResults.Enqueue((card, index));
            }
            else if ((presenter.Visibility == Visibility.Visible) != match)
            {
                presenter.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
            }
            index++;
        }
        if (SearchView.VerticalOffset > 0)
            SearchView.ChangeView(null, 0, null, true);
        EmptyState.Text = "No matching tools found.";
        EmptyState.Visibility = found ? Visibility.Collapsed : Visibility.Visible;
        ShowView(SearchView);
        AddSearchResults();
    }

    private void AddSearchResults()
    {
        // Two full rows at the widest layout. Yield to input and layout between
        // batches so a single keystroke cannot build the entire catalog at once.
        for (int i = 0; i < 6 && _pendingResults.TryDequeue(out var result); i++)
        {
            var presenter = new ContentPresenter
            {
                Content = result.Card,
                ContentTemplate = _cardTemplate,
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            };
            _searchResults.Add(result.Card, presenter);
            SearchCards.Children.Insert(result.Index, presenter);
        }

        if (_pendingResults.Count > 0 && !_batchQueued)
            _batchQueued = DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
            {
                _batchQueued = false;
                AddSearchResults();
            });
    }

    private static bool MatchesSearch(ToolCard card, string searchText)
    {
        if (card.Title.Contains(searchText, StringComparison.OrdinalIgnoreCase)
            || card.Description.Contains(searchText, StringComparison.OrdinalIgnoreCase))
            return true;

        foreach (var subCard in card.SubCards)
            if (subCard.Title.Contains(searchText, StringComparison.OrdinalIgnoreCase)
                || subCard.Description.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    private void ToolCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: ToolCard card })
            return;

        // Let the current input event finish, without waiting for a render callback.
        DispatcherQueue.TryEnqueue(() =>
        {
            if (IsLoaded)
                OpenCard(card);
        });
    }

    private readonly Dictionary<string, Window> _toolWindows = new();

    private void OpenCard(ToolCard card)
    {
        void OpenTool(Window window) => ToolWindowLayout.Activate(window, card.AccentBrush);

        if (_toolWindows.TryGetValue(card.Title, out var existing))
        {
            OpenTool(existing);
            return;
        }

        Window? tool = card.Title switch
        {
            "Gratuity Calculator" => new GratuityCalculatorWindow(),
            "Road Trip Calculator" => new RoadTripCalculatorWindow(),
            "Petrol vs EV Cost Comparator" => new VehicleCostComparatorWindow(),
            "Text Difference Checker" => new TextDifferenceCheckerWindow(),
            "QR Code Generator" => new QrCodeGeneratorWindow(),
            "Image Size Converter" => new ImageSizeConverterWindow(),
            _ => null
        };
        if (tool != null)
        {
            _toolWindows.Add(card.Title, tool);
            tool.Closed += (_, _) => _toolWindows.Remove(card.Title);
            OpenTool(tool);
            return;
        }

        if (card.IsKubernetesCalculator)
        {
            if (_kubernetesCalculatorWindow is null)
            {
                _kubernetesCalculatorWindow = new KubernetesResourceCalculatorWindow(card.SubCards);
                _kubernetesCalculatorWindow.Closed += (_, _) => _kubernetesCalculatorWindow = null;
            }

            OpenTool(_kubernetesCalculatorWindow);
            return;
        }

        if (card.Title == "CIDR Calculator")
        {
            if (_cidrCalculatorWindow is null)
            {
                _cidrCalculatorWindow = new CidrCalculatorWindow();
                _cidrCalculatorWindow.Closed += CidrCalculatorWindow_Closed;
            }

            OpenTool(_cidrCalculatorWindow);
            return;
        }

        if (card.Title == "API Response Time Calculator")
        {
            if (_apiResponseTimeCalculatorWindow is null)
            {
                _apiResponseTimeCalculatorWindow = new ApiResponseTimeCalculatorWindow();
                _apiResponseTimeCalculatorWindow.Closed += ApiResponseTimeCalculatorWindow_Closed;
            }

            OpenTool(_apiResponseTimeCalculatorWindow);
            return;
        }

        if (card.Title == "CURL Generator")
        {
            if (_curlGeneratorWindow is null)
            {
                _curlGeneratorWindow = new CurlGeneratorWindow();
                _curlGeneratorWindow.Closed += CurlGeneratorWindow_Closed;
            }

            OpenTool(_curlGeneratorWindow);
            return;
        }

        if (card.Title == "TLS Certificate Generator")
        {
            if (_tlsCertificateGeneratorWindow is null)
            {
                _tlsCertificateGeneratorWindow = new TlsCertificateGeneratorWindow();
                _tlsCertificateGeneratorWindow.Closed += TlsCertificateGeneratorWindow_Closed;
            }

            OpenTool(_tlsCertificateGeneratorWindow);
            return;
        }

        if (card.Title == "JWT Decoder")
        {
            if (_jwtDecoderWindow is null)
            {
                _jwtDecoderWindow = new JwtDecoderWindow();
                _jwtDecoderWindow.Closed += JwtDecoderWindow_Closed;
            }

            OpenTool(_jwtDecoderWindow);
            return;
        }

        if (card.Title == "SSL Certificate Checker")
        {
            if (_sslCertificateCheckerWindow is null)
            {
                _sslCertificateCheckerWindow = new SslCertificateCheckerWindow();
                _sslCertificateCheckerWindow.Closed += SslCertificateCheckerWindow_Closed;
            }

            OpenTool(_sslCertificateCheckerWindow);
            return;
        }

        if (card.Title == "Serial Number Generator")
        {
            if (_serialNumberGeneratorWindow is null)
            {
                _serialNumberGeneratorWindow = new SerialNumberGeneratorWindow();
                _serialNumberGeneratorWindow.Closed += SerialNumberGeneratorWindow_Closed;
            }

            OpenTool(_serialNumberGeneratorWindow);
            return;
        }

        if (card.Title == "Product SKU Generator")
        {
            if (_productSkuGeneratorWindow is null)
            {
                _productSkuGeneratorWindow = new ProductSkuGeneratorWindow();
                _productSkuGeneratorWindow.Closed += ProductSkuGeneratorWindow_Closed;
            }

            OpenTool(_productSkuGeneratorWindow);
            return;
        }

        if (card.Title == "CNC Feed And Speed Calculator")
        {
            if (_cncFeedSpeedCalculatorWindow is null)
            {
                _cncFeedSpeedCalculatorWindow = new CncFeedSpeedCalculatorWindow();
                _cncFeedSpeedCalculatorWindow.Closed += CncFeedSpeedCalculatorWindow_Closed;
            }

            OpenTool(_cncFeedSpeedCalculatorWindow);
            return;
        }

        if (card.Title == "PO Generator")
        {
            if (_purchaseOrderGeneratorWindow is null)
            {
                _purchaseOrderGeneratorWindow = new PurchaseOrderGeneratorWindow();
                _purchaseOrderGeneratorWindow.Closed += PurchaseOrderGeneratorWindow_Closed;
            }

            OpenTool(_purchaseOrderGeneratorWindow);
            return;
        }

        if (card.Title == "Quotation Maker")
        {
            if (_quotationMakerWindow is null)
            {
                _quotationMakerWindow = new BusinessDocumentGeneratorWindow(BusinessDocumentType.Quotation);
                _quotationMakerWindow.Closed += QuotationMakerWindow_Closed;
            }

            OpenTool(_quotationMakerWindow);
            return;
        }

        if (card.Title == "Invoice Maker")
        {
            if (_invoiceMakerWindow is null)
            {
                _invoiceMakerWindow = new BusinessDocumentGeneratorWindow(BusinessDocumentType.Invoice);
                _invoiceMakerWindow.Closed += InvoiceMakerWindow_Closed;
            }

            OpenTool(_invoiceMakerWindow);
            return;
        }

        if (card.Title == "Format Validator - Documents")
        {
            if (_businessFormatValidatorWindow is null)
            {
                _businessFormatValidatorWindow = new BusinessFormatValidatorWindow();
                _businessFormatValidatorWindow.Closed += BusinessFormatValidatorWindow_Closed;
            }

            OpenTool(_businessFormatValidatorWindow);
            return;
        }

        if (card.Title == "DB Connection String Generator")
        {
            if (_dbConnectionStringGeneratorWindow is null)
            {
                _dbConnectionStringGeneratorWindow = new DbConnectionStringGeneratorWindow();
                _dbConnectionStringGeneratorWindow.Closed += DbConnectionStringGeneratorWindow_Closed;
            }

            OpenTool(_dbConnectionStringGeneratorWindow);
            return;
        }

        if (card.Title == "Cron Expression Generator")
        {
            if (_cronExpressionGeneratorWindow is null)
            {
                _cronExpressionGeneratorWindow = new CronExpressionGeneratorWindow();
                _cronExpressionGeneratorWindow.Closed += CronExpressionGeneratorWindow_Closed;
            }

            OpenTool(_cronExpressionGeneratorWindow);
            return;
        }

        if (card.IsConverter)
        {
            if (_yamlJsonConverterWindow is null)
            {
                _yamlJsonConverterWindow = new YamlJsonConverterWindow();
                _yamlJsonConverterWindow.Closed += YamlJsonConverterWindow_Closed;
            }

            _yamlJsonConverterWindow.SetSourceFormat(card.SourceFormat);
            OpenTool(_yamlJsonConverterWindow);
            return;
        }

        if (card.Title == "BMI Calculator")
        {
            if (_bmiWindow is null)
            {
                _bmiWindow = new BmiCalculatorWindow();
                _bmiWindow.Closed += BmiWindow_Closed;
            }

            OpenTool(_bmiWindow);
        }
        else if (card.Title == "Body Fat Calculator")
        {
            if (_bodyFatCalculatorWindow is null)
            {
                _bodyFatCalculatorWindow = new BodyFatCalculatorWindow();
                _bodyFatCalculatorWindow.Closed += BodyFatCalculatorWindow_Closed;
            }

            OpenTool(_bodyFatCalculatorWindow);
        }
        else if (card.Title == "Ideal Weight Calculator")
        {
            if (_idealWeightCalculatorWindow is null)
            {
                _idealWeightCalculatorWindow = new IdealWeightCalculatorWindow();
                _idealWeightCalculatorWindow.Closed += IdealWeightCalculatorWindow_Closed;
            }

            OpenTool(_idealWeightCalculatorWindow);
        }
        else if (card.Title == "Ovulation | Period Tracker")
        {
            if (_ovulationPeriodTrackerWindow is null)
            {
                _ovulationPeriodTrackerWindow = new OvulationPeriodTrackerWindow();
                _ovulationPeriodTrackerWindow.Closed += OvulationPeriodTrackerWindow_Closed;
            }

            OpenTool(_ovulationPeriodTrackerWindow);
        }
        else if (card.Title == "Age Calculator")
        {
            if (_ageCalculatorWindow is null)
            {
                _ageCalculatorWindow = new AgeCalculatorWindow();
                _ageCalculatorWindow.Closed += AgeCalculatorWindow_Closed;
            }

            OpenTool(_ageCalculatorWindow);
        }
        else if (card.Title == "CAGR Calculator")
        {
            if (_cagrCalculatorWindow is null)
            {
                _cagrCalculatorWindow = new CagrCalculatorWindow();
                _cagrCalculatorWindow.Closed += CagrCalculatorWindow_Closed;
            }

            OpenTool(_cagrCalculatorWindow);
        }
        else if (card.Title == "EPF Calculator")
        {
            if (_epfCalculatorWindow is null)
            {
                _epfCalculatorWindow = new EpfCalculatorWindow();
                _epfCalculatorWindow.Closed += EpfCalculatorWindow_Closed;
            }

            OpenTool(_epfCalculatorWindow);
        }
        else if (card.Title == "GST Calculator")
        {
            if (_gstCalculatorWindow is null)
            {
                _gstCalculatorWindow = new GstCalculatorWindow();
                _gstCalculatorWindow.Closed += GstCalculatorWindow_Closed;
            }

            OpenTool(_gstCalculatorWindow);
        }
        else if (card.Title == "GPA Calculator")
        {
            if (_gpaCalculatorWindow is null)
            {
                _gpaCalculatorWindow = new GpaCalculatorWindow();
                _gpaCalculatorWindow.Closed += GpaCalculatorWindow_Closed;
            }

            OpenTool(_gpaCalculatorWindow);
        }
        else if (card.Title == "Units Converter")
        {
            if (_unitsConverterWindow is null)
            {
                _unitsConverterWindow = new UnitsConverterWindow();
                _unitsConverterWindow.Closed += UnitsConverterWindow_Closed;
            }

            OpenTool(_unitsConverterWindow);
        }
        else if (card.Title == "Radix (Base) Converter")
        {
            if (_radixConverterWindow is null)
            {
                _radixConverterWindow = new RadixConverterWindow();
                _radixConverterWindow.Closed += RadixConverterWindow_Closed;
            }

            OpenTool(_radixConverterWindow);
        }
        else if (card.Title == "NEET Score Calculator")
        {
            if (_neetScoreCalculatorWindow is null)
            {
                _neetScoreCalculatorWindow = new NeetScoreCalculatorWindow();
                _neetScoreCalculatorWindow.Closed += NeetScoreCalculatorWindow_Closed;
            }

            OpenTool(_neetScoreCalculatorWindow);
        }
        else if (card.Title == "Indian History Timeline")
        {
            if (_indianHistoryTimelineWindow is null)
            {
                _indianHistoryTimelineWindow = new IndianHistoryTimelineWindow();
                _indianHistoryTimelineWindow.Closed += IndianHistoryTimelineWindow_Closed;
            }

            OpenTool(_indianHistoryTimelineWindow);
        }
        else if (card.Title == "ISRO And Space Mission Timeline")
        {
            if (_spaceMissionTimelineWindow is null)
            {
                _spaceMissionTimelineWindow = new SpaceMissionTimelineWindow();
                _spaceMissionTimelineWindow.Closed += SpaceMissionTimelineWindow_Closed;
            }

            OpenTool(_spaceMissionTimelineWindow);
        }
        else if (card.Title == "Electricity Cost Estimator")
        {
            if (_electricityCostEstimatorWindow is null)
            {
                _electricityCostEstimatorWindow = new ElectricityCostEstimatorWindow();
                _electricityCostEstimatorWindow.Closed += ElectricityCostEstimatorWindow_Closed;
            }

            OpenTool(_electricityCostEstimatorWindow);
        }
        else if (card.Title == "Fuel Cost Calculator")
        {
            if (_fuelCostCalculatorWindow is null)
            {
                _fuelCostCalculatorWindow = new FuelCostCalculatorWindow();
                _fuelCostCalculatorWindow.Closed += FuelCostCalculatorWindow_Closed;
            }

            OpenTool(_fuelCostCalculatorWindow);
        }
        else if (card.Title == "Solar Panel Output Estimator")
        {
            if (_solarPanelOutputEstimatorWindow is null)
            {
                _solarPanelOutputEstimatorWindow = new SolarPanelOutputEstimatorWindow();
                _solarPanelOutputEstimatorWindow.Closed += SolarPanelOutputEstimatorWindow_Closed;
            }

            OpenTool(_solarPanelOutputEstimatorWindow);
        }
        else if (card.Title == "Vikram Samvat Converter")
        {
            if (_vikramSamvatConverterWindow is null)
            {
                _vikramSamvatConverterWindow = new VikramSamvatConverterWindow();
                _vikramSamvatConverterWindow.Closed += VikramSamvatConverterWindow_Closed;
            }

            OpenTool(_vikramSamvatConverterWindow);
        }
        else if (card.Title == "Cooking Randomiser")
        {
            if (_cookingRandomiserWindow is null)
            {
                _cookingRandomiserWindow = new CookingRandomiserWindow();
                _cookingRandomiserWindow.Closed += CookingRandomiserWindow_Closed;
            }

            OpenTool(_cookingRandomiserWindow);
        }
        else if (card.Title == "Trip Packing Checklist")
        {
            if (_tripPackingChecklistWindow is null)
            {
                _tripPackingChecklistWindow = new TripPackingChecklistWindow();
                _tripPackingChecklistWindow.Closed += TripPackingChecklistWindow_Closed;
            }

            OpenTool(_tripPackingChecklistWindow);
        }
        else if (card.Title == "Vaccination Tracker")
        {
            if (_vaccinationReminderWindow is null)
            {
                _vaccinationReminderWindow = new VaccinationReminderWindow();
                _vaccinationReminderWindow.Closed += VaccinationReminderWindow_Closed;
            }

            OpenTool(_vaccinationReminderWindow);
        }
        else if (card.Title == "Appliance Warranty Tracker")
        {
            if (_applianceWarrantyTrackerWindow is null)
            {
                _applianceWarrantyTrackerWindow = new ApplianceWarrantyTrackerWindow();
                _applianceWarrantyTrackerWindow.Closed += ApplianceWarrantyTrackerWindow_Closed;
            }

            OpenTool(_applianceWarrantyTrackerWindow);
        }
        else if (card.Title == "Subscription Tracker")
        {
            if (_subscriptionTrackerWindow is null)
            {
                _subscriptionTrackerWindow = new SubscriptionTrackerWindow();
                _subscriptionTrackerWindow.Closed += SubscriptionTrackerWindow_Closed;
            }

            OpenTool(_subscriptionTrackerWindow);
        }
        else if (card.Title == "Nakshatra Calculator")
        {
            if (_nakshatraCalculatorWindow is null)
            {
                _nakshatraCalculatorWindow = new NakshatraCalculatorWindow();
                _nakshatraCalculatorWindow.Closed += NakshatraCalculatorWindow_Closed;
            }

            OpenTool(_nakshatraCalculatorWindow);
        }
        else if (card.Title == "Room Area & Volume Calculator")
        {
            if (_roomAreaVolumeCalculatorWindow is null)
            {
                _roomAreaVolumeCalculatorWindow = new RoomAreaVolumeCalculatorWindow();
                _roomAreaVolumeCalculatorWindow.Closed += RoomAreaVolumeCalculatorWindow_Closed;
            }

            OpenTool(_roomAreaVolumeCalculatorWindow);
        }
    }

    private void BmiWindow_Closed(object sender, WindowEventArgs e) =>
        _bmiWindow = null;

    private void BodyFatCalculatorWindow_Closed(object sender, WindowEventArgs e) =>
        _bodyFatCalculatorWindow = null;

    private void IdealWeightCalculatorWindow_Closed(object sender, WindowEventArgs e) =>
        _idealWeightCalculatorWindow = null;

    private void OvulationPeriodTrackerWindow_Closed(object sender, WindowEventArgs e) =>
        _ovulationPeriodTrackerWindow = null;

    private void AgeCalculatorWindow_Closed(object sender, WindowEventArgs e) =>
        _ageCalculatorWindow = null;

    private void CagrCalculatorWindow_Closed(object sender, WindowEventArgs e) =>
        _cagrCalculatorWindow = null;

    private void EpfCalculatorWindow_Closed(object sender, WindowEventArgs e) =>
        _epfCalculatorWindow = null;

    private void GstCalculatorWindow_Closed(object sender, WindowEventArgs e) =>
        _gstCalculatorWindow = null;

    private void GpaCalculatorWindow_Closed(object sender, WindowEventArgs e) =>
        _gpaCalculatorWindow = null;

    private void UnitsConverterWindow_Closed(object sender, WindowEventArgs e) =>
        _unitsConverterWindow = null;

    private void RadixConverterWindow_Closed(object sender, WindowEventArgs e) =>
        _radixConverterWindow = null;

    private void NeetScoreCalculatorWindow_Closed(object sender, WindowEventArgs e) =>
        _neetScoreCalculatorWindow = null;

    private void IndianHistoryTimelineWindow_Closed(object sender, WindowEventArgs e) =>
        _indianHistoryTimelineWindow = null;

    private void SpaceMissionTimelineWindow_Closed(object sender, WindowEventArgs e) =>
        _spaceMissionTimelineWindow = null;

    private void ElectricityCostEstimatorWindow_Closed(object sender, WindowEventArgs e) =>
        _electricityCostEstimatorWindow = null;

    private void FuelCostCalculatorWindow_Closed(object sender, WindowEventArgs e) =>
        _fuelCostCalculatorWindow = null;

    private void SolarPanelOutputEstimatorWindow_Closed(object sender, WindowEventArgs e) =>
        _solarPanelOutputEstimatorWindow = null;

    private void VikramSamvatConverterWindow_Closed(object sender, WindowEventArgs e) =>
        _vikramSamvatConverterWindow = null;

    private void CookingRandomiserWindow_Closed(object sender, WindowEventArgs e) =>
        _cookingRandomiserWindow = null;

    private void TripPackingChecklistWindow_Closed(object sender, WindowEventArgs e) =>
        _tripPackingChecklistWindow = null;

    private void VaccinationReminderWindow_Closed(object sender, WindowEventArgs e) =>
        _vaccinationReminderWindow = null;

    private void ApplianceWarrantyTrackerWindow_Closed(object sender, WindowEventArgs e) =>
        _applianceWarrantyTrackerWindow = null;

    private void SubscriptionTrackerWindow_Closed(object sender, WindowEventArgs e) =>
        _subscriptionTrackerWindow = null;

    private void NakshatraCalculatorWindow_Closed(object sender, WindowEventArgs e) =>
        _nakshatraCalculatorWindow = null;

    private void RoomAreaVolumeCalculatorWindow_Closed(object sender, WindowEventArgs e) =>
        _roomAreaVolumeCalculatorWindow = null;

    private void YamlJsonConverterWindow_Closed(object sender, WindowEventArgs e) =>
        _yamlJsonConverterWindow = null;

    private void CronExpressionGeneratorWindow_Closed(object sender, WindowEventArgs e) =>
        _cronExpressionGeneratorWindow = null;

    private void DbConnectionStringGeneratorWindow_Closed(object sender, WindowEventArgs e) =>
        _dbConnectionStringGeneratorWindow = null;

    private void ApiResponseTimeCalculatorWindow_Closed(object sender, WindowEventArgs e) =>
        _apiResponseTimeCalculatorWindow = null;

    private void CidrCalculatorWindow_Closed(object sender, WindowEventArgs e) =>
        _cidrCalculatorWindow = null;

    private void CurlGeneratorWindow_Closed(object sender, WindowEventArgs e) =>
        _curlGeneratorWindow = null;

    private void TlsCertificateGeneratorWindow_Closed(object sender, WindowEventArgs e) =>
        _tlsCertificateGeneratorWindow = null;

    private void JwtDecoderWindow_Closed(object sender, WindowEventArgs e) =>
        _jwtDecoderWindow = null;

    private void SslCertificateCheckerWindow_Closed(object sender, WindowEventArgs e) =>
        _sslCertificateCheckerWindow = null;

    private void SerialNumberGeneratorWindow_Closed(object sender, WindowEventArgs e) =>
        _serialNumberGeneratorWindow = null;

    private void ProductSkuGeneratorWindow_Closed(object sender, WindowEventArgs e) =>
        _productSkuGeneratorWindow = null;

    private void CncFeedSpeedCalculatorWindow_Closed(object sender, WindowEventArgs e) =>
        _cncFeedSpeedCalculatorWindow = null;

    private void PurchaseOrderGeneratorWindow_Closed(object sender, WindowEventArgs e) =>
        _purchaseOrderGeneratorWindow = null;

    private void QuotationMakerWindow_Closed(object sender, WindowEventArgs e) =>
        _quotationMakerWindow = null;

    private void InvoiceMakerWindow_Closed(object sender, WindowEventArgs e) =>
        _invoiceMakerWindow = null;

    private void BusinessFormatValidatorWindow_Closed(object sender, WindowEventArgs e) =>
        _businessFormatValidatorWindow = null;

    private void ExchangeFormats_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: ToolCard card })
        {
            card.SwapFormats();
        }
    }

    private void StarButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ToolCard card })
            return;

        card.IsStarred = !card.IsStarred;
        if (card.IsStarred)
            _home.Add(card);
        else
            _home.Remove(card);

        if (!HasStars && _views.TryGetValue("Home", out var home) && home == _activeView)
            EmptyState.Visibility = Visibility.Visible;

        _preferences.Stars.Clear();
        _preferences.Stars.AddRange(_home.Select(c => c.Title));
        SavePreferences();
    }

    private void PinButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ToolCard card })
            return;

        if (card.IsPinned)
            Unpin(card);
        else
        {
            ShowWidget(card, null);
            SavePreferences();
        }
    }

    private void ShowWidget(ToolCard card, DesktopPosition? position)
    {
        var widget = new PinnedToolWidgetWindow(card);
        _widgets.Add(card, widget);
        card.IsPinned = true;
        widget.OpenRequested += () => ToolWindowLayout.LaunchFrom(widget, () => OpenCard(card));
        widget.UnpinRequested += () => Unpin(card);
        widget.PositionChanged += point =>
        {
            if (_preferences.Pins.ContainsKey(card.Title))
            {
                _preferences.Pins[card.Title] = point;
                SavePreferences();
            }
        };
        widget.Closed += (_, _) =>
        {
            _widgets.Remove(card);
            // The title-bar X dismisses this window for the session. Unpin removes it permanently.
            if (!HasWidgets)
                LastWidgetClosed?.Invoke();
        };
        widget.ShowCard(position, _widgets.Values.Where(w => w != widget));
        var point = widget.AppWindow.Position;
        _preferences.Pins[card.Title] = new(point.X, point.Y);
    }

    private void Unpin(ToolCard card)
    {
        _preferences.Pins.Remove(card.Title);
        card.IsPinned = false;
        if (_widgets.TryGetValue(card, out var widget))
            widget.Close();
        SavePreferences();
    }

    private void SavePreferences()
    {
        try
        {
            _preferences.Save(_preferencesPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (IsLoaded)
            {
                SaveError.Message = "Could not save your settings and card preferences.";
                SaveError.ShowForAction();
            }
        }
    }

    private IReadOnlyList<ToolCard> GetCards(string category)
    {
        if (_catalog.TryGetValue(category, out var cached))
            return cached;

        var cards = category switch
        {
            "Family" => FamilyToolCatalog.GetCards(),
            "Health" => HealthToolCatalog.GetCards(),
            "Finance" => FinanceToolCatalog.GetCards(),
            "Utility" => UtilityToolCatalog.GetCards(),
            "Education" => EducationToolCatalog.GetCards(),
            "Technology" => TechnologyToolCatalog.GetCards(),
            "Business" => BusinessToolCatalog.GetCards(),
            _ => Array.Empty<ToolCard>()
        };

        // Search combines categories, so each card carries its own accent into the tool window.
        var color = CategoryColorPalette.GetColor(category);
        foreach (var card in cards)
            card.AccentBrush.Color = color;

        _catalog.Add(category, cards);
        return cards;
    }

    private ToolCard[] GetAllCards()
    {
        return new[] { "Family", "Health", "Finance", "Utility", "Education", "Technology", "Business" }
            .SelectMany(GetCards)
            .ToArray();
    }
}
