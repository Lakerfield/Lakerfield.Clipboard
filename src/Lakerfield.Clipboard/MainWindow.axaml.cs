using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Lakerfield.Clipboard.Models;
using Lakerfield.Clipboard.Services;

namespace Lakerfield.Clipboard;

public partial class MainWindow : Window
{
  private const double ScreenMargin = 12;

  // Pinned items come first (in pin order), followed by the history, newest on top.
  private readonly List<ClipItem> _items = new();

  // What the list shows: _items narrowed down by the search text.
  private readonly ObservableCollection<ClipItem> _visibleItems = new();

  private readonly AppSettings _settings;
  private readonly ClipboardService _clipboard;
  private readonly ForegroundTracker _foreground = new();
  private readonly DispatcherTimer _savePlacementTimer;

  private IntPtr _hwnd;
  private HotKey? _hotKey;
  private bool _isShutDown;

  // Required by the XAML loader/designer.
  public MainWindow() : this(new AppSettings(), Array.Empty<ClipItem>())
  {
  }

  public MainWindow(AppSettings settings, IEnumerable<ClipItem> pins)
  {
    _settings = settings;
    _items.AddRange(pins);

    InitializeComponent();

    _clipboard = new ClipboardService(Clipboard!);
    ItemsList.ItemsSource = _visibleItems;
    DirectPasteToggle.IsChecked = _settings.DirectPaste;
    RefreshList();
    RestorePlacement();

    AddHandler(KeyDownEvent, Window_KeyDown, RoutingStrategies.Tunnel);

    // Persist the placement shortly after the user stops moving or resizing.
    _savePlacementTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
    _savePlacementTimer.Tick += (_, _) =>
    {
      _savePlacementTimer.Stop();
      SavePlacement();
    };
    PositionChanged += (_, _) => QueueSavePlacement();
    Resized += (_, _) => QueueSavePlacement();
  }

  public event EventHandler? DirectPasteChanged;

  public bool DirectPaste
  {
    get => _settings.DirectPaste;
    set => DirectPasteToggle.IsChecked = value;
  }

  private int PinCount => _items.Count(i => i.IsPinned);

  public void ToggleVisibility()
  {
    if (IsVisible)
      Hide();
    else
      Show();
  }

  public void ShowAndFocus()
  {
    Show();
    Activate();
    SearchBox.Focus();
    SearchBox.SelectAll();
  }

  public void ClearHistory()
  {
    _items.RemoveAll(i => !i.IsPinned);
    RefreshList();
  }

  /// <summary>Releases native hooks and persists state. Called once when the application exits.</summary>
  public void Shutdown()
  {
    if (_isShutDown)
      return;
    _isShutDown = true;

    _savePlacementTimer.Stop();
    SavePlacement();
    _hotKey?.Dispose();
    _foreground.Dispose();
    if (_hwnd != IntPtr.Zero)
      NativeMethods.RemoveClipboardFormatListener(_hwnd);
  }

  protected override void OnOpened(EventArgs e)
  {
    base.OnOpened(e);

    // The native window survives Hide/Show, so the hooks are only installed once.
    if (_hwnd != IntPtr.Zero)
      return;

    _hwnd = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
    if (_hwnd == IntPtr.Zero)
      return;

    Win32Properties.AddWndProcHookCallback(this, WndProc);
    NativeMethods.AddClipboardFormatListener(_hwnd);
    _hotKey = HotKey.TryRegister(_hwnd, _settings.HotKey);

    // Start with whatever is on the clipboard right now.
    _ = CaptureClipboardAsync();
  }

  protected override void OnClosing(WindowClosingEventArgs e)
  {
    // Alt+F4 only hides; exiting goes through the tray menu.
    if (!_isShutDown)
    {
      e.Cancel = true;
      Hide();
    }

    base.OnClosing(e);
  }

  private IntPtr WndProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, ref bool handled)
  {
    if (message == NativeMethods.WM_CLIPBOARDUPDATE)
    {
      Dispatcher.UIThread.Post(() => _ = CaptureClipboardAsync());
    }
    else if (HotKey.IsHotKeyMessage(message, wParam))
    {
      handled = true;
      Dispatcher.UIThread.Post(() =>
      {
        if (IsVisible && IsActive)
          Hide();
        else
          ShowAndFocus();
      });
    }

    return IntPtr.Zero;
  }

  private async Task CaptureClipboardAsync()
  {
    var item = await _clipboard.ReadAsync();
    if (item == null)
      return;

    var pinCount = PinCount;
    var existing = _items.FirstOrDefault(i => i.SameContent(item));
    if (existing != null)
    {
      // Known content: pins stay where they are, history items move back to the top.
      if (existing.IsPinned)
        return;
      _items.Remove(existing);
      item = existing;
    }

    _items.Insert(pinCount, item);
    TrimHistory();
    RefreshList();
  }

  private async Task ActivateItemAsync(ClipItem item, bool invertDirectPaste)
  {
    if (!await _clipboard.WriteAsync(item))
      return;

    SearchBox.Clear();

    if (_settings.DirectPaste == invertDirectPaste)
      return;

    // Wait until Ctrl/Shift/Alt are released so the target only sees a plain Ctrl+V.
    for (var i = 0; i < 50 && IsModifierDown(); i++)
      await Task.Delay(20);
    await _foreground.PasteAsync();
  }

  private void TogglePin(ClipItem item)
  {
    if (!_items.Remove(item))
      return;

    // Pinning appends to the pins; unpinning puts the item back on top of the history.
    // Either way that is the boundary between both groups (the item itself is not in the list now).
    var boundary = PinCount;
    item.IsPinned = !item.IsPinned;
    _items.Insert(boundary, item);
    TrimHistory();
    RefreshList();
    SavePins();
  }

  private void TrimHistory()
  {
    var max = PinCount + Math.Max(1, _settings.MaxHistory);
    if (_items.Count > max)
      _items.RemoveRange(max, _items.Count - max);
  }

  private void RefreshList()
  {
    var filter = SearchBox.Text;
    var selected = ItemsList.SelectedItem;

    _visibleItems.Clear();
    foreach (var item in _items)
    {
      if (string.IsNullOrEmpty(filter) || item.Matches(filter))
        _visibleItems.Add(item);
    }

    if (!string.IsNullOrEmpty(filter) && _visibleItems.Count > 0)
      ItemsList.SelectedIndex = 0;
    else if (selected != null && _visibleItems.Contains(selected))
      ItemsList.SelectedItem = selected;

    EmptyHint.IsVisible = _items.Count == 0;
  }

  private void SavePins() => SettingsStore.SavePins(_items.Where(i => i.IsPinned));

  private void RestorePlacement()
  {
    Width = Math.Max(MinWidth, _settings.Width ?? Width);
    Height = Math.Max(MinHeight, _settings.Height ?? Height);

    if (_settings.X is { } x && _settings.Y is { } y)
    {
      // Only reuse the saved position when its title area is still on a connected screen.
      var grip = new PixelPoint(x + 40, y + 10);
      if (Screens.All.Any(s => s.Bounds.Contains(grip)))
      {
        Position = new PixelPoint(x, y);
        return;
      }
    }

    // Default: bottom-right corner of the primary screen, above the taskbar.
    var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
    if (screen == null)
      return;

    var area = screen.WorkingArea;
    Position = new PixelPoint(
      area.Right - (int)Math.Ceiling((Width + ScreenMargin) * screen.Scaling),
      area.Bottom - (int)Math.Ceiling((Height + ScreenMargin) * screen.Scaling));
  }

  private void QueueSavePlacement()
  {
    if (_isShutDown || !IsVisible)
      return;
    _savePlacementTimer.Stop();
    _savePlacementTimer.Start();
  }

  private void SavePlacement()
  {
    if (WindowState == WindowState.Normal && _hwnd != IntPtr.Zero)
    {
      _settings.X = Position.X;
      _settings.Y = Position.Y;
      _settings.Width = ClientSize.Width;
      _settings.Height = ClientSize.Height;
    }

    SettingsStore.SaveSettings(_settings);
  }

  private static bool IsModifierDown()
  {
    return NativeMethods.IsKeyDown(NativeMethods.VK_CONTROL)
      || NativeMethods.IsKeyDown(NativeMethods.VK_SHIFT)
      || NativeMethods.IsKeyDown(NativeMethods.VK_MENU);
  }

  private void Header_PointerPressed(object? sender, PointerPressedEventArgs e)
  {
    if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
      BeginMoveDrag(e);
  }

  private void DirectPasteToggle_IsCheckedChanged(object? sender, RoutedEventArgs e)
  {
    var value = DirectPasteToggle.IsChecked == true;
    if (_settings.DirectPaste == value)
      return;

    _settings.DirectPaste = value;
    SettingsStore.SaveSettings(_settings);
    DirectPasteChanged?.Invoke(this, EventArgs.Empty);
  }

  private void Clear_Click(object? sender, RoutedEventArgs e) => ClearHistory();

  private void Hide_Click(object? sender, RoutedEventArgs e) => Hide();

  private void SearchBox_TextChanged(object? sender, TextChangedEventArgs e) => RefreshList();

  private void Item_PointerReleased(object? sender, PointerReleasedEventArgs e)
  {
    if (e.InitialPressMouseButton != MouseButton.Left)
      return;

    // Clicks on the pin/remove buttons are theirs to handle.
    if (e.Source is Visual source && source.FindAncestorOfType<Button>(includeSelf: true) != null)
      return;

    if ((sender as Control)?.DataContext is ClipItem item)
      _ = ActivateItemAsync(item, e.KeyModifiers.HasFlag(KeyModifiers.Control));
  }

  private void Pin_Click(object? sender, RoutedEventArgs e)
  {
    if ((sender as Control)?.DataContext is ClipItem item)
      TogglePin(item);
  }

  private void Delete_Click(object? sender, RoutedEventArgs e)
  {
    if ((sender as Control)?.DataContext is not ClipItem item)
      return;

    _items.Remove(item);
    RefreshList();
    if (item.IsPinned)
      SavePins();
  }

  private void Window_KeyDown(object? sender, KeyEventArgs e)
  {
    switch (e.Key)
    {
      case Key.Down:
        MoveSelection(1);
        e.Handled = true;
        break;

      case Key.Up:
        MoveSelection(-1);
        e.Handled = true;
        break;

      case Key.Enter:
        var item = ItemsList.SelectedItem as ClipItem ?? _visibleItems.FirstOrDefault();
        if (item != null)
          _ = ActivateItemAsync(item, e.KeyModifiers.HasFlag(KeyModifiers.Control));
        e.Handled = true;
        break;

      case Key.Escape:
        if (!string.IsNullOrEmpty(SearchBox.Text))
          SearchBox.Clear();
        else
          _foreground.Restore();
        e.Handled = true;
        break;
    }
  }

  private void MoveSelection(int delta)
  {
    if (_visibleItems.Count == 0)
      return;

    var index = Math.Clamp(ItemsList.SelectedIndex + delta, 0, _visibleItems.Count - 1);
    ItemsList.SelectedIndex = index;
    ItemsList.ScrollIntoView(index);
  }
}
