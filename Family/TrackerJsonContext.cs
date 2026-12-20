using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Tools365.Family.ApplianceWarrantyTracker;
using Tools365.Family.SubscriptionTracker;
using Tools365.Family.VaccinationReminder;

namespace Tools365.Family;

// The trimmed Release app has no reflection-based JSON serializer. Preserve
// the existing file format, including subscription frequencies stored as names.
[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(List<ApplianceWarrantyRecord>), TypeInfoPropertyName = "Warranties")]
[JsonSerializable(typeof(List<SubscriptionRecord>), TypeInfoPropertyName = "Subscriptions")]
[JsonSerializable(typeof(VaccinationReminderState))]
internal sealed partial class TrackerJsonContext : JsonSerializerContext
{
    // Unpackaged UI tests supply a private directory through their runtimeconfig.
    internal static string StorageDirectory =>
        AppContext.GetData("Tools365.TrackerDirectory") as string ?? Windows.Storage.ApplicationData.Current.LocalFolder.Path;

    internal static Task<T?> LoadAsync<T>(string path, JsonTypeInfo<T> type) where T : class =>
        Task.Run(() =>
        {
            if (!File.Exists(path))
                return null;

            // A missing file is a new tracker. An invalid file must not be overwritten.
            return JsonSerializer.Deserialize(File.ReadAllText(path), type)
                ?? throw new JsonException("The saved tracker data is empty.");
        });
}
