using System.ComponentModel;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Lakerfield.Clipboard.Models;

/// <summary>
/// The kind of content a <see cref="ClipItem"/> holds. Only text is supported for now;
/// images and file lists can be added here, together with the matching read/write
/// branches in <see cref="Services.ClipboardService"/>.
/// </summary>
public enum ClipKind
{
  Text,
}

public sealed partial class ClipItem : INotifyPropertyChanged
{
  private const int PreviewLength = 200;
  private const int ToolTipLength = 1500;

  private bool _isPinned;
  private string? _preview;

  public ClipKind Kind { get; init; } = ClipKind.Text;

  public string Text { get; init; } = "";

  [JsonIgnore]
  public bool IsPinned
  {
    get => _isPinned;
    set
    {
      if (_isPinned == value)
        return;
      _isPinned = value;
      PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsPinned)));
    }
  }

  /// <summary>Single-line summary shown in the list.</summary>
  [JsonIgnore]
  public string Preview => _preview ??= BuildPreview();

  [JsonIgnore]
  public string ToolTip => Text.Length <= ToolTipLength ? Text : Text[..ToolTipLength] + "…";

  public event PropertyChangedEventHandler? PropertyChanged;

  public bool SameContent(ClipItem other) => Kind == other.Kind && Text == other.Text;

  public bool Matches(string filter) => Text.Contains(filter, StringComparison.OrdinalIgnoreCase);

  private string BuildPreview()
  {
    var head = Text.Length <= PreviewLength * 2 ? Text : Text[..(PreviewLength * 2)];
    var collapsed = Whitespace().Replace(head, " ").Trim();
    return collapsed.Length <= PreviewLength ? collapsed : collapsed[..PreviewLength];
  }

  [GeneratedRegex(@"\s+")]
  private static partial Regex Whitespace();
}
