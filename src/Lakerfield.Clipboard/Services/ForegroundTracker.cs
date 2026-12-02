using System.Runtime.InteropServices;
using static Lakerfield.Clipboard.Services.NativeMethods;

namespace Lakerfield.Clipboard.Services;

/// <summary>
/// Remembers the last foreground window that is not ours, so a clicked item can be
/// pasted back into the application the user was working in.
/// </summary>
public sealed class ForegroundTracker : IDisposable
{
  // Kept in a field so the delegate is not collected while the hook is active.
  private readonly WinEventDelegate _callback;
  private readonly IntPtr _hook;

  public ForegroundTracker()
  {
    _callback = OnForegroundChanged;
    _hook = SetWinEventHook(
      EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, _callback, 0, 0,
      WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);

    var current = GetForegroundWindow();
    if (current != IntPtr.Zero)
    {
      GetWindowThreadProcessId(current, out var processId);
      if (processId != Environment.ProcessId)
        LastWindow = current;
    }
  }

  public IntPtr LastWindow { get; private set; }

  /// <summary>Gives focus back to the last external window.</summary>
  public bool Restore()
  {
    return LastWindow != IntPtr.Zero && IsWindow(LastWindow) && SetForegroundWindow(LastWindow);
  }

  /// <summary>Focuses the last external window and sends Ctrl+V to it.</summary>
  public async Task PasteAsync()
  {
    var target = LastWindow;
    if (!Restore())
      return;

    // Give the target a moment to actually become the foreground window.
    for (var i = 0; i < 10 && GetForegroundWindow() != target; i++)
      await Task.Delay(20);
    if (GetForegroundWindow() != target)
      return;

    await Task.Delay(30);

    var inputs = new[]
    {
      Key(VK_CONTROL, up: false),
      Key(VK_V, up: false),
      Key(VK_V, up: true),
      Key(VK_CONTROL, up: true),
    };
    SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
  }

  public void Dispose()
  {
    if (_hook != IntPtr.Zero)
      UnhookWinEvent(_hook);
  }

  private void OnForegroundChanged(
    IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint eventThread, uint eventTime)
  {
    if (hwnd != IntPtr.Zero)
      LastWindow = hwnd;
  }

  private static INPUT Key(ushort vk, bool up)
  {
    return new INPUT
    {
      type = INPUT_KEYBOARD,
      u = new InputUnion
      {
        ki = new KEYBDINPUT { wVk = vk, dwFlags = up ? KEYEVENTF_KEYUP : 0 },
      },
    };
  }
}
