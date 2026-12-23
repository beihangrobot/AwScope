using AwAUI.Themes.Fluent;
using AwAUI.UI;

namespace AwScope.Desktop;

/// <summary>App-level navigation / appearance state.</summary>
public sealed class ShellState
{
    public static ShellState Current { get; } = new();

    public State<int> Page { get; } = new(0);
    public State<FluentThemeVariant> Theme { get; } = new(FluentThemeVariant.System);
    public State<bool> Compact { get; } = new(false);

    public void ApplyTheme(UIRoot? root)
    {
        if (root is null) return;
        FluentTheme.SetVariant(root, Theme.Value);
        FluentTheme.SetCompact(root, Compact.Value);
    }

    public void NextTheme(UIRoot? root)
    {
        Theme.Value = Theme.Value switch
        {
            FluentThemeVariant.Light => FluentThemeVariant.Dark,
            FluentThemeVariant.Dark => FluentThemeVariant.System,
            _ => FluentThemeVariant.Light,
        };
        ApplyTheme(root);
    }

    public string ThemeShortLabel => Theme.Value switch
    {
        FluentThemeVariant.Light => "浅色",
        FluentThemeVariant.Dark => "深色",
        _ => "跟随系统",
    };
}
