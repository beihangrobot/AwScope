using AwAUI.Icons.Lucide;
using AwAUI.Svg;
using AwAUI.Themes.Fluent;
using AwAUI.UI;

namespace AwScope.Desktop;

public partial class App
{
    public sealed record NavItem(int Index, string Title, string Description, SvgDocument Icon);

    readonly ShellState _shell = ShellState.Current;
    readonly NavItem[] _navItems =
    [
        new(0, "实时示波器", "波形 · 触发 · 测量", NavIcons.Scope),
        new(1, "数据分析", "6 种图表 · 采样点", NavIcons.Analysis),
        new(2, "捕获历史", "筛选 · 编辑 · 导出", NavIcons.History),
        new(3, "设置与关于", "主题 · 刷新率 · 版本", NavIcons.Settings),
    ];

    readonly State<bool> _isMaximized = new(false);
    Window? _hookedWindow;

    protected override void OnMount()
    {
        AppServices.Initialize(Root?.Clock);
        _shell.ApplyTheme(Root);
        if (ShowDesktopTitleBar)
        {
            _hookedWindow = HostWindow;
            if (_hookedWindow is not null)
            {
                _isMaximized.Value = _hookedWindow.IsMaximized;
                _hookedWindow.StateChanged += OnWindowStateChanged;
            }
        }
    }

    protected override void OnUnmount()
    {
        if (_hookedWindow is not null) _hookedWindow.StateChanged -= OnWindowStateChanged;
        _hookedWindow = null;
    }

    void OnWindowStateChanged(Window window) => _isMaximized.Value = window.IsMaximized;

    void SelectPage(int index) => _shell.Page.Value = Math.Clamp(index, 0, _navItems.Length - 1);

    // Custom, cross-platform window chrome: native window-region hit-testing handles dragging,
    // double-click maximize and snap; these are the matching min/max/close actions.
    void MinimizeWindow() => HostWindow?.Minimize();
    void ToggleMaximizeWindow()
    {
        if (HostWindow is not { } window) return;
        window.ToggleMaximize();
        _isMaximized.Value = window.IsMaximized;
    }
    void CloseWindow() => HostWindow?.Close();

    // The WebAssembly single-view head has no OS window chrome / window buttons at all.
    bool ShowDesktopTitleBar => !OperatingSystem.IsBrowser();
    // WindowDecorations.None has no native caption buttons on any platform: always draw our own.
    bool ShowWindowButtons => true;
    string MaximizeGlyph => _isMaximized.Value ? "❐" : "□";
    string TitleBarClass => "app-titlebar";

    void ToggleTheme() => _shell.NextTheme(Root);

    SvgDocument ThemeIcon => _shell.Theme.Value == FluentThemeVariant.Dark ? LucideIcons.Sun : LucideIcons.Moon;

    string CurrentTitle => _navItems[Math.Clamp(_shell.Page.Value, 0, _navItems.Length - 1)].Title;

    string CurrentSubtitle => _shell.Page.Value switch
    {
        0 => "程序生成的模拟信号 · 实时采集、单次触发与自动测量",
        1 => "同一次捕获的多维视图 · 时域 / 谐波 / 能量 / XY / OHLC / 采样点",
        2 => "捕获记录的排序、筛选、内联编辑与 CSV 导出",
        _ => "外观、刷新率、版本信息与控件清单",
    };
}
