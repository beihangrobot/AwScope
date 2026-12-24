# AwScope 模拟示波器 Demo · 设计文档

| 项 | 内容 |
|---|---|
| 文档版本 | v0.1（设计基线，已确认并实现） |
| 日期 | 2026-12-23 |
| 状态 | **已确认、已实现、已验收**（实施回填见下方） |
| 解决方案 | `AwScope.sln` |
| 技术栈 | .NET 10（`net10.0`）+ AwAUI 0.3.8（NuGet）+ Fluent 桌面栈 |
| 界面语言 | 简体中文 |
| 目标平台 | 跨平台桌面（Windows / macOS / Linux；本次在 Windows 实机验证） |

> **一句话**：用 AwAUI 做一个"像真的"的模拟示波器——信号全部由程序自动生成；实时波形用 `StreamingLineChart`，其余 **5 种图表控件全部** 和 **2 张 DataGrid** 展示同一份信号数据在时域 / 频域 / XY / 能量 / 分段统计上的视图；按钮、输入、菜单、反馈等"其他控件"也全部真实参与操作。

> **实施回填（2026-12-23）**：本设计已按确认方案完成实现，运行与交付说明见 [README.md](../README.md)。与此前设计稿的差异 / 补充：
> 1. **跨平台**：按追加要求，`AwScope.Desktop` 使用 `AwAUI.Desktop.App` 的同一份跨平台代码（未使用任何平台专属 API，文件保存走 `Platform.Files`）；本次在 Windows 实机运行验证，macOS / Linux 未在本环境实机运行。
> 2. **DataGrid 内联编辑手势**：AwAUI 0.3.8 的 DataGrid 实际由 **F2 / Enter** 进入编辑（Enter 提交，Esc 取消），不响应双击。UI 提示与 README 已按实际情况写明，不再写"双击"。
> 3. **最小窗口**：**1400 × 760**（默认 1440 × 900），以保证 256px 导航下 5 列测量卡仍完整显示。
> 4. **单元测试运行方式**：Core 的 39 个 `[Fact]` 全通过（第五轮新增 6 个实时视图测试）；因本机 VSTest testhost 的进程句柄被系统拒绝，测试工程采用轻量 `[Fact]` runner：`dotnet run --project tests/AwScope.Core.Tests -c Debug`（不是 `dotnet test`）。
> 5. 其余页面、信号模型、6 个图表、2 张 DataGrid、预设、单次触发、自动设置、CSV 导出均按本稿实现。
> 6. **第二轮 UI 改版（按反馈）**：左侧导航由 `ListBox` 改为 **256px 宽图标大导航**（每项：38px 线性图标块 + 主标题 + 副标题；选中态整块强调色 + 阴影；图标为 `SvgDocument` 自绘：示波波形 / 柱状分析 / 历史时钟 / 设置滑杆）；实时页左列 300px。
> 7. **第三轮 UI 修正（按反馈：两套窗口按钮 / 表格拥挤）**：在 Windows 10 22H2 实测 `WindowDecorations.ExtendClientArea` 仍保留 23px 原生标题栏与原生三键，和自绘按钮叠成两套，因此最终改用 `WindowDecorations.None`（WS_POPUP）彻底去掉原生标题栏；顶部 `.app-titlebar` 的 `data-window-region="caption"` 让系统命中 HTCAPTION（拖动 / 双击最大化），右侧唯一一套自绘最小化 / 最大化或还原 / 关闭按钮（HTMINBUTTON / HTMAXBUTTON / HTCLOSE），另加 8 条透明 `data-window-region="resize-…"` 热区支持 8 方向缩放。`None` 模式不再有系统原生阴影 / 圆角 / 贴边分屏 / Snap Layouts，外围用 1px 边框。历史 DataGrid 改为 **8 列宽排概览**：名称 / 时间 / 波形 / 实测频率 Hz / Vpp V / Vrms V / THD % / 备注（名称 206、时间 138、波形 88、实测频率 118、Vpp 102、Vrms 102、THD 96、备注 250，行高 34）；移除「来源」「设定频率」「幅值 Vp」「SNR dB」，后三者仍保留在 19 列 CSV 导出中，默认 1440 下全部单行且留白充足。导航与标题栏均以实机截图更新。
> 8. 标题栏的拖动 / 双击最大化通过 `WM_NCHITTEST → HTCAPTION` 交给系统（已用 `SendMessage(WM_NCHITTEST)` 验证命中码）；本次自动化直接验证了 `None` 下窗口 1440×900 ↔ 最大化 1920×1040、还原、最小化（`isOnScreen=false` 后 `window.show()` 还原）、关闭按钮，以及 8 个缩放方向的命中码。物理鼠标拖动 / 双击与 macOS / Linux 未实机验证。
> 9. **第四轮：桌面端 + WebAssembly 双端（按追加要求，2026-12-23）**：解决方案扩为 5 个工程 —— `AwScope.Core`（不变）、**`AwScope.Ui`**（共享 `net10.0` UI 库；`RootNamespace=AwScope.Desktop` 保持全部页面 / 组件命名空间不变；包含 `AwScopeApplication`、`App.awaui`、全部 Pages / Components / State / Services / CSS / 图标）、`AwScope.Desktop`（薄桌面宿主，`AwAUI.Desktop.App` + Debug `AwAUI.DevTools`）、**`AwScope.Browser`**（薄 WASM 宿主，`Microsoft.NET.Sdk.WebAssembly`、`net10.0-browser`、`AwAUI.Browser.App`）与测试工程。同一 `AwScopeApplication` 在 `DesktopApplicationLifetime` 创建无边框 `Window`，在 `SingleViewApplicationLifetime` 把同一个 `App` 设为 `MainView`；`ShowDesktopTitleBar => !OperatingSystem.IsBrowser()` 让 Web 单视图不绘制桌面标题栏 / 缩放条。Browser 端 `Program.cs` 用 `BrowserAppBuilder.Create().UseFallbackFont("fonts/NotoSansSC-Regular.otf", preload: true).RunApplicationAsync(...)`；`wwwroot/main.js` 调用 AwAUI boot 的 `createAwAuiRuntime()` → `runMain`。AwAUI 内置字体不含 CJK，故随站点分发 OFL 1.1 的 Noto Sans SC OTF（约 7.95 MB，附 `OFL.txt`）作预加载回退字体；默认 WebGL2，`?renderer=software` 回退 2D Canvas。实机：Windows 10 桌面端（独立输出目录构建）重拍桌面 6 张截图；Chrome 159 headless 托管 Site 用 CDP 点击 4 个导航与主题按钮，得到 Web `web-01–05`（software）与 `web-06`（默认 WebGL2 首屏）。构建：`AwScope.Ui` / `AwScope.Browser` Debug 与 `AwScope.Desktop` Debug/Release 均 0 警告 0 错误；Browser `dotnet publish -c Release` 成功，仅有 AwAUI.Controls.DataGrid 的第三方裁剪警告 `IL2104`；Core 测试 33/33。因用户侧的旧桌面实例占用默认 bin，未在锁定状态下执行完整 `dotnet build AwScope.sln`。未验证：macOS / Linux 桌面、移动端、Safari / Firefox、WebGL 路径逐页交互、Browser CSV 导出、物理鼠标拖动 / 双击与触摸手感。
> 10. **第五轮：实时 FFT / 眼图切换 + 100–100000 点窗口（追加要求，2026-12-24）**：`ScopeModel.LiveViewMode`（0 波形 / 1 FFT / 2 眼图）由实时卡片右上的分段 `Button` 切换；`LiveAnalysisHost` 独立渲染 `LineChart` 并约 4 Hz 跟随 `AcquisitionEngine.LiveViewRevision` 更新，不重建页面其他控件。`AwScope.Core/LiveViewMath.cs` 新增纯函数：`BuildSpectrum`（Hann 单边幅度谱、零填充 2 的幂、最多 256 个最大池化显示点并保留真实峰值频点；输入取窗口最近 ≤32768 点）与 `BuildEyeDiagram`（均值 ±6% 迟滞上升穿越作起点，40 点/UI 线性重采样，2 UI、最多 24 条重叠轨迹；跟随测量通道的周期信号）。采集窗口改为显式 `ScopeModel.WindowSamples`（**100–100000，默认 1000**），`WindowSpanMs = 点数 ÷ 采样率 × 1000`，`TimePerDivMs = WindowSpanMs ÷ 10` 派生只读；显示设置提供 `NumericUpDown` + `100 / 1k / 10k / 100k` 快捷按钮（不再有独立时基 ComboBox），预设 / 自动设置按预设时基或 4 个周期换算点数。`RingCapacity=100000`、`HistoryCapacity=131072`、`MaxFftSamples=32768`；`RefreshLiveWindow` 立即重切窗口并强制刷新 InfoBar 的窗口/时基文本。实机：桌面 UIA 验证 100 与 100000 两端、FFT 与眼图（含 100000 点窗口）、重拍桌面 10 张与 Web 8 张截图（Chrome 159 headless，software 页 + WebGL2 首页，CDP 点击 FFT/眼图）。最终 `AwScope.sln` Debug/Release 构建均 0 警告 0 错误；Browser Release publish 成功（仅第三方 `IL2104`）；Core 测试 **39/39**。未验证：Web 端窗口点数极值 / 输入、WebGL2 逐页交互、Safari / Firefox、移动端、逐波形眼图（仅实机正弦）与物理鼠标拖动。

---

## 0. 需要你确认的清单（先看这里）

| # | 决策点 | 本文默认方案 | 备注 |
|---|---|---|---|
| D1 | 界面风格 | **Fluent**（桌面仪器风格） | 备选 Shadcn（现代仪表盘风）；两者只选一个主栈 |
| D2 | 页面范围 | 4 页：实时示波器 / 数据分析 / 捕获历史 / 设置与关于 | 详见 §3.1 |
| D3 | 6 种图表的用法 | 见 §4.4 映射表（Line=时域、Bar=谐波、Pie=能量、Scatter=XY、Candlestick=波形分段 OHLC、Streaming=实时） | 全部由同一份生成数据派生，不是假数组 |
| D4 | 蜡烛图语义 | **波形分段 OHLC**：每段取首/峰/谷/末作为开/高/低/收 | 非金融用法，见 §4.4 |
| D5 | 示波器交互 | 运行/暂停、单次边沿触发（2048 点、25% 预触发）、自动设置、清除、预设、保存当前帧 | 见 §5.1、§4.5 |
| D6 | 启动数据 | 预置 6 条"示例捕获"；历史上限 100 条；支持 CSV 导出 | 让表格和图表一打开就有内容 |
| D7 | 平台与包 | Windows 桌面、`net10.0`、NuGet **AwAUI 0.3.8**；中文界面 | 不引用、不修改 `AwAUI-main` |
| D8 | 数据分析页布局 | 单页可滚动仪表盘：5 张图 + 1 张采样点表同屏 | 备选：用子 Tab 分开 |

**回复"按默认方案继续"即可开工**；要改哪一条直接说编号即可。完整依据见下文。

---

## 1. 目标与范围

### 1.1 目标

1. **可运行、可交互的桌面演示程序**，不是只截图的界面稿。
2. **信号必须由程序生成**：内置信号发生器 + 采样引擎 + 触发逻辑，实时滚动；捕获后的测量值、FFT 频谱、谐波、能量占比、OHLC 等全部由生成的数据计算得到。
3. **重点一：DataGrid**。用两张表把 DataGrid 的常用能力展示完整：
   - 表 A「采样点明细」：2048 行、虚拟化、只读、列排序、单选读数；
   - 表 B「捕获历史」：多列、排序、多选、筛选、备注列内联编辑、删除、CSV 导出。
4. **重点二：全部 Chart 类控件**。`AwAUI.Charts` 的 6 个图表控件一个不落：
   `LineChart`、`BarChart`、`PieChart`、`ScatterChart`、`CandlestickChart`、`StreamingLineChart`。
5. **其他控件真实参与操作**：导航、通道参数、触发、主题、反馈、菜单、进度等（清单见 §7），不是摆设。

### 1.2 非目标（本轮明确不做）

- 不接真实示波器 / 采集卡 / 串口 / 网络；不做文件导入、波形回放文件格式。
- 不做计量级精度承诺；Demo 的测量值是"教学级近似"。
- 不直接引用、不拷贝、不修改 `AwAUI-main` 里的任何源码或工程。
- **第四轮更新**：已追加 **WebAssembly 浏览器宿主**（见实施回填 9）；仍不做 Android / iOS / HarmonyOS 移动端宿主，不发布 NativeAOT。
- 不做任意公式表达式、插件系统、多窗口、数据库。
- 不为了凑控件数量而硬塞无关控件（例如日期选择器 Calendar/DatePicker 在本场景无真实用途，不列入）。

---

## 2. 技术选型与硬约束

### 2.1 与 AwAUI-main 的关系（关键）

- 工作区里的 `AwAUI-main` **只作为 API 用法参考**：可以查阅源码里的控件属性、示例写法；**绝不以 ProjectReference、链接源码、复制文件等方式进入新解决方案**。
- 新解决方案只通过 **NuGet 包**使用 AwAUI，版本统一 **0.3.8**。
  - 已核实 `AwAUI.Charts`、`AwAUI.Desktop.App`、`AwAUI.Controls.DataGrid` 等在 NuGet 上的最新版为 **0.3.8**；
  - 本地参考源码的版本是 **0.3.9**（尚未上 NuGet）。若两份资料出现 API 差异，**以 0.3.8 实际包能编译通过为准**，必要时改用 0.3.8 的等价公开 API，不修补框架源码。
- 验证手段：`dotnet list package` 能看到 0.3.8 包；`grep ProjectReference` 中不出现 `AwAUI-main`。

### 2.2 视觉栈：Fluent（默认推荐）

| 维度 | Fluent（选用） | Shadcn（未选） |
|---|---|---|
| 气质 | 桌面仪器 / 工程工具，密度高 | 现代 SaaS 仪表盘，轻盈 |
| 表格 | 自带 `AwAUI.Controls.DataGrid`（MVVM 友好） | DataTable 偏展示 |
| 控件覆盖 | Button/ComboBox/NumericUpDown/ToggleSwitch/Slider/InfoBar/Expander/Progress… | 以卡片、Sheet、Command 为主 |
| 结论 | **本 Demo 首选**：示波器是桌面仪器，且任务重点是 DataGrid | 若你更想要"网感"仪表盘，可改 D1 |

- 默认 `AwAUI.Desktop.App` 自带 Fluent 主题；深/浅色切换用 `FluentTheme.SetVariant`，紧凑密度用 `FluentTheme.SetCompact`。
- 图表颜色统一显式指定（不依赖主题自动取色），保证深浅色下都可读：CH1 蓝 `#3B82F6`，CH2 琥珀 `#F59E0B`；蜡烛图用默认的绿涨红跌。

### 2.3 运行时与工程约束

- 目标框架 `net10.0`；本机已有 SDK 11.0.101 与 net10.0 目标包（10.0.16）。
- 单窗口；默认 `1440 × 900`，最小约 `1180 × 720`。
- 包清单（全部 0.3.8）：

| 包 | 用途 |
|---|---|
| `AwAUI.Desktop.App` | 桌面宿主、UI 运行时、Fluent 主题 |
| `AwAUI.Controls.DataGrid` | DataGrid / 列 / 排序 / 编辑 |
| `AwAUI.Charts` | 6 个图表控件 + 数据模型 + ChartSyncGroup/Viewport |
| `AwAUI.Icons.Lucide` | `<Icon Document="@LucideIcons.X" />` 图标（注意：只有 34 个内置图标） |
| `AwAUI.DevTools`（仅 Debug，可选） | F12 开发调试面板 |
| `AwAUI.Mvvm`（若采用 ViewModel 适配时按需） | 可选，不强制 |

- 代码约束（来自 AwAUI 规则包）：
  - 只用 7 个内置标签：`div / text / span / img / input / textarea / svg`；绝不写 `<p>`、`<h1>`、`<button>` 等 HTML 标签。
  - 固有小写元素的属性是 `class`；组件是 `Class`。
  - 不写 Avalonia XAML、WPF、WinForms API；系统能力走 `Platform.*`。
  - 循环渲染必带 `@key`；集合变更用 `State<T>.Update(...)` 整体替换；每帧刷新不写 `State` 触发整页重建（见 §9）。
  - 图标只能用内置 34 个名字（如 `LayoutDashboard`、`RefreshCw`、`Search`、`Settings`、`Moon`、`Sun`、`TriangleAlert`、`CircleCheck`、`Info`、`X`、`Plus`、`Minus`、`LoaderCircle`、`Ellipsis`、`Copy`、`Folder`、`Check`…）；"运行/暂停"用文字符号 `▶ / ⏸`，不臆造 Play/Pause 图标名。

---

## 3. 信息架构

### 3.1 页面地图

| 页面 | 目的 | 主角控件 |
|---|---|---|
| ① 实时示波器 | 看实时波形、调信号、触发捕获 | `StreamingLineChart`、参数控件、测量卡、InfoBar |
| ② 数据分析 | 对一次捕获做多维分析 | `LineChart`、`BarChart`、`PieChart`、`ScatterChart`、`CandlestickChart`、`DataGrid`（采样点） |
| ③ 捕获历史 | 管理所有捕获记录 | `DataGrid`（历史记录）、搜索/筛选/编辑/导出 |
| ④ 设置与关于 | 主题、密度、刷新率、版本说明、控件清单 | RadioButton、ToggleSwitch、HyperlinkButton、Expander |

> 采集引擎是**应用级服务**：切到别的页面，实时采集/单次触发照样在跑；回到实时页时图表重新接上同一个环形缓冲区。

### 3.2 主窗口外壳（ASCII 线框）

```
┌─────────────────────────────────────────────────────────────────────────────────────────────┐
│  ◈ AwScope  模拟示波器 Demo                                                    [☀ 主题]     │
├──────────────────────┬──────────────────────────────────────────────────────────────────────┤
│  ▣ 实时示波器  (选中) │                                                                      │
│  ◫ 数据分析           │                       当前页面内容区                                  │
│  ▤ 捕获历史           │                                                                      │
│  ⚙ 设置与关于         │                                                                      │
│                      │                                                                      │
│  AwAUI 0.3.8 · Demo  │                                                                      │
└──────────────────────┴──────────────────────────────────────────────────────────────────────┘
```

- 外壳：`SplitView`（左侧可折叠导航）+ 顶部品牌条。
- 左侧导航用 `ListBox`（4 项，选中态与页面双向绑定）；页面切换不重建引擎。
- 右上角：主题快速切换（`ToggleButton`，Sun/Moon 图标）。
- 未保存状态：全部在内存中（Demo 不做落盘持久化；CSV 导出除外）。

---

## 4. 信号模型（`AwScope.Core`，纯 C#、无 UI 依赖）

### 4.1 默认参数

| 参数 | 默认 | 范围 / 选项 | 说明 |
|---|---|---|---|
| 采样率 fs | 100 000 Sps | 50k / 100k / 200k | 下拉选择 |
| 捕获帧长 N | 2048 点 | 固定 | 2 的幂，便于 FFT |
| 预触发点数 | 512（25%） | 固定 | 触发点前后组成完整帧 |
| 时基 | 1.0 ms/div | 0.1 / 0.2 / 0.5 / 1 / 2 / 5 ms/div | 屏幕横向 10 格；窗口时长 = 10 × 时基 |
| 垂直刻度 | 0.5 V/div | 0.1 / 0.2 / 0.5 / 1 / 2 / 5 V/div | 纵向 ±5 格，即 Y 范围 ±(5 × 刻度) |
| 刷新率 | 30 Hz | 30 / 60 | 采集循环节拍 |

| 通道参数 | CH1 默认 | CH2 默认 | 范围 |
|---|---|---|---|
| 启用 | ✅ | ✅ | — |
| 波形 | 正弦 | 正弦 | 正弦 / 方波 / 三角 / 锯齿 / 脉冲 / 白噪声 |
| 频率 | 1000 Hz | 1000 Hz | 10 – 10 000 Hz，步进 10 |
| 幅值（峰值） | 2.0 Vp | 1.5 Vp | 0 – 5 Vp，步进 0.1 |
| 偏置 | 0 V | 0 V | −2 – 2 V，步进 0.05 |
| 相位 | 0° | 90° | 0 – 360°，Slider |
| 占空比 | 50% | 50% | 5 – 95%，仅方波/脉冲可调 |
| 噪声（RMS） | 0.05 Vrms | 0.03 Vrms | 0 – 1 Vrms，Slider |
| 轨迹颜色 | #3B82F6 蓝 | #F59E0B 琥珀 | ColorPicker |

**默认画面**：CH1 正弦 1 kHz / 2.0 Vp，CH2 同频 1.5 Vp、相位 90° → 双通道同频的正交信号，XY 视图正好是一个椭圆（李萨如图），谐波柱状图只有基波，能量饼图以基波为主。

### 4.2 波形公式

设相位累加角 θ（每采样前进 `2π·f/fs`，初值 = 相位参数），`frac(x) = x − floor(x)`，d 为占空比（0–1）：

| 波形 | 归一化 shape(θ) | 说明 |
|---|---|---|
| 正弦 Sine | `sin θ` | — |
| 方波 Square | `frac(θ/2π) < d ? +1 : −1` | 双极性；d 可调 |
| 三角 Triangle | `(2/π)·asin(sin θ)` | 值域 ±1 |
| 锯齿 Sawtooth | `2·frac(θ/2π) − 1` | 上升沿锯齿，值域 ±1 |
| 脉冲 Pulse | `frac(θ/2π) < d ? +1 : 0` | 单极性 0…+1 |
| 白噪声 Noise | `g ~ N(0,1)`（Box–Muller，带种子 PRNG） | 忽略频率/相位/占空比 |

最终输出：`y[n] = Offset + Amplitude × shape(θ) + NoiseVrms × g₂[n]`。
（白噪声波形的 `Amplitude` 充当噪声标准差；其他波形用幅值放大 shape。）

- **相位连续**：每个通道维护相位累加器，改频率时下一采样继续累加，不重置相位、不产生跳变。暂停→继续不丢相位。
- **可复现**：噪声用固定种子 × 采样序号的 PRNG；同一配置 + 同一种子生成完全相同的数据（单测要用）。
- **采样序号** `long n` 单调递增，时间 `t = n / fs`；输出数组用 `double[]`。

### 4.3 采样引擎与实时显示

- 引擎按刷新率节拍运行（默认 30 Hz）：每拍根据真实经过时间生成应补的采样数（`Δn = round(fs·Δt)`，单拍上限 0.25 s，防止页面卡顿后暴冲），写到两个通道的 `RingBufferSeries`。
- 实时图的环形缓冲容量 = `fs × (10 × 时基)` 个采样，即"屏幕上 10 格正好是这段时间"。
  - 默认：100 k × 10 ms = **1000 点/通道**；最大（200 k、5 ms/div）= 10 000 点/通道。
  - 每拍产生的采样往往多于窗口容量（30 Hz → 约 3333 点/拍）；`RingBufferSeries` 自动只保留最新的窗口长度——**图表每帧显示的是"最新一屏"的真实采样**。
- 时基/采样率/垂直刻度变化：
  - 时基或采样率变化 → 重建环形缓冲容量（用最近样本回填，尽量不空屏）；
  - 垂直刻度变化 → 只改 `YMin/YMax = ±(5 × 刻度)`，环形缓冲不动。
- 图表 X = 时间（ms，自启动/重置起持续增长）；Y = 电压 V。
- 引擎自身持有两个通道的 `RingBufferSeries`（`AwAUI.Charts` 的类型），页面只负责把 `StreamingLineChart.Series` 指过去。

### 4.4 六个 Chart 控件的用途映射（全部来自同一份数据）

| 控件 | 所在页面 | 卡片标题 | 数据怎么来的 | 主要属性 / 交互 |
|---|---|---|---|---|
| `StreamingLineChart` | 实时示波器 | 实时波形 | 采集引擎的 `RingBufferSeries`，每拍 `Add` + `InvalidateData()` | `Series`、`YMin/YMax`、`ShowGridLines`、`ShowCrosshair`、`HoveredChanged` 光标读数 |
| `LineChart` | 数据分析 | 时域波形 | 捕获帧 2048 点：`ChartPoint(x=ms, y=V)`，每通道一条 `ChartSeries` | `ShowMarkers=false`；`Smooth` 平滑开关；`ShowArea` 面积开关；通道显隐 |
| `BarChart` | 数据分析 | 谐波幅值 | 对捕获帧做 Hann 窗 FFT，取 1–10 次谐波峰值幅值（V） | 分类 `1次…10次`；每通道一条 `ChartSeries`；`Mode` Grouped/Stacked 切换；`ShowValueLabels` |
| `PieChart` | 数据分析 | 能量构成 | 由 FFT 功率分解：直流 / 基波 / 谐波 / 噪声四部分占总功率的百分比 | `Slices`；`InnerRadiusRatio` 0.62↔0 环形/实心切换；通道切换；`ShowSliceLabels` |
| `ScatterChart` | 数据分析 | XY 模式（李萨如） | 同一采样时刻的两通道电压配对 `(CH1[i], CH2[i])`，抽稀到 ≤ 600 点 | `ScatterSeries`、`ScatterPoint`（半径/颜色）；CH2 关闭时退化为「时间–电压」散点 |
| `CandlestickChart` | 数据分析 | 分段 OHLC | 把 CH1 捕获帧按时间等分 32 段：开=段首、收=段末、高=段内最大、低=段内最小 | `OhlcCandle`、`CandleWidthRatio`、绿涨红跌；可选 CH1/CH2 |

**为什么这样分**（不是硬凑）：

- 时域连续曲线 → `LineChart`；实时高频滚动 → `StreamingLineChart`（它才是为流式更新设计的）。
- 谐波按"离散的阶次"比较 → `BarChart`（分组/堆叠都自然）。
- "能量由哪几部分构成" → `PieChart`（占比语义天然）。
- 双通道同频不同相 → `ScatterChart` 的李萨如图形是最经典的示波器功能 XY 模式。
- 波形分段统计的"首/末/峰/谷"正好是 OHLC 四元组 → `CandlestickChart`；它展示的是波形的**逐段包络/趋势**，不是金融数据。
- 若某个通道未启用：Line/Bar 少一条序列，Pie/OHLC 通道下拉只剩可用通道，XY 走退化方案；不会出现空白图表或假数据。

**注意**：`AwAUI.Charts` 的图表没有独立的 X/Y 轴标题属性；轴的含义写在每张卡片标题下的说明文字里。

### 4.5 测量与派生数据（`SignalAnalyzer`）

对一次捕获（或实时窗口的最新 2048 点）计算，测量通道默认 CH1，可切换 CH2：

| 指标 | 算法 | 单位 |
|---|---|---|
| Vmax / Vmin | 样本最大 / 最小 | V |
| Vpp | Vmax − Vmin | V |
| Vavg | 均值（直流分量） | V |
| Vrms | √(mean(y²))（含直流） | V |
| 频率（实测） | 以均值为阈值、带迟滞的上升过零检测；相邻过零点线性插值求平均周期 → 1/周期；过零不足 2 次显示 `—` | Hz |
| 周期 | 1 / 实测频率 | ms |
| 占空比 | 一个周期内高于均值的时间占比 | % |
| THD | FFT 得基波幅度 h1 与 2–10 次谐波幅度 h2…h10：`√(Σhₖ²)/h1 × 100%` | % |
| SNR（估算） | `10·log10((h1²+Σhₖ²)/2 ÷ P_其余交流)`，上限 60 dB，噪声接近 0 显示 `> 60` 或 `—` | dB |

**FFT**：自实现 radix-2 复数 FFT（2048 点）；加 Hann 窗；单边幅度谱 `Aₖ = 2·|Xₖ|/Σw`；基波 k1 为去直流后谱峰；第 k 次谐波在 `k·f1` 对应频点邻域取局部峰。纯 C#、无第三方数值库。

**能量构成（PieChart）**：`P_DC = Vavg²`；`P_fund = h1²/2`；`P_harm = Σ_{k=2..10} hₖ²/2`；`P_noise = Vrms² − P_DC − P_fund − P_harm`（下限 0，残余并入噪声）；再归一化为 100%。四片：基波 / 谐波 / 噪声 / 直流。

**分段 OHLC（CandlestickChart）**：收集到的帧按时间等分 32 段（每段 64 点）；`open=y[段首]`，`close=y[段末]`，`high=max(段)`，`low=min(段)`；x = 段中点时间(ms)，label = 该段起始时间。全部来自生成数据，保证 `high ≥ max(open, close)`、`low ≤ min(open, close)`。

**XY 散点（ScatterChart）**：`stride = ceil(2048 / 600) = 4` → 512 个点 `(CH1[i], CH2[i])`，半径约 3，低透明度叠加；两通道必须同一采样时刻（同一采集帧天然同步）。CH2 未启用时：X=时间 ms、Y=CH1 电压，同样抽稀，卡片副标题会说明。

**谐波柱状图**：分类 10 个（1次…10次），每启用通道一列，值为该次谐波幅度（V，峰值）。方波 → 奇次谐波明显；正弦 → 只有第 1 根高柱；直观。

### 4.6 单次触发（边沿触发）

- 配置：触发源（仅启用通道，默认 CH1）、边沿（上升沿/下降沿）、电平（−5…+5 V，步进 0.05）。
- 流程（`采集状态机`）：

```
运行中 Running ──点击「单次触发」──▶ 待触发 Armed
   ▲                                  │  采样流中检测到电平穿越（带迟滞带，防噪声抖动）
   │ 取消 / 暂停                       ▼
   └────────────────────────────── 收集中 Collecting（已过触发点，继续采到 2048 点）
                                      │ 采满
                                      ▼
                              已捕获 Captured → 自动暂停、写入历史、设为分析对象、InfoBar 成功提示
```

- 预触发 512 点取自触发电平穿越之前的滚动历史；触发点记为帧内索引 512（在采样点表里标"触发"）。
- 迟滞：上升沿要求先低于 `电平 − 迟滞` 再上穿 `电平`；下降沿反之（迟滞取 `max(0.02 V, 2% × 垂直刻度)` 量级，实现时定值）。
- 等待期间：InfoBar 显示"等待触发：CH1 ↑ 0.00 V"（Warning），旁边 `ProgressRing` 转动；「单次触发」按钮变为「取消等待」。采集中用 `ProgressBar` 显示已采点数/2048。
- 超时：不自动超时，一直等待直到触发或被取消（示波器的 Normal 模式行为）；提示文字说明如何取消。
- 暂停会取消等待。捕获完成后引擎暂停（冻结画面），按「运行」继续。

### 4.7 预设方案（ComboBox + 「应用」按钮）

| 预设 | CH1 | CH2 | 想让你看到 |
|---|---|---|---|
| 双通道正交（默认） | 正弦 1 kHz，2.0 Vp，0°，噪声 0.05 | 正弦 1 kHz，1.5 Vp，90°，噪声 0.03 | XY 椭圆；Pie 基波为主 |
| 方波谐波 | 方波 1 kHz，2.0 Vp，占空比 50%，噪声 0.03 | 关闭 | Bar 奇次谐波；THD ≈ 48% |
| 三角波 | 三角 2 kHz，1.5 Vp，噪声 0.04 | 关闭 | 谐波按 1/k² 衰减 |
| 锯齿波 | 锯齿 1 kHz，2.0 Vp，噪声 0.05 | 关闭 | 全次谐波可见 |
| 脉冲波 | 脉冲 2 kHz，1.5 Vp，占空比 20%，噪声 0.02 | 关闭 | 占空比改变频谱包络 |
| 噪声与弱信号 | 白噪声，幅值 1.0，噪声 0.05 | 正弦 500 Hz，1.2 Vp，0°，噪声 0.03 | Pie 出现可见噪声片；SNR 变化 |

应用预设 = 一次性写入两通道参数 + 启用状态 + 时基/垂直刻度/采样率；InfoBar 提示"已应用预设：方波谐波"。

### 4.8 启动时的示例捕获

- 应用启动即离线生成 **6 条** 示例捕获（对应 §4.7 的预设，名称带「示例 ·」前缀；时间戳为启动前几分钟），这样：
  - 数据分析页一打开就有 5 张图和 2048 行采样点表；
  - 捕获历史页一打开就有可排序/筛选/编辑/导出的多列数据。
- 默认分析对象 =「示例 · 双通道正交」。
- 示例捕获与实时捕获走同一套生成 + 分析代码（离线调用 `SignalGenerator` 生成 2048 点，不经过时钟）。
- 历史为空时的空态：表格区显示提示文案 + 「去实时示波器」按钮。

---

## 5. 页面详细设计

### 5.1 页面①：实时示波器

**线框（1440×900 参考）**

```
┌ 实时示波器 ────────────────────────────────────────────────────────────────────────────────┐
│ ⓘ InfoBar: 运行中 · 100 kSps · 时基 1.0 ms/div · 垂直 0.5 V/div · 等待触发：CH1 ↑ 0.00 V   │
│ [▶ 暂停] [单次触发] [自动设置] [清除]   预设 [双通道正交 ▾] [应用]   [保存当前帧]          │
│ ┌───────────────────────────┐ ┌─────────────────────────────────────────────────────────┐ │
│ │ 通道参数  [CH1] [CH2]     │ │ 测量 (CH1 ▾)   Vpp 4.02V │ Vrms 1.42V │ 频率 1.000kHz │ │
│ │ ☑ 启用 CH1                │ │ Vmax 2.03V │ Vmin −1.99V │ Vavg 0.01V │ THD 0.12%       │ │
│ │ 波形   [正弦波 ▾]         │ │ 占空比 50.0% │ 周期 1.000ms │ SNR 34 dB                     │ │
│ │ 频率   [1000   ] Hz       │ ├─────────────────────────────────────────────────────────┤ │
│ │ 幅值   [2.00   ] Vp       │ │ 实时波形 — StreamingLineChart（CH1 蓝 / CH2 琥珀）       │ │
│ │ 偏置   [0.00   ] V        │ │                                                         │ │
│ │ 相位   [●─────] 0°        │ │     /\    /\    /\    /\   ← CH1 / CH2 叠加              │ │
│ │ 占空比 [●─────] 50% (禁用)│ │  ─/  \──/  \──/  \──/  \──                               │ │
│ │ 噪声   [●─────] 0.05 Vrms │ │ ─────────────────────────────────────────   时间 ms      │ │
│ │ 颜色   [■ #3B82F6]        │ └─────────────────────────────────────────────────────────┘ │
│ ├───────────────────────────┤ 光标: t=3.21 ms · CH1=+1.42 V · CH2=−0.77 V                  │ │
│ │ ▸ 触发设置 (Expander)     │ 已采 812 / 2048 ███████░░░░░ (ProgressBar，仅单次采集时)     │ │
│ │   源 [CH1▾] 边沿 ○上升 ●下降│                                                             │ │
│ │   电平 [0.00] V            │                                                              │ │
│ ├───────────────────────────┤                                                              │ │
│ │ ▸ 显示设置 (Expander)     │                                                              │ │
│ │   时基 [1.0 ms/div▾]      │                                                              │ │
│ │   垂直 [0.5 V/div▾]       │                                                              │ │
│ │   采样率 [100 kSps▾]      │                                                              │ │
│ │   ⬤ 显示网格  ⬤ 十字光标  │                                                              │ │
│ └───────────────────────────┘                                                              │ │
└────────────────────────────────────────────────────────────────────────────────────────────┘
```

**A. 运行工具条（顶部一行）**

| 控件 | 行为 |
|---|---|
| `ToggleButton` "⏸ 暂停 / ▶ 运行" | 运行态高亮。暂停：停止采样、保留画面、取消等待中的单次触发；运行：继续采样（相位连续） |
| `Button` "单次触发"（强调色） | 进入 Armed。等待中文字变为"取消等待"，再次点击取消 → 回到运行 |
| `Button` "自动设置" | 由当前最新数据自动算：垂直刻度（让最大绝对值约占 4 格）、时基（让最低启用频率约显示 3–5 个周期）、触发电平（取测量通道均值）。InfoBar 回报"自动设置完成：0.5 V/div · 0.5 ms/div" |
| `Button` "清除" | 清空双通道环形缓冲（屏幕变空、继续采）；不删除历史 |
| `ComboBox` 预设 + `Button` "应用" | 选预设 → 应用（见 §4.7） |
| `Button` "保存当前帧" | 把环形缓冲里最新的 2048 点打包成捕获（不足 2048 时提示"缓冲数据不足，请稍候"），写入历史、设为分析对象、InfoBar 成功 |

**B. 通道参数区（左列，宽约 320px）**

- `TabControl` 两个页签：CH1 / CH2（`TabItem`），各自一套相同字段；切换不影响信号。
- 字段（见 §4.1 表）：`CheckBox` 启用；`ComboBox` 波形；`NumericUpDown` 频率/幅值/偏置；`Slider` 相位/占空比/噪声 + 右侧数值文本（滑块要能精确到 1°/1%/0.01 V 可再配 NumericUpDown，实现时取其一，保证可读）；`ColorPicker` 轨迹颜色。
- 禁用联动：占空比仅在方波/脉冲时启用；白噪声时频率/相位/占空比禁用；通道未启用时该页其余字段禁用（视觉变灰）。
- 修改即时生效（下一拍采样使用新参数）；频率/幅值越界由控件的 Min/Max 限制。

**C. 触发设置 / 显示设置（左列 `Expander`）**

- 触发设置：`ComboBox` 触发源（仅已启用通道）、`RadioButton` 上升沿/下降沿、`NumericUpDown` 触发电平、说明文字"单次捕获 2048 点 · 预触发 512 点"。
- 显示设置：`ComboBox` 时基、垂直刻度、采样率；`ToggleSwitch` 显示网格；`ToggleSwitch` 显示十字光标。
  - 当 `fs < 8 × max(启用通道频率)`：InfoBar Warning "采样率偏低，测量精度可能下降（建议 ≥ xx kSps）"。
  - 没有任何启用通道：Warning "请至少启用一个通道"，实时图空白。
  - 频率超出奈奎斯特极限的情况由参数范围杜绝（f ≤ 10 kHz 且 fs ≥ 50 kSps）。

**D. 测量卡（图上方，`ItemsRepeater`）**

- 卡片：指标名 + 数值（等宽数字）+ 单位；`ToolTip` 悬停解释该指标算法；右侧一个 `ComboBox` 选择"测量通道"（CH1/CH2，仅启用通道）。
- 10 项：Vpp、Vmax、Vmin、Vrms、Vavg、频率、周期、占空比、THD、SNR。
- 更新节奏：每 4 拍（≈7.5 Hz）刷新一次，避免数字闪烁与整页重建；数值型不适用时显示 `—`。
- 无启用通道时全部 `—`。

**E. 实时波形图**

- `StreamingLineChart`，高度约 340px，`ShowLegend=true`、`ShowTooltip=true`、`ShowCrosshair` 跟随"显示十字光标"开关、`ShowGridLines` 跟随开关。
- `Series` = 引擎的 `RingBufferSeries` 列表（CH1 蓝 / CH2 琥珀）；`YMin/YMax = ±5×垂直刻度`。
- `HoveredChanged` → 图下方"光标读数"：`t = … ms · CH1 = … V · CH2 = … V`；离开时恢复提示语。
- 仅当 CH1 或 CH2 禁用时，对应序列 `IsVisible=false` 或不加入。

**F. InfoBar（页顶）**

- 用一条 InfoBar 表达优先级最高的状态：
  - 运行中 → Informational："运行中 · 100 kSps · 时基 1.0 ms/div"
  - 已暂停 → Informational："已暂停（按「运行」继续）"
  - 等待触发 → Warning："等待触发：CH1 ↑ 0.00 V … 可点「取消等待」"
  - 捕获完成 → Success："捕获完成：已加入历史并设为分析对象"
  - 采样率偏低/无启用通道 → Warning。
- 操作反馈（应用预设、自动设置完成、清除、缓冲不足）临时用 Success / Warning 文案覆盖几秒，然后回到实时状态（实现上用状态消息 + 定时回退）。

### 5.2 页面②：数据分析

**线框**

```
┌ 数据分析 ────────────────────────────────────────────────────────────────────────────────┐
│ 分析对象 [示例 · 双通道正交 (12-23 10:20) ▾]   采样率 100 kSps · 2048 点 · 触发 CH1↑0.00V │
│ ┌───────────────────────────────────────────────────────────────────────────────────────┐ │
│ │ 时域波形 — LineChart        [☑ 平滑] [☐ 面积] [☑ 显示 CH1] [☑ 显示 CH2]               │ │
│ │      /\      /\      /\      /\      /\                                               │ │
│ └───────────────────────────────────────────────────────────────────────────────────────┘ │
│ ┌──────────────────────────────────────────┐ ┌───────────────────────────────────────────┐ │
│ │ 谐波幅值 — BarChart [分组|堆叠] [☑ 数值]  │ │ 能量构成 — PieChart  [环形|实心] [CH1 ▾]   │ │
│ │       █   ▂   ▃   ▁ … 1~10 次            │ │          ╭─────╮  基波 97%                 │ │
│ └──────────────────────────────────────────┘ └───────────────────────────────────────────┘ │
│ ┌──────────────────────────────────────────┐ ┌───────────────────────────────────────────┐ │
│ │ XY 模式 — ScatterChart（CH1 → X，CH2 → Y）│ │ 分段 OHLC — CandlestickChart（32 段）[CH1▾]│ │
│ │            .-''''-.                      │ │   ▮▮ ▯▯ ▮▮ ▯▯ ▮▮                          │ │
│ └──────────────────────────────────────────┘ └───────────────────────────────────────────┘ │
│ ┌───────────────────────────────────────────────────────────────────────────────────────┐ │
│ │ 采样点明细 — DataGrid · 2048 行 · 点击列头排序 · 选中一行查看读数                        │ │
│ │   #  │ 时间 (ms) │ CH1 (V) │ CH2 (V) │ 标记                                          │ │
│ │   0  │  0.0000   │ 0.031   │ −1.492  │                                              │ │
│ │  512 │  5.1200   │ 0.000   │  1.500  │ 触发                                         │ │
│ │  …   │  …        │  …      │  …      │                                              │ │
│ └───────────────────────────────────────────────────────────────────────────────────────┘ │
└───────────────────────────────────────────────────────────────────────────────────────────┘
```

**A. 分析对象栏**

- `ComboBox` 列出所有捕获（名称 + 时间），选中即切换 `ActiveCapture` → 6 张图（5 图+表）全部刷新；右侧元信息：采样率、点数 2048、触发电平。
- 空态：无捕获时显示提示 + 「去实时示波器」按钮。

**B. 五张图卡（每张：标题 + 一句"这是什么"说明 + 交互 + 图）**

1. **时域波形 · `LineChart`**（整行宽）
   - 数据：CH1/CH2 各一条 `ChartSeries`（`ChartPoint` 用数值 X=ms、Y=V，不用类别标签）。
   - 交互：`ToggleButton` 平滑（`Smooth`）；`ToggleButton` 面积（切换所有序列 `ShowArea`，`AreaOpacity≈0.15`）；`CheckBox` 显示 CH1/CH2（只影响该图，不改采集通道的启用状态）。
   - `ShowMarkers=false`、`ShowLegend=true`、`ShowCrosshair=true`、`ShowTooltip=true`。
   - 说明："捕获帧的原始时域波形，X=时间 ms，Y=电压 V；尖峰/谐波在其中可见。"

2. **谐波幅值 · `BarChart`**
   - 数据：`Categories` = ["1次" … "10次"]；每条启用通道一条 `ChartSeries`，值为 1–10 次谐波幅度（V）。
   - 交互：`ToggleButton` 在 `BarChartMode.Grouped` / `Stacked` 间切换；`CheckBox` 显示数值标签（`ShowValueLabels`）。
   - 说明："对捕获帧做 Hann 窗 FFT 得到的各次谐波峰值幅度。"

3. **能量构成 · `PieChart`**
   - 数据：四片 PieSlice（基波/谐波/噪声/直流），值 = 该部分占总功率的百分比（和为 100）。
   - 交互：`ToggleButton` 环形（`InnerRadiusRatio=0.62`）/实心（0）；`ComboBox` 通道 CH1/CH2；`ShowSliceLabels=true`。
   - 说明："各功率成分占总功率的比例；噪声片 = 交流总功率减去 1–10 次谐波后的剩余。"

4. **XY 模式 · `ScatterChart`**
   - 数据：`ScatterSeries` 一个系列；`ScatterPoint(CH1[i], CH2[i], radius≈3)`，stride=4 → 512 点。`PointOpacity ≈ 0.55`。
   - CH2 未启用的捕获：退化显示 (时间 ms, CH1 电压) 的散点，副标题说明。
   - 说明："每个点取同一采样时刻的两通道电压 → 李萨如图形；默认两通道同频、相差 90° → 椭圆。"

5. **分段 OHLC · `CandlestickChart`**
   - 数据：32 根 `OhlcCandle`，`x`=段中点时间 ms、`label`=段起始 ms；`Open=首点，High=段最大，Low=段最小，Close=末点`；绿涨红跌（默认色）；`CandleWidthRatio≈0.65`。
   - 交互：`ComboBox` 通道（CH1/CH2，仅启用通道）；`ShowGridLines`/`ShowLegend` 默认按主题。
   - 说明："每根蜡烛是一段波形的统计：开=段首、收=段末、高=段内峰、低=段内谷。"

**C. 采样点明细 · `DataGrid` #1**

- 行模型 `SampleRow`：`Index`(int)、`TimeMs`(double)、`Ch1V`(double)、`Ch2V`(double)、`Marker`(string，触发点=「触发」，其余空)。
- 列（`DataGridTextColumn`，建议用强类型 `Create<TRow,TValue>` / `FormatString` 避免字符串反射绑定）：
  | 列 | 格式 | 宽 |
  |---|---|---|
  | `#` | 整数 | 60 |
  | 时间 (ms) | F4 | 110 |
  | CH1 (V) | F3 | 110 |
  | CH2 (V) | F3 | 110 |
  | 标记 | 文本（触发点高亮） | 80 |
- 属性：`IsReadOnly=true`、`CanUserSortColumns=true`、`SelectionMode=Single`、`RowHeight≈30`、`HeadersVisibility=Column`、`IsVirtualized=true`（在受限高度容器内 `flex:1;min-height:0`）。
- 交互：点击列头排序；`SelectedIndexChanged` → 图下方状态栏显示「已选采样点 #512 · t=5.1200 ms · CH1=… · CH2=…」。
- 空态：无数据时显示提示。
- （可选 P1）选中行 → 用 `ChartSyncGroup.SharedCrosshairX` 在 `LineChart` 上打一条垂直游标；若 0.3.8 表现不稳定，就只保留状态栏读数。

**D. 可交互项的刷新**

- 图表的显示开关（平滑/面积/显隐/堆叠/环形）只改显示用的数据或属性，不重算 FFT；只有切换"分析对象"才用缓存好的 `AnalysisResult` 重建全部图表数据。

### 5.3 页面③：捕获历史

**线框**

```
┌ 捕获历史 ────────────────────────────────────────────────────────────────────────────────┐
│ [🔍 搜索名称 / 备注 / 波形……]  波形 [全部 ▾]  [重置筛选]    历史容量 6/100 █░░░░░░░░░░      │
│                                                    [⇄ 载入分析] [删除选中] [导出 CSV ▾]    │
│ ┌───────────────────────────────────────────────────────────────────────────────────────┐ │
│ │ 名称             │时间      │波形 │设定频率│实测频率│幅值│ Vpp │Vrms│ THD │SNR │备注(可编辑)│ │
│ │ 示例·双通道正交   │12-23 10:20│正弦 │1000 Hz│1000.1 Hz│2.0│4.02│1.42│0.12%│34.1│示例        │ │
│ │ 示例·方波谐波     │12-23 10:19│方波 │1000 Hz│999.8 Hz │2.0│4.03│2.01│47.9%│30.2│            │ │
│ │ 单次触发 #7       │12-23 10:25│正弦 │…      │…        │…  │…   │…   │…    │…   │            │ │
│ │  …  （虚拟化，横向可滚动）                                                              │ │
│ └───────────────────────────────────────────────────────────────────────────────────────┘ │
│ 已选 1 条：示例·双通道正交    [载入到数据分析 →]   备注支持双击单元格内联编辑               │
└───────────────────────────────────────────────────────────────────────────────────────────┘
```

**A. 筛选与工具**

| 控件 | 行为 |
|---|---|
| `TextBox` 搜索 | 对 名称 / 备注 / 主波形名 做不区分大小写子串过滤（输入即筛） |
| `ComboBox` 波形 | 全部 / 六种波形（按记录主通道波形筛） |
| `Button` "重置筛选" | 清空搜索 + 波形=全部 |
| `SplitButton` "导出 CSV" | 主操作=导出当前筛选结果；下拉=导出选中 / 导出全部 → 走 `Platform.Files.PickSaveFileAsync`（非 WinForms 对话框），UTF-8 带 BOM |
| `Button` "删除选中" | 删除 DataGrid 选中的记录（无选中时禁用）；InfoBar 显示删除条数 |
| `Button` "载入分析" | 把当前选中记录设为 `ActiveCapture` 并切到「数据分析」页 |
| `DropDownButton`「更多 ⋯」 | `MenuFlyout`：恢复示例数据（重置为 6 条示例）/ 清空历史 |
| `ProgressBar` | 历史容量 n/100（达到上限时旧记录被淘汰，或提示已满——默认：超过 100 条时移除最旧） |

**B. 捕获历史 · `DataGrid` #2（主表，占满剩余高度）**

- 列（约 11–12 列，横向可滚动）：

| 列 | 来源 | 可编辑 |
|---|---|---|
| 名称 | CaptureRecord.Name | ✅（可选，默认只读？→ 本轮：可编辑） |
| 时间 | CreatedAt 本地时间 `MM-dd HH:mm:ss` | ❌ |
| 波形（主通道） | 优先 CH1；CH1 关闭时取 CH2 | ❌ |
| 设定频率 Hz | 主通道 FrequencyHz | ❌ |
| 实测频率 Hz | AnalysisResult（无 → `—`） | ❌ |
| 幅值 Vp | 主通道 AmplitudeVp | ❌ |
| Vpp V | 实测 | ❌ |
| Vrms V | 实测 | ❌ |
| THD % | 实测 | ❌ |
| SNR dB | 实测 | ❌ |
| 备注 | CaptureRecord.Note | ✅ **内联编辑** |

- 能力：`CanUserSortColumns=true`（点击表头排序）；`SelectionMode=Extended`（Ctrl/Shift 多选）；`IsReadOnly=false`，只有 名称/备注 列 `IsReadOnly=false`，其余列只读；`RowHeight≈32`；虚拟化；`RowHeight`、`GridLines` 使用 Fluent 默认观感。
- 默认按创建时间倒序（最新在最上）。排序后仍能正确编辑/删除对应记录（以行对象为准，不按显示索引硬编码）。
- `SelectionChanged` / `SelectedIndexChanged` → 底部"已选 n 条" + 启用/禁用按钮。
- 单行双击进入编辑；回车/失焦提交 → 写回 `CaptureRecord`，搜索立刻反映新备注。
- 空态（历史为空或筛选无结果）：文案 + 「重置筛选」/「去实时示波器」按钮。
- 新增捕获（单次触发 / 保存当前帧）→ 列表顶部插入并（可选）自动滚动到顶；InfoBar 成功。达到 100 条上限 → 去掉最旧一条并在 InfoBar 里说明。

**C. 状态反馈**

- 删除 / 导出 / 清空 / 恢复示例等都用 InfoBar：成功（Success）、取消保存对话框（Informational）、失败（Error）。导出成功显示文件名。

### 5.4 页面④：设置与关于

- **外观**
  - `RadioButton` 组：跟随系统 / 浅色 / 深色 → `FluentTheme.SetVariant(root, …)`；立即生效。
  - `ToggleSwitch`：紧凑密度 → `FluentTheme.SetCompact(root, …)`；立即生效；全应用生效。
  - （可选 P1）主题/密度写入 `Platform.Preferences`，下次启动恢复。
- **采集**
  - `ComboBox` 刷新率：30 / 60 Hz（改后引擎节拍即时调整）。
- **关于**
  - 产品名 / 版本 v0.1.0 / "教学演示程序，非真实测量仪器"。
  - "界面与控件：AwAUI 0.3.8（NuGet） · .NET 10 · Fluent 主题"。
  - `HyperlinkButton`「AwAUI 官方文档」→ 通过 `Platform.Launcher.LaunchUriAsync` 打开 `https://awaui.com/docs`（HyperlinkButton 本身不会自动打开，需接 `OnNavigate`）。
  - `Expander`「本 Demo 用到的控件与图表」：列出 §7 的清单（文字），方便验收对照。
  - 「重新载入示例数据」按钮（可选，与历史页 More 菜单重复可省）。

---

## 6. 数据模型与模块边界

### 6.1 `AwScope.Core`（纯 C# 类库，**不含任何 AwAUI 引用**）

| 类型 | 说明 |
|---|---|
| `WaveformKind` | Sine / Square / Triangle / Sawtooth / Pulse / Noise |
| `ChannelSettings` | 启用、波形、频率、幅值、偏置、相位、占空比、噪声、显示名 |
| `TriggerEdge`、`TriggerSettings` | SourceChannel(0/1)、Edge、LevelV |
| `AcquisitionSettings` | SampleRate、CaptureLength=2048、PreTrigger=512、RefreshHz |
| `SignalGenerator` | 每通道相位累加器 + 带种子 PRNG；`GenerateBlock(channel, settings, n)`；离线 `GenerateFrame(...)` |
| `TriggerDetector` | 迟滞边沿检测；输入采样流 → 触发点索引 / 未触发；预触发滚动缓冲由 Desktop 引擎维护亦可 |
| `Fft` | radix-2 FFT（2048）、Hann 窗、单边幅度谱 |
| `Metrics` | Vmax…SNR 的数值集合（不可测为 `double.NaN`） |
| `HarmonicAmplitude` | 次数、幅度 V |
| `EnergyShare` | 名称、百分比 |
| `OhlcSegment` | X、O/H/L/C、Label |
| `ScatterSample` | X、Y |
| `AnalysisResult` | `Metrics`（每通道）、`Harmonics`、`EnergyShares`、`OhlcSegments`、`Spectrum` 等（缓存） |
| `SignalAnalyzer` | 由 `double[]` 帧 + 采样率 → `AnalysisResult`；纯函数，无副作用 |
| `CaptureRecord` | Id、Name、CreatedAt、Source、通道/触发/采样设置快照、Ch1[]/Ch2[]、TriggerIndex、Note、`AnalysisResult` 缓存、IsExample |
| `CsvExporter` | 历史记录 / 采样点 → CSV 文本（纯函数，可单测） |
| `WaveformMath` 等辅助 | RMS、过零、去直流等 |

### 6.2 `AwScope.Desktop`（AwAUI 应用，WinExe）

| 模块 | 说明 |
|---|---|
| `Program.cs` | `AwAppBuilder.Create()…Run<AwScopeApp>(args)`；`#if DEBUG` 挂 `.UseDevToolsPanel()` |
| `AwScopeApp` / `App.awaui` | `Application`：主窗口标题/尺寸/最小尺寸；根 `SplitView` 外壳；页面切换；全局主题状态 |
| `Pages/ScopePage.awaui` | 实时示波器 |
| `Pages/AnalysisPage.awaui` | 数据分析（5 图 + 采样 DataGrid） |
| `Pages/HistoryPage.awaui` | 捕获历史（历史 DataGrid + 工具条） |
| `Pages/SettingsPage.awaui` | 设置与关于 |
| `Components/MetricCard.awaui` | 测量卡片 |
| `Components/ChannelEditor.awaui` | 单通道参数表单（CH1/CH2 复用） |
| `Components/ChartCard.awaui`（可选） | 卡片外壳：标题 + 说明 + 右上操作 |
| `Services/AcquisitionEngine.cs` | 采集循环；持有 `RingBufferSeries` ×2；运行/暂停；单次触发状态机；自动设置计算；事件 `FrameReady`/`TriggerProgress`/`CaptureCompleted`/`LiveMetricsChanged` |
| `Services/CaptureStore.cs` | `State<IReadOnlyList<CaptureRecord>>` 历史（上限 100）+ active capture；Add/Remove/UpdateNote/Filter/ResetDemoData；事件或状态驱动 DataGrid |
| `Services/Presets.cs` | 6 个预设的参数表 |
| `Services/CsvExportService.cs`（或直接 Core） | 调 Platform.Files 写文件 |
| `ViewModels/SampleRow.cs`、`CaptureRow.cs` | DataGrid 行模型（普通类，必要时 INotifyPropertyChanged 适配） |
| `_Imports.awaui`、`Styles/app.css` | 命名空间导入、样式 |

**依赖方向**：`AwScope.Desktop → AwScope.Core`；`AwScope.Core` 不引用 AwAUI；`tests → Core`。禁止反向依赖、禁止 UI 直接写信号公式。

### 6.3 解决方案结构（编码阶段生成）

```
09-AwAUI/
├─ AwScope.sln
├─ docs/
│  └─ AwScope-设计文档-v0.1.md        ← 本文档
├─ src/
│  ├─ AwScope.Core/                   net10.0 classlib
│  └─ AwScope.Desktop/                net10.0 WinExe（AwAUI）
├─ tests/
│  └─ AwScope.Core.Tests/             xUnit
├─ AwAUI-main/                        （只读参考，不进入解决方案）
└─ AwAUI-main.zip / rule.txt / 新建文件夹/   （原样保留）
```

---

## 7. 控件使用清单（"其他控件也要用"的落点）

### 7.1 图表控件（6/6）

| 控件 | 使用位置 | 说明 |
|---|---|---|
| `StreamingLineChart` | 实时示波器 | 实时双通道波形，`RingBufferSeries` + `InvalidateData` |
| `LineChart` | 数据分析 · 时域波形 | 双通道叠加、平滑/面积开关、十字光标与悬停 |
| `BarChart` | 数据分析 · 谐波幅值 | 1–10 次谐波，Grouped/Stacked 切换、数值标签 |
| `PieChart` | 数据分析 · 能量构成 | 四片功率占比，环形/实心切换、通道切换 |
| `ScatterChart` | 数据分析 · XY 模式 | 李萨如散点，512 点 |
| `CandlestickChart` | 数据分析 · 分段 OHLC | 32 根波形分段蜡烛 |

### 7.2 其他控件（按用途分组，均为 P0，除非注明）

| 控件 | 用在哪 | 用来做什么 / 交互 |
|---|---|---|
| `SplitView` | 外壳 | 左侧导航面板（可折叠）+ 内容区 |
| `ListBox` | 外壳左侧 | 4 个页面导航项，选中态 = 当前页 |
| `TabControl` (+`TabItem`) | 实时示波器左列 | CH1 / CH2 参数切换 |
| `Expander` | 实时页、设置页 | 触发设置 / 显示设置 / 控件清单 |
| `ScrollViewer`（或页面滚动容器） | 数据分析页 | 5 图 + 表纵向滚动 |
| `Button` | 全局 | 单次触发、自动设置、清除、应用预设、保存当前帧、载入分析、删除选中、重置筛选、空态按钮、关于链接等 |
| `ToggleButton` | 实时页、分析页 | 运行/暂停；平滑；面积；堆叠/分组；环形/实心 |
| `SplitButton` | 历史页 | 导出 CSV：主操作 + 下拉（选中/全部） |
| `DropDownButton` | 历史页 | 「更多 ⋯」→ 恢复示例数据 / 清空历史 |
| `MenuFlyout` / `MenuFlyoutItem` | 上述两个按钮 | 下拉菜单项 |
| `HyperlinkButton` | 设置与关于 | 打开 AwAUI 官方文档（接 `OnNavigate` → `Platform.Launcher`） |
| `RadioButton` | 实时页、设置页 | 触发边沿（上升/下降）；主题模式（跟随系统/浅色/深色） |
| `CheckBox` | 实时页、分析页 | 启用通道；图表内显示 CH1/CH2；显示柱状图数值标签 |
| `ToggleSwitch` | 实时页、设置页 | 显示网格；显示十字光标；紧凑密度 |
| `Slider` | 通道参数 | 相位（0–360°）、占空比（5–95%）、噪声（0–1 Vrms） |
| `NumericUpDown` | 通道参数、触发 | 频率、幅值、偏置、触发电平（带 Min/Max/步进） |
| `ComboBox` | 多页 | 波形、时基、垂直刻度、采样率、预设、测量通道、分析对象、Pie/OHLC 通道、历史波形筛选 |
| `TextBox` | 历史页 | 搜索框（名称/备注/波形） |
| `ColorPicker` | 通道参数 | CH1/CH2 轨迹颜色（`Color` / `ColorChanged`） |
| `InfoBar` | 多页 | 运行状态、等待触发、采样率偏低、捕获完成、应用预设、导出/删除结果；四种 Severity |
| `ProgressBar` | 实时页 / 历史页 | 单次采集进度（已采 x/2048）；历史容量 n/100 |
| `ProgressRing` | 实时页 | 等待触发时的转动指示 |
| `ItemsRepeater` | 实时页 | 10 张测量卡的循环渲染（带 `@key`） |
| `ToolTip` | 多页 | 指标算法说明、图标按钮提示 |
| `DataGrid` #1 | 数据分析页 | 采样点明细：2048 行、只读、排序、单选、虚拟化、状态栏读数 |
| `DataGrid` #2 | 捕获历史页 | 捕获记录：约 11 列、排序、多选、筛选、名称/备注内联编辑、删除、导出 |
| `Icon` + `LucideIcons.*` | 外壳/按钮 | `LayoutDashboard`、`RefreshCw`、`Search`、`Settings`、`Moon`、`Sun`、`TriangleAlert`、`CircleCheck`、`Info`、`X`、`Ellipsis`、`LoaderCircle` 等内置图标 |
| `Border` / CSS `flex`、`grid` | 所有页面 | 卡片、工具条、两栏/网格布局（不依赖传统面板也能排版） |

### 7.3 本轮不用的控件（说明原因）

- `TreeDataGrid` / `TreeView`：本 Demo 没有层级数据；强行造层级反而偏离示波器场景。
- `Calendar` / `DatePicker` / `TimePicker` / `MaskedTextBox`：没有日期或掩码输入需求。
- `Form` 校验、`DialogHost`、`Flyout`、`ContextMenu`、`AutoCompleteBox`、`RepeatButton`、`Menu` / `MenuBar`：非 Demo 必需；若你希望"其他控件尽可能全覆盖"，可以列为 P1 追加（例如删除确认 Flyout、右键 ContextMenu、搜索 AutoCompleteBox）。

---

## 8. 状态、刷新与性能设计

### 8.1 状态归属

| 状态 | 归属 | 备注 |
|---|---|---|
| 页面枚举 `AppPage` | App 根 `[State]` | 切页 |
| 运行/暂停、Armed/Collecting 阶段 | `AcquisitionEngine` + 少量 `[State]` 镜像 | 供按钮/InfoBar 绑定 |
| 通道参数、触发配置、显示配置 | 页面 `[State]` 或 app 级 `State`（切页不丢） | 引擎读取最新值 |
| RingBufferSeries ×2 | 引擎（普通对象） | 图表直接引用，不经过 State |
| 历史 `State<IReadOnlyList<CaptureRecord>>` | `CaptureStore`（app 级单例） | `Update(list => …)` 整体替换 |
| ActiveCapture | `CaptureStore`（State） | 分析页订阅 |
| 分析页显示开关（平滑/面积…） | 分析页本地 `[State]` | 只影响显示 |
| 测量卡数据 | 实时页 `[State]`（约 7.5 Hz 更新） | 不每帧写 |

### 8.2 刷新热路径

- **每拍（30 或 60 Hz）**：生成 `Δn` 个采样 → `RingBufferSeries.Add`（每通道）→ `streamingChart.InvalidateData()`（用 `Ref<StreamingLineChart>` 持有实例）。
- **绝不**在每拍写 `State` 触发整页/组件重建；`StreamingLineChart` 通过 `RingBufferSeries.Version` 的签名变化感知新数据（参考实现：`ComputeDataSignature` 包含各 series 的 `Version`）。
- **约 7.5 Hz**：把最新的 Vpp/Vrms/频率/THD 等写成测量卡 `State`（或单独一个小 `MetricState`），只让 `ItemsRepeater` 的小卡片更新。
- **仅在事件发生时**：切换分析对象、单次捕获完成、应用预设、改通道参数 → 重建图表数据 / 触发状态。

### 8.3 工时/开销预算

- 默认每拍：2 通道 × 3333 采样 ≈ 6.7k 样点；生成 + 触发检测是简单算术，远低于 1 ms。
- 单次分析：2 通道 × 2048 点 FFT + 指标，缓存进 `CaptureRecord`；切换分析对象只查缓存。
- 历史：100 条 × 2048 点 × 2 通道 × 8 字节 ≈ 3.3 MB，可接受。
- 采样点 DataGrid：2048 行，容器固定高度 + 虚拟化（`IsVirtualized=true`、`RowHeight` 固定）；不要把所有行一次性塞进无高度约束的容器。
- 图表重建：`Series`/`Points` 用新列表一次性赋值，避免在 `@foreach` 中传递新 lambda 破坏 `PropsEqual`（按规则包 guardrail）。
- 生命周期：引擎的定时器/循环在应用退出或根组件 `OnUnmount` 时释放；页面订阅的引擎事件在 `OnUnmount` 里退订（`TrySubscribe` 模式）。

### 8.4 异常与边界

- 无启用通道 / 缓冲不足 2048 / 触发永不发生 → 都有明确提示，不崩溃。
- 频率或幅值为 0 → 波形为直线，测得频率 `—`，图表照常显示。
- 方波占空比极端（5% / 95%）→ 脉宽仍 ≥ 1 个采样（fs 足够）。
- 噪声部分：如果噪声功率为负（FFT 近似误差）→ 钳到 0；若四片全 0 → 不崩，Pie 显示空/占位。
- 快速连续切页/改参数：引擎在 UI 线程节拍上读取配置，不做并发写。

---

## 9. 验收标准与测试计划

### 9.1 自动化（编码阶段执行）

- `dotnet build AwScope.sln -c Debug`：0 错误；关键警告清零。
- `dotnet test`：`AwScope.Core.Tests` 全绿。计划用例：
  1. **波形数值**：正弦 Vrms≈A/√2、Vpp≈2A、均值≈Offset；方波 50%/25% 的均值与 Vpp；三角/锯齿 Vrms≈A/√3；脉冲均值≈A·d；带种子噪声可复现、统计近似 N(0,σ)。
  2. **相位连续**：改频率前后输出无断点（相位累加而非 `sin(2πft)` 绝对时间）。
  3. **频率测量**：1 kHz 正弦 → 约 1000 Hz（误差 < 0.5%）；方波/三角同样通过；纯噪声 → 不可测（`—`）。
  4. **FFT/THD**：1 kHz 正弦基波幅度≈A（±3% 内），THD < 1%；方波 THD ≈ 48%（±若干百分点），奇次谐波随次数下降；三角波 THD 理论值。
  5. **能量占比**：四片之和=100%，均非负；纯正弦时基波占比最高；叠加噪声后噪声片显著上升。
  6. **OHLC 不变量**：32 段；每段 High≥max(Open,Close)、Low≤min(Open,Close)；X 递增；与手工取段一致。
  7. **XY 散点**：点数 = ceil(2048/4)=512；第 i 点 = (CH1[i·4], CH2[i·4])。
  8. **触发检测**：合成上升/下降穿越在期望索引附近被检测到；带迟滞不因噪声连触；无穿越返回未触发。
  9. **CSV**：表头/转义/数值格式化；采样点 CSV 行数 = 2048 + 表头。
  10. **历史 Store**：添加超 100 条丢弃最旧；删除/更新备注/排序后筛选正确。
- （若可安装）`awaui check` 检查 `.awaui` 标记与 CSS；装不了就用 `dotnet build` 的 Roslyn 诊断为准。
- 用工作区之外的文件检查 `csproj` 不含 `AwAUI-main` 引用。

### 9.2 运行验收（启动真实桌面窗口，截图/操作）

| # | 验收点 |
|---|---|
| 1 | 应用能启动，主窗口 1440×900，中文无乱码、无明显布局溢出；切到 1180×720 仍可用 |
| 2 | 实时示波器：默认两通道波形滚动；暂停冻结、继续恢复；波形与改动参数一致 |
| 3 | 改 CH1 波形 → 方波、占空比、频率、幅值、噪声，画面与测量卡随动；占空比只对方波/脉冲可用；白噪声时频率/相位/占空比禁用 |
| 4 | 预设：切 6 个预设逐个应用，波形/量程/时基/测量卡正确变化 |
| 5 | 自动设置：点后刻度/时基/触发电平有合理变化并提示 |
| 6 | 单次触发：等待指示 → 满足边沿后捕获成功 → 暂停 → 历史多一条 → 分析对象切到新捕获；取消等待可用 |
| 7 | 保存当前帧：新增一条历史；缓冲不足时有提示 |
| 8 | 清除：波形清空但历史不变 |
| 9 | 数据分析：5 张图都显示数据且与捕获一致；每个开关（平滑/面积/CH 显隐/分组堆叠/数值标签/环形实心/通道切换）生效；空态可回到实时页 |
| 10 | 采样点 DataGrid：2048 行可滚动；点列头排序方向可见；选中行状态栏读数正确；第 512 行标"触发" |
| 11 | 捕获历史 DataGrid：多选、排序、搜索、波形筛选、重置；双击改备注后搜索生效；载入分析跳页正确 |
| 12 | 导出 CSV：弹出系统保存对话框，取消不报错；保存成功文件可读（UTF-8 BOM），行数/列数正确 |
| 13 | 删除选中、恢复示例数据、清空历史、容量 100 上限行为正确，均有 InfoBar 反馈 |
| 14 | 主题切浅色/深色/跟随系统、紧凑密度切换后文字与图表仍可读；设置页"关于/控件清单"可见、HyperlinkButton 能打开文档 |
| 15 | 切页往返后采集仍在跑、历史不丢；无未处理异常 |

### 9.3 交付物

- 完整可编译的 `AwScope.sln` + 源码 + 测试；
- 运行方式说明（`dotnet run --project src/AwScope.Desktop`）；
- 实现完成后回填一份"实际控件使用清单 + 实测截图"（展示 4 个页面）。

---

## 10. 实施阶段（确认后执行）

| 阶段 | 内容 | 产出 |
|---|---|---|
| M0 依赖与骨架 | 建 `AwScope.sln`、三个工程；还原 AwAUI 0.3.8 包；最小窗口能启动 | 可运行的空壳 + 包版本确认 |
| M1 Core | 波形生成、FFT、测量、OHLC/散点/能量、触发检测、CSV；单元测试 | `AwScope.Core` + 全绿测试 |
| M2 外壳 + 实时示波器 | SplitView 导航、页面切换、引擎节拍、StreamingLineChart、通道/触发/显示控件、测量卡、InfoBar、预设、自动设置、单次触发 | 页面①可交互 |
| M3 数据分析 | 5 张图 + 采样点 DataGrid + 全部显示开关 + 空态 | 页面② |
| M4 捕获历史 | 历史 DataGrid、搜索、筛选、编辑、多选、删除、导出、更多菜单、容量 | 页面③ |
| M5 设置与关于 + 打磨 | 主题/密度/刷新率/关于、空态/错误态、样式、截图验证、验收清单逐项过 | 最终可交付 Demo |

---

## 11. 风险与对策

| 风险 | 影响 | 对策 |
|---|---|---|
| 参考源码 0.3.9 与 NuGet 0.3.8 API 有差异 | 某个属性/控件在 0.3.8 不存在 | M0 先做 API 探测（小窗口 + 每类控件画一遍）；以 0.3.8 实际编译为准，用等价公开 API，必要时降级为可用控件（如某种交互改用其他控件） |
| NuGet 网络还原失败 | 无法编译 | 配好源/重试；若持续失败会向你报告并请你协助（例如本地包源）——不会转而直接引用 `AwAUI-main` |
| 图表响应式尺寸/自适应行为与预期不同 | 图表不铺满或溢出 | 给了默认 `Width/Height` 兜底，按 0.3.8 实际 `Responsive` 行为在卡片容器内调；每张图有固定最小高度 |
| DataGrid 内联编辑/排序与 State 刷新冲突 | 备注编辑后列表回退/排序错乱 | 先做最小验证；行模型用可写属性 + 必要时 INotifyPropertyChanged 适配；以对象而非索引做删除/更新 |
| 高频刷新造成整页重建 | 卡顿、CPU 高 | 按 §8.2：图表走 `InvalidateData`，测量卡 7.5 Hz，分析只按事件重算，DataGrid 虚拟化 |
| 中文显示缺字/主题深色下图表看不清 | 观感问题 | 使用系统字体回退；图表显式配色；深/浅主题各截图检查 |
| `.awaui` 编译器/分析器警告（属性大小写、循环缺 key 等） | 编译失败或性能退化 | 按规则包约束编写；循环必带 `@key`；图标只用内置名字 |

---

## 12. 待确认事项（回复方式）

请直接回复以下任一：

- **「按默认方案继续」** → 按本文 D1–D8 默认值开始 M0–M5。
- 或逐条改：例如「D1 改 Shadcn」「D3 蜡烛图换成……」「D8 用子 Tab」。

| 编号 | 问题 | 默认 |
|---|---|---|
| D1 | 用 Fluent（桌面仪器风）还是 Shadcn（现代仪表盘风）？ | **Fluent** |
| D2 | 四页结构是否 OK？ | **实时示波器 / 数据分析 / 捕获历史 / 设置与关于** |
| D3 | 六个图表的用途映射是否接受？ | **按 §4.4** |
| D4 | 蜡烛图用「波形分段 OHLC」（开=段首、收=段末、高=峰、低=谷）可以吗？ | **可以** |
| D5 | 示波器交互范围：运行/暂停、单次边沿触发、自动设置、清除、预设、保存当前帧 | **全部做** |
| D6 | 启动预置 6 条示例捕获、历史上限 100、CSV 导出 | **默认** |
| D7 | Windows 桌面 / net10.0 / AwAUI 0.3.8 NuGet / 中文 | **默认** |
| D8 | 数据分析页五图+表同页滚动，还是子 Tab 分开？ | **同页滚动仪表盘** |

> 确认后我会先做 M0（验证 AwAUI 0.3.8 包还原与 API 探测），再依次编码；期间不动 `AwAUI-main`。若你想追加 P1（右键菜单、删除确认 Flyout、AutoCompleteBox 搜索、主题持久化等），在确认时一并说明即可。
