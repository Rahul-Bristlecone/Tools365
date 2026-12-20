using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tools365.Pages;
using Windows.ApplicationModel.DataTransfer;

namespace Tools365.Technology;

public sealed partial class KubernetesResourceCalculatorWindow : Window
{
    private IReadOnlyDictionary<string, RecommendedInstance[]>? _instancesByCategory;
    private bool _closed;

    public KubernetesResourceCalculatorWindow(IReadOnlyList<ToolSubCard> subCards)
    {
        var catalog = Task.Run(LoadInstancesByCategory);
        InitializeComponent();
        KubernetesCards.ItemsSource = subCards;
        ToolWindowLayout.Initialize(this, 980, 860);
        Closed += (_, _) => _closed = true;
        _ = LoadCatalogAsync(catalog);
    }

    private void CalculateButton_Click(object sender, RoutedEventArgs e)
    {
        if (_instancesByCategory is null)
            _ = LoadCatalogAsync(Task.Run(LoadInstancesByCategory));
        else
            CalculateCapacity(_instancesByCategory);
    }

    private void CopyYamlButton_Click(object sender, RoutedEventArgs e)
    {
        var package = new DataPackage();
        package.SetText(YamlOutputBox.Text);
        Clipboard.SetContent(package);
    }

    private async Task LoadCatalogAsync(Task<IReadOnlyDictionary<string, RecommendedInstance[]>> catalog)
    {
        AnalyzeButton.IsEnabled = false;
        try
        {
            _instancesByCategory = await catalog;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            if (_closed)
                return;
            ValidationBar.Title = "Unable to load the instance catalog";
            ValidationBar.Message = "Restore AwsInstanceCatalog.json and select Analyze capacity to retry.";
            ValidationBar.ShowForAction();
            return;
        }
        finally
        {
            if (!_closed)
                AnalyzeButton.IsEnabled = true;
        }

        if (!_closed)
            CalculateCapacity(_instancesByCategory);
    }

    private void CalculateCapacity(IReadOnlyDictionary<string, RecommendedInstance[]> instances)
    {
        if (!TryReadInputs(out var input, out var error))
        {
            ValidationBar.Title = "Check the inputs";
            ValidationBar.Message = error;
            ValidationBar.ShowForAction();
            return;
        }

        ValidationBar.IsOpen = false;

        var cpuUtilization = input.CpuUsage / input.CpuRequest * 100;
        var memoryUtilization = input.MemoryUsage / input.MemoryRequest * 100;
        var currentRpsPerPod = input.CurrentRps / input.CurrentPods;
        var recommendedPeakPods = Math.Max(1, Math.Ceiling(input.PeakRps / currentRpsPerPod));
        var targetPods = input.TargetPods ?? recommendedPeakPods;
        var decision = GetDecision(cpuUtilization, memoryUtilization);
        var suggestedCpuRequest = GetSuggestedCpuRequest(input, decision);
        var suggestedMemoryRequest = GetSuggestedMemoryRequest(input, decision);
        var suggestedCpuLimit = RoundUpTo(suggestedCpuRequest * 2, 50);
        var suggestedMemoryLimit = RoundUpTo(suggestedMemoryRequest * 2, 128);
        var cpuCapacity = targetPods * input.CpuRequest / 1000;
        var memoryCapacity = targetPods * input.MemoryRequest / 1024;
        var bufferedCpu = Math.Ceiling(cpuCapacity * 1.25);
        var bufferedMemory = Math.Ceiling(memoryCapacity * 1.25);
        var selectedInstance = SelectInstance(instances, bufferedCpu, bufferedMemory);
        var nodesRequired = Math.Max(
            Math.Ceiling(bufferedCpu / selectedInstance.Vcpu),
            Math.Ceiling(bufferedMemory / selectedInstance.MemoryGiB));

        RecommendationTitleText.Text = decision.Title;
        AnalysisText.Text = $"CPU utilization: {cpuUtilization:0}%   Memory utilization: {memoryUtilization:0}%\n" +
            $"Current throughput: {currentRpsPerPod:0.##} RPS per pod.";
        ReasonText.Text = decision.Reason;
        ReplicaPlanText.Text = $"Current: {input.CurrentPods:0} pods\nPeak recommendation: {recommendedPeakPods:0} pods\n" +
            $"Capacity plan: {targetPods:0} pods";
        NodePlanText.Text = $"For {targetPods:0} pods: {cpuCapacity:0.##} vCPU, {memoryCapacity:0.##} GiB\n" +
            $"With 25% buffer: {bufferedCpu:0} vCPU, {bufferedMemory:0} GiB\n" +
            $"Recommended: {selectedInstance.Type} ({selectedInstance.Category})\n" +
            $"Nodes required: {nodesRequired:0}";
        YamlOutputBox.Text = $"resources:{Environment.NewLine}" +
            $"  requests:{Environment.NewLine}" +
            $"    cpu: {suggestedCpuRequest:0}m{Environment.NewLine}" +
            $"    memory: {FormatMemory(suggestedMemoryRequest)}{Environment.NewLine}" +
            $"  limits:{Environment.NewLine}" +
            $"    cpu: {suggestedCpuLimit:0}m{Environment.NewLine}" +
            $"    memory: {FormatMemory(suggestedMemoryLimit)}";
        CopyYamlButton.IsEnabled = true;
    }

    private bool TryReadInputs(out CapacityInput input, out string error)
    {
        input = new CapacityInput(CurrentPodsBox.Value, CpuRequestBox.Value, CpuUsageBox.Value, MemoryRequestBox.Value,
            MemoryUsageBox.Value, CurrentRpsBox.Value, PeakRpsBox.Value, TargetPodsBox.Value);

        if (double.IsNaN(input.CurrentPods) || double.IsNaN(input.CpuRequest) || double.IsNaN(input.CpuUsage) ||
            double.IsNaN(input.MemoryRequest) || double.IsNaN(input.MemoryUsage) || double.IsNaN(input.CurrentRps) || double.IsNaN(input.PeakRps))
        {
            error = "Current pods, CPU, memory, and RPS fields must contain numeric values.";
            return false;
        }

        if (input.CurrentPods <= 0 || input.CpuRequest <= 0 || input.CpuUsage < 0 || input.MemoryRequest <= 0 ||
            input.MemoryUsage < 0 || input.CurrentRps <= 0 || input.PeakRps <= 0 || (!double.IsNaN(input.TargetPodsValue) && input.TargetPodsValue <= 0))
        {
            error = "Use positive request, pod, and RPS values. Usage values cannot be negative.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    private static Decision GetDecision(double cpuUtilization, double memoryUtilization) =>
        (cpuUtilization, memoryUtilization) switch
        {
            (>= 80, >= 85) => new("Vertical + Horizontal Scaling Recommended", "Both CPU and memory are under pressure. Increase pod resources and add replicas for peak traffic."),
            (>= 80, < 75) => new("Horizontal Scaling Recommended", "The workload is CPU-bound and traffic distributes across replicas. Use HPA to add pods for peak demand."),
            (< 70, >= 85) => new("Vertical Memory Scaling Recommended", "Memory pressure is inside each container; more replicas alone will not resolve it. Increase the memory request and limit."),
            (< 50, < 50) => new("Downsize Resources", "CPU and memory requests are substantially above observed usage. Reduce requests to lower cluster cost."),
            _ => new("Monitor and Maintain", "Utilization is balanced. Keep autoscaling configured and revisit the plan as peak traffic changes.")
        };

    private static double GetSuggestedCpuRequest(CapacityInput input, Decision decision) => decision.Title switch
    {
        "Downsize Resources" => RoundUpTo(Math.Max(input.CpuUsage * 1.25, 50), 50),
        "Vertical + Horizontal Scaling Recommended" => RoundUpTo(Math.Max(input.CpuUsage * 1.25, input.CpuRequest), 50),
        _ => RoundUpTo(Math.Max(input.CpuRequest, input.CpuUsage * 1.2), 50)
    };

    private static double GetSuggestedMemoryRequest(CapacityInput input, Decision decision) => decision.Title switch
    {
        "Downsize Resources" => RoundUpTo(Math.Max(input.MemoryUsage * 1.25, 64), 64),
        "Vertical Memory Scaling Recommended" => RoundUpTo(Math.Max(input.MemoryRequest * 2, input.MemoryUsage * 1.25), 128),
        "Vertical + Horizontal Scaling Recommended" => RoundUpTo(Math.Max(input.MemoryRequest * 1.5, input.MemoryUsage * 1.25), 128),
        _ => RoundUpTo(Math.Max(input.MemoryRequest, input.MemoryUsage * 1.2), 64)
    };

    private static double RoundUpTo(double value, double increment) => Math.Ceiling(value / increment) * increment;

    private static RecommendedInstance SelectInstance(
        IReadOnlyDictionary<string, RecommendedInstance[]> instancesByCategory, double bufferedCpu, double bufferedMemory)
    {
        var memoryPerVcpu = bufferedMemory / bufferedCpu;
        var preferredCategory = bufferedCpu <= 2 && bufferedMemory <= 4
            ? "burstable"
            : memoryPerVcpu >= 6
                ? "memory-optimized"
                : memoryPerVcpu <= 3
                    ? "compute-optimized"
                    : "general-purpose";
        var candidates = instancesByCategory[preferredCategory];
        foreach (var candidate in candidates)
        {
            if (candidate.Vcpu >= bufferedCpu && candidate.MemoryGiB >= bufferedMemory)
            {
                return candidate;
            }
        }

        return candidates[^1];
    }

    private static IReadOnlyDictionary<string, RecommendedInstance[]> LoadInstancesByCategory()
    {
        var catalogPath = Path.Combine(AppContext.BaseDirectory, "Technology", "KubernetesResourceCalculator", "AwsInstanceCatalog.json");
        using var stream = File.OpenRead(catalogPath);
        var families = JsonSerializer.Deserialize(stream, CatalogJsonContext.Default.InstanceFamilyArray);
        if (families is null || families.Any(family => family is null ||
            string.IsNullOrWhiteSpace(family.Category) || family.Instances is not { Length: > 0 } ||
            family.Instances.Any(instance => instance is null || string.IsNullOrWhiteSpace(instance.Type) ||
                instance.Vcpu <= 0 || instance.MemoryGiB <= 0)))
        {
            throw new JsonException("Invalid instance catalog.");
        }

        var catalog = families.GroupBy(family => family.Category).ToDictionary(
            group => group.Key,
            group => group.SelectMany(family => family.Instances)
                .Select(instance => new RecommendedInstance(instance.Type, instance.Vcpu, instance.MemoryGiB, group.Key))
                .OrderBy(instance => instance.Vcpu)
                .ThenBy(instance => instance.MemoryGiB)
                .ToArray(),
            StringComparer.Ordinal);

        foreach (var category in new[] { "burstable", "general-purpose", "compute-optimized", "memory-optimized" })
        {
            if (!catalog.ContainsKey(category))
                throw new JsonException($"Missing instance category: {category}");
        }

        return catalog;
    }

    private static string FormatMemory(double memoryMiB) => memoryMiB >= 1024
        ? $"{memoryMiB / 1024:0.##}Gi"
        : $"{memoryMiB:0}Mi";

    private sealed record CapacityInput(double CurrentPods, double CpuRequest, double CpuUsage, double MemoryRequest,
        double MemoryUsage, double CurrentRps, double PeakRps, double TargetPodsValue)
    {
        public double? TargetPods => double.IsNaN(TargetPodsValue) ? null : Math.Ceiling(TargetPodsValue);
    }

    private sealed record Decision(string Title, string Reason);

    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
    [JsonSerializable(typeof(InstanceFamily[]))]
    private sealed partial class CatalogJsonContext : JsonSerializerContext { }

    private sealed record InstanceFamily(string Category, InstanceType[] Instances);

    private sealed record InstanceType(string Type, double Vcpu, double MemoryGiB);

    private sealed record RecommendedInstance(string Type, double Vcpu, double MemoryGiB, string Category);
}
