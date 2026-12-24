# AwScope · 模拟示波器 Demo

一个用 **AwAUI 0.3.8（NuGet）** 搭建的跨平台模拟示波器 Demo：信号全部由程序内的信号发生器自动生成，实时波形、测量、谐波、能量、XY、OHLC 和采样点表格共享同一份数据。**一套 `AwScope.Core` + `AwScope.Ui` 代码同时驱动桌面端（Windows / macOS / Linux，当前在 Windows 10 实机验证）与 WebAssembly 浏览器端**；界面为 Fluent 风格、简体中文，桌面端采用自绘通用标题栏 + 256px 图标大导航。

> `AwAUI-main` 仅作为 API 用法参考，**没有**通过 ProjectReference / 源码拷贝进入本解决方案；所有 AwAUI 功能都来自 NuGet 包。

> **GitHub 发布副本**：本仓库是 AwScope 的 GitHub 版本（默认分支 `main`，使用独立 remote），Gitee 镜像另行维护；功能与代码和 Gitee 版本同源。GitHub 仓库话题：`awaui`。

> **AI Agent 使用声明**：本项目的实现、多轮 UI 重构、测试与文档由 **DeepSeek Harness 编程代理（模型 `deepseek-flash`）** 在人类用户的需求、截图反馈与验收决策下完成；详见文末「AI Agent 使用信息」。AI 生成内容可能存在错误，请使用者按实际需求复核。

![实时示波器（浅色，1440×900）](docs/screenshots/01-scope.png)

## 功能一览

- **实时示波器**：双通道正弦 / 方波 / 三角 / 锯齿 / 脉冲 / 白噪声；频率、幅值、偏置、相位、占空比、噪声、轨迹颜色；运行 / 暂停、单次边沿触发、自动设置、清除、6 个预设、保存当前帧；10 项实时测量；**实时卡片视图可在 波形 / FFT / 眼图 间切换**，**采集窗口点数 100–100000 可调**（默认 1000，时基由窗口推导）。
- **全部 6 个 `AwAUI.Charts` 图表控件**（全部由同一份生成数据派生）：
  | 控件 | 页面 / 卡片 | 数据 |
  |---|---|---|
  | `StreamingLineChart` | 实时示波器 · 实时波形 | 采集引擎的环形缓冲，每拍 `Add` + `InvalidateData()` |
  | `LineChart` | 数据分析 · 时域波形；实时 FFT / 眼图 | 捕获帧 2048 点；平滑 / 面积 / CH 显隐；实时卡片的 FFT 频谱与眼图也用它 |
  | `BarChart` | 数据分析 · 谐波幅值 | 1–10 次谐波峰值幅度；分组 / 堆叠、数值标签 |
  | `PieChart` | 数据分析 · 能量构成 | 基波 / 谐波 / 噪声 / 直流 功率占比；环形 / 实心、通道切换 |
  | `ScatterChart` | 数据分析 · XY 模式 | 同一采样时刻的 (CH1, CH2) → 李萨如椭圆；单通道时退化为时间–电压散点 |
  | `CandlestickChart` | 数据分析 · 分段 OHLC | 32 段，开=段首、收=段末、高=段内峰、低=段内谷 |
- **2 张 `DataGrid`**：
  - **采样点明细**（数据分析页）：2048 行、只读、虚拟化、列头排序、选中一行显示 t / CH1 / CH2 读数，触发点标记。
- **捕获历史**：8 列宽排概览、排序、Extended 多选、搜索 / 波形筛选、**名称 / 备注内联编辑**、删除、CSV 导出（当前筛选 / 选中 / 全部，19 列全量指标）、容量 100。
- **其他 AwAUI 控件**：`SplitView`、`TabControl`、`Expander`、`Button`、`ToggleButton`、`RadioButton`、`CheckBox`、`ToggleSwitch`、`Slider`、`NumericUpDown`、`ComboBox`、`TextBox`、`ColorPicker`、`HyperlinkButton`、`MenuFlyout` / `MenuFlyoutItem`、`InfoBar`、`ProgressBar`、`ProgressRing`、`ItemsRepeater`、`ToolTip`、`Icon` + `LucideIcons`。
- **主题 / 密度**：跟随系统 / 浅色 / 深色（`FluentTheme.SetVariant`）、紧凑密度（`SetCompact`）、采集刷新率 30 / 60 Hz。
- **一套代码，多端宿主（本次新增）**：`AwScope.Core`（纯逻辑）与 `AwScope.Ui`（全部 AwAUI 页面 / 组件 / 状态 / 服务）被两个薄宿主共用 —— `AwScope.Desktop`（`AwAUI.Desktop.App`，WinExe）与 `AwScope.Browser`（`AwAUI.Browser.App`，`Microsoft.NET.Sdk.WebAssembly`，`net10.0-browser`）。Browser 宿主用同一份 `AwScopeApplication` 挂载为全画布单视图，不含桌面窗口标题栏；中文使用随站点分发的 Noto Sans SC OTF 回退字体（OFL 1.1）。

### 界面改造（2026-12-23 第二轮 / 第三轮反馈）

- **图标大导航**（左侧 256px）：导航由原来的 `ListBox` 纯文字列表改为 4 个自定义 `Button` 卡片项 —— 每项 = 38px 圆角图标块 + **14px 主标题** + **11px 副标题**；选中态整块 `--aw-accent` 强调色 + 柔和阴影，未选中项透明底、悬停浅色。图标为 `SvgDocument` 自绘线性图标（示波波形 / 柱状分析 / 历史时钟 / 设置滑杆），选中/未选中都继承文字颜色。导航下方保留「程序生成信号」说明卡与版本信息。
- **自绘通用标题栏（第三轮修正：只留一套按钮）**：上一轮在 Windows 10 22H2 实测 `WindowDecorations.ExtendClientArea` 仍保留 23px 原生标题栏与原生三键，和自绘标题栏叠成两套（UIA 中可见 `TitleBar bounds=[…,23]`），所以最终改用 `WindowDecorations.None`（Windows 下即 WS_POPUP），彻底去掉原生标题栏 / 三键。顶部 `.app-titlebar` 仍标 `data-window-region="caption"` → 系统返回 **HTCAPTION**，负责拖动与双击最大化；右侧**唯一一套**自绘 `AwAUI.UI.Button` 最小化 − / 最大化或还原 □❐ / 关闭 ×，分别标 `minimize` / `maximize` / `close` → 系统返回 HTMINBUTTON / HTMAXBUTTON / HTCLOSE，AwAUI 把点击转发给 UI 后调用 `HostWindow.Minimize()` / `ToggleMaximize()` / `Close()`；最大化后图标由 `Window.StateChanged` 同步切换。底部另有 8 条几乎不可见的缩放热区（`data-window-region="resize-n/s/e/w/nw/ne/sw/se"`），系统命中后返回对应的 HTTOP / HTLEFT / HTTOPRIGHT…，窗口仍可 8 方向缩放。
- **无边框的取舍**：`None` 模式没有系统原生阴影 / 圆角 / 贴边分屏 / Win11 Snap Layouts；窗口外围用 1px `--aw-border` 界定边界。因为没有原生三键，自绘按钮在所有平台都显示（macOS 不再隐藏，也不再需要红绿灯安全区）。
- **配套调整（第三轮：表格不再拥挤）**：导航 256px、实时页左侧参数列 300px、最小窗口 **1400×760**（默认 1440×900）。捕获历史 DataGrid 由 12 列精简为 **8 列宽排概览**：名称 206 / 时间 138 / 波形 88 / 实测频率 Hz 118 / Vpp V 102 / Vrms V 102 / THD % 96 / 备注 250（共 1100px），行高 34。移除「来源」（已能从名称判断）、「设定频率」「幅值 Vp」「SNR dB」；后三者仍完整保留在 19 列 CSV 导出里。默认 1440 窗口下表头、内容全部单行，列间留白充足。

### 实时分析视图与采集窗口（2026-12-24 新增）

- **视图切换**：实时波形卡片右上新增 `波形 / FFT / 眼图` 分段按钮。时域继续使用 `StreamingLineChart`；FFT 与眼图用 `LineChart` 实现，渲染在独立的 `LiveAnalysisHost` 中，约 4 Hz 跟随实时数据更新，不重建页面其他控件。右上「测量通道」同时决定眼图通道。
- **FFT 频谱**：`LiveViewMath.BuildSpectrum` 对窗口最近 ≤32768 点加 Hann 窗做单边幅度谱（按 2 的幂零填充）；最大池化到 256 个显示点并保留真实峰值频点，X = 频率 (kHz)、Y = 幅值 (Vp)，启用通道各一条线，显示 0–Nyquist。
- **眼图分析**：`LiveViewMath.BuildEyeDiagram` 按测量通道设定的符号频率（Hz）把窗口折叠为 2 个 UI 的重叠轨迹；以均值上下 6% 跨度做迟滞，上升穿越选轨迹起点，线性重采样 40 点/UI，最多 24 条轨迹。跟随测量通道的周期信号；白噪声或窗内不足 2 个符号周期时显示中文提示。
- **采集窗口点数**：显示设置新增 `窗口点数` NumericUpDown（**100–100000**，默认 **1000**）及 `100 / 1k / 10k / 100k` 快捷按钮；`ScopeModel.WindowSamples` 是唯一事实来源，`WindowSpanMs = 点数 ÷ 采样率 × 1000`、时基 `= WindowSpanMs ÷ 10` 为派生只读值。改点数即使暂停也会立即重切当前窗口；运行中即时生效。`RingCapacity=100000`、`HistoryCapacity=131072`、`MaxFftSamples=32768`。

## 快速开始

环境：.NET SDK **10 或 11**（库 / 桌面头 `net10.0`，Browser 头 `net10.0-browser`）。本次在 Windows 10 22H2 实机验证桌面端 + Chrome headless WebAssembly；macOS / Linux 与移动端未实机验证。首次还原 Browser 会从 NuGet 拉取 `AwAUI.Browser.App 0.3.8` 与 `Microsoft.NETCore.App.Runtime.Mono.browser-wasm`（已缓存在 `.nuget/packages`）；`InvariantGlobalization=true`，无需 `wasm-tools` workload 即可构建 / 发布（该 workload 只用于 AOT / 进一步优化，官方日志会给出可选提示）。

```powershell
# 在仓库根目录（AwScope.sln 所在目录）
dotnet build AwScope.sln -c Debug
dotnet run --project src\AwScope.Desktop\AwScope.Desktop.csproj -c Debug

# WebAssembly：先 publish 生成完整静态站点（含 main.js / _content / _framework / fonts）
dotnet publish src\AwScope.Browser\AwScope.Browser.csproj -c Release -o artifacts\wasm-awscope
# 用任意静态服务器托管 artifacts\wasm-awscope\wwwroot（示例：Python 3）
python -m http.server 5187 --bind 127.0.0.1 --directory artifacts\wasm-awscope\wwwroot
# 浏览器打开 http://127.0.0.1:5187/
# 默认 WebGL2；?renderer=software 强制 2D Canvas 软件渲染
```

也可以直接运行构建产物：`src\AwScope.Desktop\bin\Debug\net10.0\AwScope.exe`（Windows）。

```powershell
# Core 单元测试（39 个 [Fact]）
dotnet run --project tests\AwScope.Core.Tests -c Debug
# 期望结尾：Total: 39  Passed: 39  Failed: 0

# Release 构建（不包含 Debug 专用的 AwAUI.DevTools；Browser Release 编译）
dotnet build AwScope.sln -c Release

# Web 截图复现：先按上面命令托管站点；Node 22+ + Chrome（独立 headless 临时 profile）
node tools\web-cdp-shoot.mjs
```

> 还原说明：仓库的 `NuGet.Config` 把 NuGet 全局包目录指向 `.nuget/packages`，本次还原的 AwAUI 0.3.8（含 Browser.App / RHI.WebGL）/ WASM 运行时 / xunit 包都在里面，因此本工作区可以离线构建。换机器 / 清理缓存后，`dotnet restore` 会从 nuget.org 下载同一批包。
>
> 测试说明：本机 VSTest testhost 启动时 `OpenProcess` 被系统拒绝，因此测试工程是自带轻量 `[Fact]` runner 的普通控制台程序，用上面 `dotnet run` 执行，而不是 `dotnet test`。断言仍来自 `xunit` 包。

## 怎么玩

### 实时示波器（首页）

1. **运行 / 暂停**：顶部 `⏸ 暂停` / `▶ 运行` 切换；暂停时画面冻结，单次触发等待会被取消。
2. **单次触发**：点「单次触发」进入等待态（InfoBar 变黄、显示 ProgressRing、按钮变「取消等待」）；满足 `触发源 + 边沿 + 电平`（带施密特迟滞）后自动采集 2048 点（预触发 512 点），完成后**自动暂停**、写入历史、设为分析对象。再点「取消等待」可随时取消。
3. **自动设置**：根据最新数据自动选垂直刻度（峰值 ≤ 4.5 格）、窗口点数（覆盖最低频率约 4 个周期，夹在 100–100000）和触发电平（均值）。
4. **预设**：`双通道正交 / 方波谐波 / 三角波 / 锯齿波 / 脉冲波 / 噪声与弱信号`；选好后点「应用」。
5. **保存当前帧**：把最近 2048 点打包成手动捕获（不会暂停采集）。
6. **清除**：清空屏幕与缓冲（历史保留），继续采集。
7. **左侧通道参数**：CH1 / CH2 分页；方波 / 脉冲才能调占空比，白噪声时频率 / 相位 / 占空比禁用；波形、频率、幅值、偏置、相位、占空比、噪声、颜色都可实时改。
8. **触发设置 / 显示设置**：触发源、上升 / 下降沿、电平；**窗口点数 100–100000 可调（默认 1000，附 100 / 1k / 10k / 100k 快捷）**，时基/窗口时长由 点数 ÷ 采样率 派生（只读显示）；垂直 0.1–5 V/div、采样率 50 / 100 / 200 kSps、网格、十字光标。
9. **测量卡**：Vpp、Vmax、Vmin、Vrms、Vavg、频率、周期、占空比、THD、SNR(估)，约 4 次/秒刷新；可切换测量通道；鼠标悬停在波形上，图下方显示光标读数。
10. **数据来源提示**：无启用通道 / 采样率偏低（fs < 8×最高信号频率）会显示 Warning InfoBar。
11. **实时视图切换**：卡片右上 `波形 / FFT / 眼图` 切换；FFT 看启用通道的实时频谱；眼图跟随上方「测量通道」，显示 2 UI 重叠轨迹；白噪声或窗口不足 2 个符号周期时会有提示。
12. **窗口点数**：显示设置里的 `窗口点数` 输入（100–100000）或 `100 / 1k / 10k / 100k` 快捷按钮；改点数后徽标、InfoBar 横幅和派生时基同步更新。100000 点时 FFT 取窗口最近 32768 点，100 kSps 下时间窗为 1 s。

### 数据分析

- 顶部「分析对象」下拉框切换捕获（或由捕获历史页「载入分析」跳转）；每张图都来自该捕获。
- LineChart 的平滑 / 面积 / CH1 / CH2；BarChart 的堆叠 / 数值标签；PieChart 的环形 / 实心 / 通道；OHLC 的通道都可切换。
- **采样点明细 DataGrid**：点击列头排序；点击单元格选中该行，下方读数条显示 `t / CH1 / CH2`（CH2 未启用显示 `—`）。

### 捕获历史

- 搜索框：按 **名称 / 备注 / 波形名** 不区分大小写过滤；「波形」下拉按主通道波形筛选；「重置筛选」恢复。
- 点击列头排序；`Ctrl / Shift` 多选（Extended）。
- **内联编辑**：选中「名称 / 备注」单元格后按 **F2** 或 **Enter** 进入编辑；Enter 提交、Esc 取消。编辑后立刻参与搜索过滤。
  > AwAUI 0.3.8 的 DataGrid 实际不响应双击进入编辑；页面提示与实现一致，按 F2 / Enter 即可。
- 「载入分析」把选中第一条设为分析对象并跳到数据分析页；「删除选中」删除；「导出 CSV」菜单可导出**当前筛选 / 选中 / 全部**。
  - 导出走 `Platform.Files.PickSaveFileAsync` 系统保存对话框，UTF-8 **带 BOM**，19 列；`artifacts/export-history.csv` 是实测导出的样本（6 条数据 + 表头 = 7 行）。
- 「更多 ⋯」菜单：**恢复示例数据**（重置为 6 条示例）、**清空历史**；容量 100，超过时淘汰最旧记录。

### 设置与关于

- 主题：跟随系统 / 浅色 / 深色；紧凑密度；采集刷新率 30 / 60 Hz。
- 关于：版本、引擎、跨平台说明、数据来源；`HyperlinkButton` 经 `OnNavigate` → `Platform.Launcher.LaunchUriAsync` 打开文档；`Expander` 里是完整控件清单。

## 截图（实机 1440×900）

### 桌面端（Windows 10 22H2，AwScope.Desktop；自绘标题栏 + 图标大导航）

| 页面 | 截图 |
|---|---|
| 实时示波器（浅色） | ![scope](docs/screenshots/01-scope.png) |
| 数据分析 · 上 | ![analysis top](docs/screenshots/02-analysis-top.png) |
| 数据分析 · 下（XY / Candlestick / 采样点 DataGrid） | ![analysis bottom](docs/screenshots/03-analysis-bottom.png) |
| 捕获历史 | ![history](docs/screenshots/04-history.png) |
| 设置与关于 | ![settings](docs/screenshots/05-settings.png) |
| 实时示波器（深色主题） | ![scope dark](docs/screenshots/06-scope-dark.png) |
| 实时示波器 · FFT 频谱 | ![scope FFT](docs/screenshots/07-scope-fft.png) |
| 实时示波器 · 眼图分析（默认正弦） | ![scope eye](docs/screenshots/08-scope-eye.png) |
| FFT 频谱 · 100000 点窗口（FFT 取最近 32768 点） | ![scope FFT 100k](docs/screenshots/09-scope-fft-100k.png) |
| 显示设置 · 窗口点数（100–100000 + 快捷按钮） | ![scope window settings](docs/screenshots/10-scope-window-settings.png) |

### WebAssembly 端（同一套 AwScope.Ui 页面；AwScope.Browser，Chrome 159 headless）

以下 8 张均为发布后的 WASM 站点在浏览器中实际加载后截取，不是设计稿或静态 HTML。`web-01–05、07–08` 用官方 `?renderer=software`（2D Canvas 软件渲染回退）并通过 CDP 点击导航 / 视图切换 / 主题按钮分别截取（`tools/web-cdp-shoot.mjs`；`web-07` FFT、`web-08` 眼图）；`web-06` 走默认 **WebGL2** 路径（`AwAUI.Rhi.WebGL`，headless Chrome 的 SwiftShader），确认默认渲染路径也能正常显示实时波形。Web 端为全画布单视图，所以没有桌面端的自绘窗口标题栏。

| 页面 | 截图 |
|---|---|
| 实时示波器（浅色） | ![web scope](docs/screenshots/web-01-scope.png) |
| 数据分析（LineChart / BarChart / PieChart） | ![web analysis](docs/screenshots/web-02-analysis.png) |
| 捕获历史（8 列宽排 DataGrid） | ![web history](docs/screenshots/web-03-history.png) |
| 设置与关于（跨端说明） | ![web settings](docs/screenshots/web-04-settings.png) |
| 实时示波器（深色） | ![web scope dark](docs/screenshots/web-05-scope-dark.png) |
| 实时示波器（默认 WebGL2 渲染） | ![web scope WebGL2](docs/screenshots/web-06-scope-webgl.png) |
| 实时示波器 · FFT 频谱 | ![web FFT](docs/screenshots/web-07-scope-fft.png) |
| 实时示波器 · 眼图分析 | ![web eye](docs/screenshots/web-08-scope-eye.png) |

## 解决方案结构

```
AwScope.sln
Directory.Build.props            # net10.0 / nullable / implicit usings 等（Browser 头自行覆盖 net10.0-browser）
NuGet.Config                     # 工作区包缓存 .nuget/packages
docs/
  AwScope-设计文档-v0.1.md        # 已确认的设计基线 + 实施回填
  screenshots/                   # 桌面端 01–10 + Web 端 web-01–08，共 18 张实机截图
src/
  AwScope.Core/                  # 纯 C#，无 AwAUI 依赖
    WaveformKind.cs, ChannelSettings.cs, TriggerSettings.cs
    SignalGenerator.cs           # 连续相位 + 种子噪声
    SignalAnalyzer.cs            # 指标 / 零交叉测频 / Hann-DFT 谐波投影 / 能量
    Fft.cs, LiveViewMath.cs (实时 FFT / 眼图), EdgeTriggerDetector.cs, WaveformFeatures.cs (OHLC / XY)
    CaptureRecord.cs, CsvExporter.cs, SignalAnalysis.cs
  AwScope.Ui/                    # 共享 AwAUI UI 库（net10.0，RootNamespace=AwScope.Desktop）
    AwScope.Ui.csproj, AwScopeApplication.cs   # Application 同时处理桌面 / 单视图生命周期
    App.awaui(+.cs), App.awaui.global.css, _Imports.awaui, NavIcons.cs
    State/ScopeModel.cs, ScopeOptions.cs
    Services/AcquisitionEngine.cs, CaptureStore.cs, PresetCatalog.cs,
             SampleHistory.cs, ShellState.cs, AppServices.cs
    Components/LiveChartHost.cs, LiveAnalysisHost.cs, ChannelEditor.awaui, MetricsPanel.awaui, CursorReadoutBar.awaui
    Pages/ScopePage.awaui, AnalysisPage.awaui, HistoryPage.awaui, SettingsPage.awaui
  AwScope.Desktop/               # 桌面薄宿主（WinExe，net10.0）：Program.cs + csproj
    # 只引用 AwAUI.Desktop.App、Debug 的 AwAUI.DevTools 与 AwScope.Ui
  AwScope.Browser/               # WebAssembly 薄宿主（net10.0-browser）：Program.cs + csproj
    # 只引用 AwAUI.Browser.App 与 AwScope.Ui
    wwwroot/index.html, main.js  # main.js 用 AwAUI.Browser/awaui-boot.js 的 createAwAuiRuntime → runMain
    wwwroot/fonts/NotoSansSC-Regular.otf, OFL.txt
tests/AwScope.Core.Tests/        # xunit [Fact] + 轻量 runner，39 个测试（新增 LiveViewMathTests）
tools/capture-window-hwnd.ps1    # 本次验收用：PrintWindow(PW_RENDERFULLCONTENT) 抓整窗（1440×900，含自绘标题栏）
tools/web-cdp-shoot.mjs          # headless Chrome CDP：点 Web 导航 / 主题 / FFT / 眼图并截 web-01–05、07–08（web-06 为 WebGL2 默认路径）
tools/capture-foreground.ps1     # 旧的前台 GDI 兜底（ExtendClientArea 时会裁掉原生标题带）
```

依赖方向：`AwScope.Desktop → AwScope.Ui → AwScope.Core`；`AwScope.Browser → AwScope.Ui → AwScope.Core`；`tests → Core`。两个 head 只有 `Program.cs`、csproj 与 Browser 的 `wwwroot` 静态资产；页面 / 图表 / DataGrid / State / 服务全在 `AwScope.Ui`。Core 不引用 AwAUI，`AwAUI-main/` 原样保留，不参与解决方案。

### 关键实现点

- **实时刷新不重建整页**：采集引擎在 `UIRoot.Clock`（UI 线程）上以 30 / 60 Hz 节拍向 `SampleHistory` 写入样本、刷新两个 `RingBufferSeries`，然后调用 `StreamingLineChart.InvalidateData()`；测量卡由独立 `MetricsPanel` 约 4 Hz 更新，鼠标悬停读数由 `CursorReadoutBar` 独立更新。
- **图表实例绑定**：`LiveChartHost` 是持久 `Component`，只在显示配置（网格 / 十字 / V/div / 启用通道 / 颜色）变化时重建 `StreamingLineChart` 并 `BindChart` 给引擎。
- **实时视图切换**：`ScopeModel.LiveViewMode`（0 波形 / 1 FFT / 2 眼图）由卡片右上 3 个 `Button` 设置；`LiveChartHost` 与 `LiveAnalysisHost` 都常驻模板，用 `.live-hidden` 切换显示，避免组件反复挂载。`LiveAnalysisHost` 读取 `AcquisitionEngine.LiveViewRevision`（仅在 FFT / 眼图可见时约 4 Hz 递增）重建 `LineChart`，页面其余控件不受影响；眼图跟随 `MeasurementChannel`，FFT 跟随启用的 CH1 / CH2。
- **实时 FFT / 眼图数学**：`AwScope.Core/LiveViewMath.cs` 提供 `BuildSpectrum`（Hann 单边幅度谱、零填充 2 的幂、真实峰值频点保留、最多 256 显示点）与 `BuildEyeDiagram`（均值 ±6% 迟滞上升穿越、线性重采样 40 点/UI、最多 24 条 2 UI 重叠轨迹）；两者均为纯函数，不依赖 AwAUI，由 `LiveViewMathTests` 的 6 个测试覆盖。
- **窗口点数与缓冲**：`ScopeModel.WindowSamples` 可读写并夹在 `ScopeOptions.WindowPointsMin=100` / `WindowPointsMax=100000`；默认 1000。`WindowSpanMs = WindowSamples * 1000 / SampleRateHz`，`TimePerDivMs = WindowSpanMs / 10` 是派生只读；`ScopeOptions.RingCapacity=100000`、`HistoryCapacity=131072`、`MaxFftSamples=32768`。`AcquisitionEngine.RefreshLiveWindow()` 在暂停或改点数时立即重切环形缓冲并强制刷新 InfoBar 的窗口/时基文本；`CopyLiveSamples` 为 FFT / 眼图提供通道窗口快照。
- **单次触发**：`EdgeTriggerDetector` 带迟滞；预触发 512 点 + 后采 1536 点 = 2048 点；触发后自动暂停并作为 ActiveCapture。
- **测量**：施密特迟滞上升过零 + 线性插值测频；谐波用 Hann 窗在 `k·f1` 精确频点做 DFT 投影；THD = √Σh₂..₁₀² / h1；SNR = 10·log10((基波+谐波功率)/(其余交流功率))，上限 60 dB。
- **DataGrid 列**：使用强类型 `DataGridTextColumn.Create<TRow,TValue>` / 格式化器，避免字符串反射绑定；没有 `setter` 的列不可编辑。历史表的名称 / 备注列带 setter。
- **一套 Application，双生命周期**：`AwScope.Ui/AwScopeApplication.cs` 在 `DesktopApplicationLifetime` 里创建 `Window`（`WindowDecorations.None`、1440×900、min 1400×760），在 `SingleViewApplicationLifetime` 里把同一个 `App` 设为 `MainView`；Desktop 的 `Program.cs` 用 `AwAppBuilder`，Browser 的 `Program.cs` 用 `BrowserAppBuilder`。
- **共享范围 / 依赖**：页面、图表、DataGrid、State、服务、自绘图标、CSS 全在 `AwScope.Ui`（`RootNamespace=AwScope.Desktop`，AwAUI.Markup 生成的命名空间与迁移前一致）；`AwScope.Ui` 引用 `AwAUI`、`AwAUI.Markup`、`AwAUI.Controls.DataGrid`、`AwAUI.Charts`、`AwAUI.Icons.Lucide`。Desktop 头只引用 `AwAUI.Desktop.App` + Debug `AwAUI.DevTools`；Browser 头只引用 `AwAUI.Browser.App`（依赖 `AwAUI`、`AwAUI.Browser`、`AwAUI.Rhi.WebGL`）。全部无 P/Invoke、WinForms、WPF、`net10.0-windows`、硬编码盘符；保存对话框 `Platform.Files`，打开文档 `Platform.Launcher`。
- **Web 宿主与 CJK 字体**：`AwScope.Browser/Program.cs` 用 `BrowserAppBuilder.Create().UseFallbackFont("fonts/NotoSansSC-Regular.otf", preload: true).RunApplicationAsync(new AwScopeApplication(), args)`；`wwwroot/main.js` 从 `_content/AwAUI.Browser/awaui-boot.js` 调用 `createAwAuiRuntime()` 再 `runMain`。AwAUI 内置 Noto Sans 只覆盖 Latin / Greek / Cyrillic，`wwwroot/fonts/NotoSansSC-Regular.otf`（OFL 1.1 + `OFL.txt`）作为预加载回退字体，首帧中文正常。Web 默认 WebGL2（`AwAUI.Rhi.WebGL`），`?renderer=software` 回退 2D Canvas。
- **自绘标题栏（仅桌面）**：`AwScope.Ui/AwScopeApplication.cs` 设置 `WindowDecorations.None`；`App.awaui` 顶部 `.app-titlebar` 标 `data-window-region="caption"`，三个窗口按钮分别标 `minimize` / `maximize` / `close`；`App.awaui` 末尾 8 个 `.rz` div 标 `resize-n/s/e/w/nw/ne/sw/se`（背景 alpha 0.004，确保进入命中管线）。`App.awaui.cs` 订阅 `Window.StateChanged` 同步 `_isMaximized`，最大化后图标切换为 `❐`；`ShowDesktopTitleBar => !OperatingSystem.IsBrowser()` 使 Browser 单视图不渲染标题栏与缩放条。点击、拖动、缩放都走 AwAUI 的 `data-window-region` 统一机制，无任何平台专属 P/Invoke。
- **Web 截图自动化**：`tools/web-cdp-shoot.mjs` 启动独立临时 profile 的 headless Chrome，经 CDP `Input.dispatchMouseEvent` 点击 4 个导航项、FFT / 眼图 / 波形切换与主题按钮，`Page.captureScreenshot` 写出 `web-01–05、07–08`；不依赖前台窗口，也不影响用户已打开的 Chrome。FFT 激活后徽标变短会让右对齐控件组右移约 32px，脚本已使用移位后的坐标点眼图并切回波形。
- **图标大导航**：`App.awaui` 用 `@foreach (var item in _navItems)` + `@key="item.Index"` 渲染 4 个 `Button`（`Class` 动态切换 `nav-item is-active`）；`_navItems` 是 `NavItem(Index, Title, Description, SvgDocument Icon)` 记录数组；`Icon Document="@item.Icon" Size="20px"` 按 `currentColor` 绘制。

## 验证记录（2026-12-23 ~ 2026-12-24，Windows 实机）

- **2026-12-24 最终回归（实时 FFT / 眼图 + 窗口点数）**：
  - `dotnet build AwScope.sln -c Debug`：**0 警告 / 0 错误**（5 个工程）；`dotnet build AwScope.sln -c Release`：**0 警告 / 0 错误**；之后再执行 Debug 构建保留 Debug 输出。
  - `dotnet publish src\AwScope.Browser\AwScope.Browser.csproj -c Release -o artifacts\wasm-awscope`：成功；仅 1 条第三方 `AwAUI.Controls.DataGrid` 的裁剪警告 `IL2104` 与未安装可选 `wasm-tools` 的优化提示。发布站点由 Python 3 `http.server` 在 `127.0.0.1:5187` 托管。
  - `dotnet run --project tests\AwScope.Core.Tests -c Debug`：**Total: 39  Passed: 39  Failed: 0**。新增 `LiveViewMathTests` 6 项：正弦谱峰频率/幅值、非法输入、窄峰池化、正弦眼图 2 UI/轨迹、窗口不足 2 UI、常量信号。
  - **桌面实机**（Windows 10 22H2，UIA / CUA + PrintWindow）：`波形 / FFT / 眼图` 切换后标题、说明、徽标、图表与读数都正确更新，眼图跟随测量通道；点数 Spinner 实测 **100** 与 **100000**（含 `100k` 快捷按钮）：横幅同步显示 `实时窗口 100 点（1 ms，时基 0.1 ms/div）` / `实时窗口 100000 点（1000 ms，时基 100 ms/div）`，徽标 `100 点窗口 · 1 ms` / `100000 点窗口 · 1000 ms`；100000 点下 FFT（最近 32768 点）与眼图仍可操作，波形继续刷新；重拍桌面 **01–10 共 10 张**截图（新增 FFT、眼图、100k 窗口 FFT、点数设置区）。
  - **WebAssembly 实机**（Chrome 159 headless，`?renderer=software` 2D Canvas 回退）：扩展 `tools/web-cdp-shoot.mjs` 后通过 CDP 点击 FFT、眼图并切回波形，再走 4 页与深色；重拍 `web-01–05、07–08`（`web-07` FFT、`web-08` 眼图），确认中文、频谱、眼图与实时数据正常；默认 **WebGL2**（SwiftShader）首页重截 `web-06`。Web 端的点数输入 / 极值窗口未单独点测（与桌面共用 C# 引擎与 UI）。
- **2026-12-23 基线验证（前几轮已完成）**：
  - 既有交互：页面切换、暂停 / 继续、预设应用、自动设置、单次触发（历史 6→7、ActiveCapture 切换）、取消等待、浅 / 深 / 跟随系统、历史搜索 / 排序 / 多选 / F2 编辑 / 删除 / 恢复示例 / 导出 CSV（BOM、7 行含表头）、采样点 DataGrid 第 17 行读数。
  - 导航改版 4 项（图标 + 主标题 + 副标题）可点击切换且选中态正确；浅 / 深色截图核对。
  - 第三轮（Windows 10 22H2）：`None` 无边框窗口实测 **1440×900**，UIA 原生 `TitleBar` 节点消失，仅一套自绘三键；最大化 1920×1040 / 还原 / 最小化 + 后台 `window.show()` / `×` 退出；`WM_NCHITTEST` 返回标题栏 2、三键 8 / 9 / 20、八方向缩放 10–17；`PrintWindow` 仅一套标题栏；历史表 8 列单行不折行。
  - 多端重构：同一 `AwScopeApplication` 在桌面 `Window` / Browser `MainView` 分别启动；`web-01–06` 确认 4 页、图表、DataGrid、浅 / 深、中文回退与默认 WebGL2 首页。
- 未在本环境实机验证：macOS / Linux 桌面运行、移动端、Safari / Firefox、WebGL2 逐页交互（仅首页首屏）、Browser CSV 导出、Web 端窗口点数输入与极值窗口、物理鼠标拖动 / 双击与触摸手感。眼图实机走了正弦通道；方波 / 三角等周期信号共用同一 `BuildEyeDiagram` 数学，但未逐波形截图。

## 已知限制

- 教学演示级测量，不是计量仪器；测量值随窗口、噪声、窗函数近似而波动（例如 SNR 为估算值、THD 只统计 2–10 次谐波）。
- 不做磁盘持久化（主题 / 参数 / 历史只在本次运行内；导出 CSV 除外）；不接硬件、不读外部数据。
- 捕获历史上限 100 条；示例捕获来自确定性种子，每次启动时间戳不同。
- `AwAUI-main` 参考源码是 0.3.9，而项目使用的是 NuGet 最新 0.3.8；本实现以 0.3.8 实际 API 为准（例如 DataGrid 编辑手势按 0.3.8 行为写提示）。
- 本机 CUA 的窗口截图 API 对 AwAUI 窗口报 `WINDOW_CHANGED`，验收截图改用 `tools/capture-window-hwnd.ps1` 的 `PrintWindow(PW_RENDERFULLCONTENT)` 抓整窗（含自绘标题栏、不依赖前台）。早期 `GetWindowRect` / GDI 截图在 `ExtendClientArea` 模式下会从 y+23 开始，正好裁掉原生标题带，所以最初没发现两套按钮。
- `None` 模式不再有系统原生阴影、圆角、贴边分屏和 Win11 Snap Layouts；拖动 / 双击最大化 / 8 方向缩放复用的是 AwAUI 的 `data-window-region` 跨平台机制，但 macOS / Linux 未在本环境实机运行。
- Web 端本次只在 Chrome 159 headless 验证：`web-01–05、07–08` 用 `?renderer=software` 2D Canvas 回退，`web-06` 用默认 WebGL2（SwiftShader）仅验证首页首屏；Web 端窗口点数输入 / 极值窗口未点测；Safari / Firefox 与移动端触屏未测。页面需要 HTTP(S) 静态托管，不能直接 `file://` 打开。
- Web 端没有桌面自绘标题栏 / 窗口按钮；中文回退字体 Noto Sans SC OTF 约 7.95 MB（gzip 约 5.8 MB），首次加载会略增体积，字体为 OFL 1.1（许可证在 `wwwroot/fonts/OFL.txt`）。Browser 版 CSV 导出走 AwAUI 的 `Platform.Files`（支持的浏览器用 File System Access，否则退回下载），本次未在浏览器里实机点导出。
- 实时 FFT 图使用窗口最近 ≤32768 点（100000 点窗口仍可设置，但不再把全部 100000 点送入 FFT）；谱线显示最多 256 个最大池化点。眼图按测量通道配置的符号频率折叠，不做时钟恢复，只适用于周期通道；白噪声或窗内不足 2 个符号周期时显示中文提示。
- 100000 点时间域用 `StreamingLineChart` 的 MinMax 包络抽稀绘制（实际窗口仍是 100000 点）；FFT / 眼图约 4 Hz 更新。极端窗口 + 高刷下帧率可能低于 60 Hz，本次未做量化帧率基准。

## AI Agent 使用信息

| 项 | 内容 |
|---|---|
| 使用方式 | 对话式 AI 编程代理 **DeepSeek Harness**，模型标识 **`deepseek-flash`**；在用户直接提出需求、上传截图反馈并确认后，由 Agent 在本地工作区直接编辑文件、运行构建与自动化验证 |
| 使用日期 | 2026-12-23 至 2026-12-24（跨日多轮迭代） |
| 人工输入 | 初始功能与验收约束；导航按钮、窗口标题栏、历史表格的截图反馈；「桌面端 + WebAssembly 双端截图」的追加要求；实时波形增加 FFT / 眼图切换与 100–100000 点窗口的要求；是否继续实现的确认 |
| Agent 参与范围 | `AwScope.Core` 信号 / 分析逻辑、`AwScope.Ui` 全部 AwAUI 页面 / 组件 / 状态 / 服务、桌面与 Browser 宿主、自绘窗口标题栏与图标大导航、实时 FFT / 眼图视图与 100–100000 点采集窗口、README / 设计文档维护、单元测试与实机截图 |
| Agent 执行的主要工作 | 调研 AwAUI 0.3.8 API 与参考示例；编写与重构 C# / `.awaui` / CSS；新增 WebAssembly 宿主与 Noto Sans SC 中文回退字体；修复双标题栏与历史表拥挤；实现 FFT 频谱、眼图算法与 LiveAnalysisHost、100–100000 点实时窗口及快捷点数；用 Windows UI Automation / CUA 验证桌面端、用 Chrome CDP 验证 WASM 端；执行 `dotnet build` / `dotnet publish`、39 项 Core 测试与截图脚本 |
| 使用的工具 | .NET SDK 10 / 11、AwAUI 0.3.8 NuGet 包、Windows UI Automation / CUA、`tools/capture-window-hwnd.ps1`（PrintWindow）、Node + Chrome 159 headless（CDP）、Python 静态文件服务器；`AwAUI-main` 仅作为只读参考，未进入解决方案 |
| 第三方资产披露 | 界面控件来自 AwAUI 0.3.8；测试使用 xUnit 2.9.3；Web 中文字体为 Noto Sans SC（SIL OFL 1.1，许可证随 `wwwroot/fonts/OFL.txt` 分发）。除这些第三方资产外，项目源代码、测试、工具脚本、文档与截图由该 Agent 在本次会话中生成或修改 |
| 人工复核与未验证项 | 本表是使用披露，不代表独立人工评审；可复现的验证结果见「验证记录」。macOS / Linux 桌面、移动端、Safari / Firefox、WebGL2 逐页交互、Web 端窗口点数输入/极值、Browser CSV 导出与逐波形眼图未实机验证；提交或发布前请由人工复核代码、测量结果与截图 |
