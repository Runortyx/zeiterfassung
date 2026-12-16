using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

namespace Zeiterfassung.App;

public partial class App : Application
{
    public static void ApplyTheme(bool dark) =>
        Current!.RequestedThemeVariant = dark ? Avalonia.Styling.ThemeVariant.Dark : Avalonia.Styling.ThemeVariant.Light;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Erst Speicher öffnen (evtl. mit Rückfrage), dann Hauptfenster zeigen
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Dispatcher.UIThread.Post(async () =>
            {
                var settings = AppSettings.Load();
                ApplyTheme(settings.DarkMode);
                if (await MainWindow.OpenStore(settings) is not { } opened)
                {
                    desktop.Shutdown(1);
                    return;
                }
                var window = new MainWindow(settings, opened.Store, opened.TemporaryLocal);
                desktop.MainWindow = window;
                desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
                window.Show();
            });
        }
        base.OnFrameworkInitializationCompleted();
    }
}
