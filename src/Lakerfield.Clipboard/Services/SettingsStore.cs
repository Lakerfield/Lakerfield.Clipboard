using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lakerfield.Clipboard.Models;

namespace Lakerfield.Clipboard.Services;

/// <summary>
/// Persists settings and pinned items in %AppData%\Lakerfield.Clipboard.
/// The regular history is intentionally never written to disk.
/// </summary>
public static class SettingsStore
{
  private static readonly JsonSerializerOptions JsonOptions = new()
  {
    WriteIndented = true,
    // Keep the files hand-editable: "Ctrl+Alt+V" instead of "Ctrl+Alt+V".
    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    Converters = { new JsonStringEnumConverter() },
  };

  public static string Folder { get; } = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Lakerfield.Clipboard");

  private static string SettingsPath => Path.Combine(Folder, "settings.json");
  private static string PinsPath => Path.Combine(Folder, "pins.json");

  public static AppSettings LoadSettings() => Load<AppSettings>(SettingsPath) ?? new AppSettings();

  public static void SaveSettings(AppSettings settings) => Save(SettingsPath, settings);

  public static List<ClipItem> LoadPins()
  {
    var pins = Load<List<ClipItem>>(PinsPath) ?? new List<ClipItem>();
    foreach (var pin in pins)
      pin.IsPinned = true;
    return pins;
  }

  public static void SavePins(IEnumerable<ClipItem> pins) => Save(PinsPath, pins.ToList());

  private static T? Load<T>(string path) where T : class
  {
    try
    {
      return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), JsonOptions) : null;
    }
    catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
    {
      return null;
    }
  }

  private static void Save<T>(string path, T value)
  {
    try
    {
      Directory.CreateDirectory(Folder);
      var temp = path + ".tmp";
      File.WriteAllText(temp, JsonSerializer.Serialize(value, JsonOptions));
      File.Move(temp, path, overwrite: true);
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
      // Not being able to persist is not worth interrupting the user for.
    }
  }
}
