using Avalonia;
using Avalonia.Controls;
using Lakerfield.Clipboard.Services;

// Clipboard monitoring, the global hotkey and pasting all rely on Win32.
[assembly: System.Runtime.Versioning.SupportedOSPlatform("windows")]

namespace Lakerfield.Clipboard;

internal static class Program
{
  public static SingleInstance? Instance { get; private set; }

  [STAThread]
  public static int Main(string[] args)
  {
    if (!OperatingSystem.IsWindows())
    {
      Console.Error.WriteLine("Lakerfield.Clipboard only runs on Windows.");
      return 1;
    }

    if (Detacher.TryRelaunchDetached(args))
      return 0;

    using var instance = SingleInstance.TryAcquire();
    if (instance == null)
      return 0;
    Instance = instance;

    try
    {
      return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
    }
    catch (Exception ex)
    {
      // There is no console to report to, so leave a trace next to the settings.
      try
      {
        Directory.CreateDirectory(SettingsStore.Folder);
        File.WriteAllText(Path.Combine(SettingsStore.Folder, "crash.log"), $"{DateTime.Now:O}{Environment.NewLine}{ex}");
      }
      catch (IOException)
      {
      }

      return 1;
    }
  }

  // Also used by the Avalonia designer.
  public static AppBuilder BuildAvaloniaApp()
  {
    return AppBuilder.Configure<App>()
      .UseWin32()
      .UseSkia()
      .UseHarfBuzz();
  }
}
