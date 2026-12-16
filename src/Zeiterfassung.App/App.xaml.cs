using System.Windows;

namespace Zeiterfassung.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, ex) =>
        {
            MessageBox.Show($"Unerwarteter Fehler:\n{ex.Exception.Message}\n\nGespeicherte Daten sind nicht betroffen.",
                "Zeiterfassung", MessageBoxButton.OK, MessageBoxImage.Error);
            ex.Handled = true;
        };

        var settings = AppSettings.Load();
        if (Zeiterfassung.App.MainWindow.OpenStore(settings) is not { } opened)
        {
            Shutdown(1);
            return;
        }
        new MainWindow(settings, opened.Store, opened.TemporaryLocal).Show();
    }
}
