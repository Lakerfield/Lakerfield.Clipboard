using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace Lakerfield.Clipboard.Services;

/// <summary>
/// When started through <c>dnx</c> or the dotnet tool shim the app runs inside a console
/// host, which would keep the terminal blocked for as long as the window is open.
/// In that case the app relaunches itself without a console and the first process exits.
/// </summary>
public static class Detacher
{
  private const string DetachedFlag = "--detached";
  private const string NoDetachFlag = "--no-detach";

  public static bool TryRelaunchDetached(string[] args)
  {
    if (args.Contains(DetachedFlag) || args.Contains(NoDetachFlag) || Debugger.IsAttached)
      return false;
    if (NativeMethods.GetConsoleWindow() == IntPtr.Zero)
      return false;

    var processPath = Environment.ProcessPath;
    if (string.IsNullOrEmpty(processPath))
      return false;

    var startInfo = new ProcessStartInfo(processPath)
    {
      UseShellExecute = false,
      CreateNoWindow = true,
    };

    if (Path.GetFileNameWithoutExtension(processPath).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
    {
      var entry = Assembly.GetEntryAssembly()?.Location;
      if (string.IsNullOrEmpty(entry))
        return false;
      startInfo.ArgumentList.Add(entry);
    }

    foreach (var arg in args)
      startInfo.ArgumentList.Add(arg);
    startInfo.ArgumentList.Add(DetachedFlag);

    try
    {
      using var process = Process.Start(startInfo);
      return process != null;
    }
    catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
    {
      return false;
    }
  }
}
