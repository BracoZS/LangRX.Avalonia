using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using LangRX;

namespace LangRXDemo;

public partial class App : Application
{
    public override void Initialize()
    {
        // The dictionary reads strings from Properties/Resources.resx.
        LangRXDictionary.Initialize(Properties.Resources.ResourceManager);
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();

        base.OnFrameworkInitializationCompleted();
    }
}
