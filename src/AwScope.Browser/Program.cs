using AwAUI.Browser;
using AwAUI.UI;
using AwScope.Desktop;

namespace AwScope.Browser;

public static class Program
{
    public static Task<int> Main(string[] args) =>
        BrowserAppBuilder.Create()
            // The built-in Browser font covers Latin/Greek/Cyrillic only. Preload the OFL-licensed
            // Noto Sans SC fallback so Chinese labels render correctly on the very first frame.
            .UseFallbackFont("fonts/NotoSansSC-Regular.otf", preload: true)
            .RunApplicationAsync(new AwScopeApplication(), args);
}
