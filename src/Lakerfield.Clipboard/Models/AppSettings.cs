namespace Lakerfield.Clipboard.Models;

public sealed class AppSettings
{
  /// <summary>Global hotkey that shows/hides the window, e.g. "Ctrl+Alt+V". Empty disables it.</summary>
  public string HotKey { get; set; } = "Ctrl+Alt+V";

  /// <summary>When true, clicking an item also pastes it into the previously active window.</summary>
  public bool DirectPaste { get; set; } = true;

  /// <summary>Maximum number of unpinned items to remember.</summary>
  public int MaxHistory { get; set; } = 25;

  /// <summary>Window position in screen pixels; null places it in the bottom-right corner.</summary>
  public int? X { get; set; }
  public int? Y { get; set; }

  /// <summary>Window size in device-independent units.</summary>
  public double? Width { get; set; }
  public double? Height { get; set; }
}
