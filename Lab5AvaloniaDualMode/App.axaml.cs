using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Lab5AvaloniaDualMode.Services;
using Lab5AvaloniaDualMode.Views;

namespace Lab5AvaloniaDualMode;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var store = DataStoreFactory.CreateOrFallback();
            desktop.MainWindow = new MainWindow(store);
        }

        base.OnFrameworkInitializationCompleted();
    }
}