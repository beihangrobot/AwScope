using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwScope.Desktop;

/// <summary>
/// Single shared application object for every AwScope head. The desktop lifetime creates a
/// borderless custom-chrome window; the WebAssembly head mounts the same App as its single view.
/// </summary>
public sealed class AwScopeApplication : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        var view = new App();
        switch (Lifetime)
        {
            case DesktopApplicationLifetime desktop:
                desktop.MainWindow = new Window(new WindowOptions
                {
                    Title = "AwScope 模拟示波器",
                    Size = new Size(1440, 900),
                    MinWidth = 1400,
                    MinHeight = 760,
                    State = WindowState.Normal,
                    // Fully custom, platform-neutral chrome: no native title bar / caption buttons.
                    Decorations = WindowDecorations.None,
                })
                {
                    Content = view,
                };
                break;

            case SingleViewApplicationLifetime singleView:
                singleView.MainView = view;
                break;

            default:
                throw new InvalidOperationException($"Unsupported AwScope lifetime: {Lifetime?.GetType().Name ?? "null"}");
        }
    }
}
