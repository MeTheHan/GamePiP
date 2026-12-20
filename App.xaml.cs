using System;
using System.Threading;
using System.Windows;

namespace GamePiP;

public partial class App : System.Windows.Application
{
    private static Mutex? _singleInstanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        bool createdNew;
        _singleInstanceMutex = new Mutex(true, "Global\\GamePiP_SingleInstance_Mutex", out createdNew);
        if (!createdNew)
        {
            System.Windows.MessageBox.Show(
                "GamePiP zaten çalışıyor!\nSistem tepsisindeki (sağ alt) ikona çift tıklayabilir veya Ctrl+Alt+H / Ctrl+Alt+L kısayollarını kullanabilirsiniz.",
                "GamePiP",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown();
            return;
        }

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
