using System.Threading;
using System.Windows;
using VeLoPlayer.Services;
using VeLoPlayer.Views;

namespace VeLoPlayer;

public partial class App : Application
{
    private const string MutexName = "Local\\VeLoPlayer.SingleInstance.0D8D91D6";
    private Mutex? _instanceMutex;
    private bool _ownsMutex;

    private void Application_Startup(object sender, StartupEventArgs e)
    {
        _instanceMutex = new Mutex(initiallyOwned: true, name: MutexName, createdNew: out _ownsMutex);
        if (!_ownsMutex)
        {
            if (!SingleInstanceIpc.TrySend(e.Args))
                MessageBox.Show("VeLo Player is already running, but the file could not be forwarded to the existing window. Try again.",
                    "VeLo Player", MessageBoxButton.OK, MessageBoxImage.Warning);
            Shutdown();
            return;
        }

        try
        {
            var window = new MainWindow(e.Args);
            MainWindow = window;
            window.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"VeLo Player could not open its main window.\n\n{ex.Message}\n\nReinstall the application or check the bundled LibVLC files.",
                "VeLo Player startup error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    private void Application_Exit(object sender, ExitEventArgs e)
    {
        if (_ownsMutex)
        {
            try { _instanceMutex?.ReleaseMutex(); }
            catch (ApplicationException) { }
        }
        _instanceMutex?.Dispose();
    }
}
