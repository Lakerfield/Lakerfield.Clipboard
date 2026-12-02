namespace Lakerfield.Clipboard.Services;

/// <summary>
/// Makes sure only one instance runs per session. A second start signals the
/// running instance to show its window and then exits.
/// </summary>
public sealed class SingleInstance : IDisposable
{
  private const string MutexName = @"Local\Lakerfield.Clipboard";
  private const string ShowEventName = @"Local\Lakerfield.Clipboard.Show";

  private readonly Mutex _mutex;
  private readonly EventWaitHandle _showEvent;

  private SingleInstance(Mutex mutex)
  {
    _mutex = mutex;
    _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
  }

  /// <summary>Returns null when another instance is already running (which is then asked to show itself).</summary>
  public static SingleInstance? TryAcquire()
  {
    var mutex = new Mutex(initiallyOwned: true, MutexName, out var isFirstInstance);
    if (isFirstInstance)
      return new SingleInstance(mutex);

    mutex.Dispose();
    if (EventWaitHandle.TryOpenExisting(ShowEventName, out var existing))
    {
      existing.Set();
      existing.Dispose();
    }

    return null;
  }

  /// <summary>Invokes <paramref name="callback"/> (on a thread-pool thread) whenever another start was attempted.</summary>
  public void OnShowRequested(Action callback)
  {
    ThreadPool.RegisterWaitForSingleObject(
      _showEvent, (_, _) => callback(), null, Timeout.Infinite, executeOnlyOnce: false);
  }

  public void Dispose()
  {
    _showEvent.Dispose();
    _mutex.Dispose();
  }
}
