using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace GamePiP;

public partial class App : System.Windows.Application
{
    private const string MutexName = "Global\\GamePiP_SingleInstance_Mutex";
    private const string WakeEventName = "Global\\GamePiP_WakeUnlock_Event";

    private static Mutex? _singleInstanceMutex;
    private EventWaitHandle? _wakeEvent;
    private CancellationTokenSource? _wakeListenerCts;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            // Signal the running instance to immediately show & unlock instead of showing an error dialog!
            try
            {
                using var existingEvent = EventWaitHandle.OpenExisting(WakeEventName);
                existingEvent.Set();
            }
            catch
            {
                // Fallback if event cannot be opened
            }

            Shutdown();
            return;
        }

        _wakeEvent = new EventWaitHandle(false, EventResetMode.AutoReset, WakeEventName);
        _wakeListenerCts = new CancellationTokenSource();

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();

        StartWakeListener(mainWindow, _wakeListenerCts.Token);
    }

    private void StartWakeListener(MainWindow mainWindow, CancellationToken ct)
    {
        Task.Run(() =>
        {
            var handles = new WaitHandle[] { _wakeEvent!, ct.WaitHandle };
            while (!ct.IsCancellationRequested)
            {
                int signaled = WaitHandle.WaitAny(handles);
                if (signaled == 0 && !ct.IsCancellationRequested)
                {
                    Dispatcher.BeginInvoke(new Action(mainWindow.ShowAndUnlock));
                }
                else
                {
                    break;
                }
            }
        }, ct);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _wakeListenerCts?.Cancel();
        _wakeListenerCts?.Dispose();
        _wakeEvent?.Dispose();
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
