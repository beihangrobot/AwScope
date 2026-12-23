using AwAUI.Platform;
using AwAUI.Themes.Fluent;

namespace AwScope.Desktop.Pages;

public partial class SettingsPage
{
    readonly ShellState _shell = ShellState.Current;
    readonly ScopeModel _m = AppServices.Scope;

    void OnThemeSystem(bool value) { if (value) SetTheme(FluentThemeVariant.System); }
    void OnThemeLight(bool value) { if (value) SetTheme(FluentThemeVariant.Light); }
    void OnThemeDark(bool value) { if (value) SetTheme(FluentThemeVariant.Dark); }

    void SetTheme(FluentThemeVariant variant)
    {
        _shell.Theme.Value = variant;
        _shell.ApplyTheme(Root);
    }

    void OnCompactChanged(bool value)
    {
        _shell.Compact.Value = value;
        _shell.ApplyTheme(Root);
    }

    void OnRefreshChanged(int index) => _m.RefreshIndex = index;

    void OnNavigateDocs(Uri uri) => _ = LaunchAsync(uri);

    async Task LaunchAsync(Uri uri)
    {
        try
        {
            await Platform.Launcher.LaunchUriAsync(uri);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("[AwScope] launch uri failed: " + ex.Message);
        }
    }
}
