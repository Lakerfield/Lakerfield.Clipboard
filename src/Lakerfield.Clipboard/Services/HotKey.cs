namespace Lakerfield.Clipboard.Services;

/// <summary>A system-wide hotkey bound to a window handle.</summary>
public sealed class HotKey : IDisposable
{
  private const int Id = 0x4C43;

  private const uint ModAlt = 0x0001;
  private const uint ModControl = 0x0002;
  private const uint ModShift = 0x0004;
  private const uint ModWin = 0x0008;

  private static readonly Dictionary<string, uint> NamedKeys = new(StringComparer.OrdinalIgnoreCase)
  {
    ["Space"] = 0x20,
    ["Insert"] = 0x2D,
    ["Ins"] = 0x2D,
    ["Home"] = 0x24,
    ["End"] = 0x23,
    ["PageUp"] = 0x21,
    ["PageDown"] = 0x22,
    ["Pause"] = 0x13,
    ["`"] = 0xC0,
  };

  private readonly IntPtr _hwnd;

  private HotKey(IntPtr hwnd)
  {
    _hwnd = hwnd;
  }

  /// <summary>
  /// Registers a hotkey such as "Ctrl+Alt+V". Returns null when the text is empty,
  /// cannot be parsed, or the combination is already taken by another application.
  /// </summary>
  public static HotKey? TryRegister(IntPtr hwnd, string? gesture)
  {
    if (!TryParse(gesture, out var modifiers, out var vk))
      return null;

    return NativeMethods.RegisterHotKey(hwnd, Id, modifiers | NativeMethods.MOD_NOREPEAT, vk)
      ? new HotKey(hwnd)
      : null;
  }

  public static bool IsHotKeyMessage(uint message, IntPtr wParam)
  {
    return message == NativeMethods.WM_HOTKEY && wParam.ToInt64() == Id;
  }

  public void Dispose()
  {
    NativeMethods.UnregisterHotKey(_hwnd, Id);
  }

  private static bool TryParse(string? gesture, out uint modifiers, out uint vk)
  {
    modifiers = 0;
    vk = 0;
    if (string.IsNullOrWhiteSpace(gesture))
      return false;

    var parts = gesture.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    for (var i = 0; i < parts.Length; i++)
    {
      var part = parts[i];
      if (i < parts.Length - 1)
      {
        switch (part.ToLowerInvariant())
        {
          case "ctrl" or "control":
            modifiers |= ModControl;
            break;
          case "alt":
            modifiers |= ModAlt;
            break;
          case "shift":
            modifiers |= ModShift;
            break;
          case "win" or "windows":
            modifiers |= ModWin;
            break;
          default:
            return false;
        }
      }
      else if (!TryParseKey(part, out vk))
      {
        return false;
      }
    }

    return modifiers != 0;
  }

  private static bool TryParseKey(string name, out uint vk)
  {
    // Letters and digits share their virtual-key code with the upper-case character.
    if (name.Length == 1 && char.IsAsciiLetterOrDigit(name[0]))
    {
      vk = char.ToUpperInvariant(name[0]);
      return true;
    }

    // F1..F24
    if (name.Length is 2 or 3 && name[0] is 'F' or 'f'
      && int.TryParse(name.AsSpan(1), out var number) && number is >= 1 and <= 24)
    {
      vk = (uint)(0x70 + number - 1);
      return true;
    }

    return NamedKeys.TryGetValue(name, out vk);
  }
}
