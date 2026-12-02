using Avalonia.Input.Platform;
using Lakerfield.Clipboard.Models;

namespace Lakerfield.Clipboard.Services;

/// <summary>
/// Converts between the system clipboard and <see cref="ClipItem"/>.
/// This is the single place to extend when adding images or file lists.
/// </summary>
public sealed class ClipboardService
{
  /// <summary>Set by password managers to keep secrets out of clipboard history tools.</summary>
  private const string ExcludeFormat = "ExcludeClipboardContentFromMonitorProcessing";

  private const int MaxTextLength = 1_000_000;

  private readonly IClipboard _clipboard;
  private readonly uint _excludeFormatId = NativeMethods.RegisterClipboardFormat(ExcludeFormat);

  public ClipboardService(IClipboard clipboard)
  {
    _clipboard = clipboard;
  }

  public async Task<ClipItem?> ReadAsync()
  {
    if (_excludeFormatId != 0 && NativeMethods.IsClipboardFormatAvailable(_excludeFormatId))
      return null;

    try
    {
      var text = await _clipboard.TryGetTextAsync();
      if (string.IsNullOrWhiteSpace(text) || text.Length > MaxTextLength)
        return null;

      return new ClipItem { Kind = ClipKind.Text, Text = text };
    }
    catch (Exception)
    {
      // Another process kept the clipboard locked; the next change will be picked up again.
      return null;
    }
  }

  public async Task<bool> WriteAsync(ClipItem item)
  {
    try
    {
      switch (item.Kind)
      {
        case ClipKind.Text:
          await _clipboard.SetTextAsync(item.Text);
          break;
      }

      return true;
    }
    catch (Exception)
    {
      return false;
    }
  }
}
