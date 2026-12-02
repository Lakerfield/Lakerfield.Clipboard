using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Threading;
using Lakerfield.Clipboard.Services;

namespace Lakerfield.Clipboard;

public partial class App : Application
{
  private MainWindow? _window;
  private TrayIcon? _tray;

  public override void Initialize()
  {
    AvaloniaXamlLoader.Load(this);
  }

  public override void OnFrameworkInitializationCompleted()
  {
    if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
    {
      _window = new MainWindow(SettingsStore.LoadSettings(), SettingsStore.LoadPins());
      _tray = CreateTrayIcon(_window, desktop);
      TrayIcon.SetIcons(this, new TrayIcons { _tray });

      _window.Show();

      Program.Instance?.OnShowRequested(() => Dispatcher.UIThread.Post(_window.ShowAndFocus));
    }

    base.OnFrameworkInitializationCompleted();
  }

  private static TrayIcon CreateTrayIcon(MainWindow window, IClassicDesktopStyleApplicationLifetime desktop)
  {
    var toggleItem = new NativeMenuItem("Show / hide");
    toggleItem.Click += (_, _) => window.ToggleVisibility();

    var directPasteItem = new NativeMenuItem("Paste directly on click")
    {
      ToggleType = MenuItemToggleType.CheckBox,
      IsChecked = window.DirectPaste,
    };
    directPasteItem.Click += (_, _) => window.DirectPaste = !window.DirectPaste;
    window.DirectPasteChanged += (_, _) => directPasteItem.IsChecked = window.DirectPaste;

    var clearItem = new NativeMenuItem("Clear history");
    clearItem.Click += (_, _) => window.ClearHistory();

    var exitItem = new NativeMenuItem("Exit");
    exitItem.Click += (_, _) =>
    {
      window.Shutdown();
      desktop.Shutdown();
    };

    var menu = new NativeMenu();
    menu.Items.Add(toggleItem);
    menu.Items.Add(directPasteItem);
    menu.Items.Add(clearItem);
    menu.Items.Add(new NativeMenuItemSeparator());
    menu.Items.Add(exitItem);

    using var iconStream = AssetLoader.Open(new Uri("avares://Lakerfield.Clipboard/app.ico"));
    var tray = new TrayIcon
    {
      Icon = new WindowIcon(iconStream),
      ToolTipText = "Lakerfield Clipboard",
      Menu = menu,
      IsVisible = true,
    };
    tray.Clicked += (_, _) => window.ToggleVisibility();
    return tray;
  }
}
