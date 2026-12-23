using System.Globalization;
using System.Text;
using AwAUI.Controls;
using AwAUI.Controls.DataGrid;
using AwAUI.Platform;
using AwAUI.UI;
using AwScope.Core;
using AwScope.Desktop;

namespace AwScope.Desktop.Pages;

public partial class HistoryPage
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static readonly string[] _waveFilterLabels = ["全部波形", .. WaveformCatalog.Names];

    readonly CaptureStore _store = AppServices.Store;
    readonly State<string> _search = new("");
    readonly State<int> _waveFilter = new(0);
    readonly State<int> _selectedCount = new(0);
    readonly State<string> _selectionText = new("未选择记录");
    readonly State<InfoBarSeverity> _sev = new(InfoBarSeverity.Informational);
    readonly State<string> _title = new("捕获历史");
    readonly State<string> _message = new("选择一条记录可载入数据分析；单击「名称 / 备注」单元格后按 F2 或 Enter 内联编辑，点击列头排序。");

    readonly List<CaptureRecord> _selected = new();
    List<DataGridColumn>? _columns;

    IReadOnlyList<CaptureRecord>? _cache;
    IReadOnlyList<CaptureRecord>? _cacheSource;
    string _cacheQuery = "";
    int _cacheWave = -1;
    int _cacheRevision = -1;

    IReadOnlyList<CaptureRecord> FilteredRows
    {
        get
        {
            var source = _store.Captures;
            int revision = _store.Revision.Value;
            string query = _search.Value.Trim();
            int wave = _waveFilter.Value;
            if (_cache is not null && ReferenceEquals(source, _cacheSource) && revision == _cacheRevision
                && query == _cacheQuery && wave == _cacheWave)
                return _cache;

            IReadOnlyList<CaptureRecord> result = source;
            if (query.Length > 0 || wave > 0)
            {
                result = source.Where(r =>
                    (wave == 0 || (int)r.PrimaryChannel.Waveform == wave - 1) && Matches(r, query)).ToList();
            }
            _cache = result;
            _cacheSource = source;
            _cacheRevision = revision;
            _cacheQuery = query;
            _cacheWave = wave;
            return result;
        }
    }

    static bool Matches(CaptureRecord r, string query)
    {
        if (query.Length == 0) return true;
        return r.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
            || r.Note.Contains(query, StringComparison.OrdinalIgnoreCase)
            || r.PrimaryWaveformName.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    IList<DataGridColumn> Columns => _columns ??= BuildColumns();

    static DataGridTextColumn W(DataGridTextColumn column, double width)
    {
        column.Width = width;
        return column;
    }

    static string NaNFmt(double value, string format) =>
        double.IsFinite(value) ? value.ToString(format, Inv) : "—";

    List<DataGridColumn> BuildColumns()
    {
        return
        [
            W(DataGridTextColumn.Create<CaptureRecord, string>("名称", r => r.Name, setter: OnNameEdited), 206),
            W(DataGridTextColumn.Create<CaptureRecord, DateTime>("时间", r => r.CreatedAt.LocalDateTime,
                formatter: d => d.ToString("MM-dd HH:mm:ss", Inv)), 138),
            W(DataGridTextColumn.Create<CaptureRecord, string>("波形", r => r.PrimaryWaveformName), 88),
            W(DataGridTextColumn.Create<CaptureRecord, double>("实测频率 Hz", r => r.PrimaryAnalysis.Metrics.FrequencyHz,
                formatter: v => NaNFmt(v, "0.0")), 118),
            W(DataGridTextColumn.Create<CaptureRecord, double>("Vpp V", r => r.PrimaryAnalysis.Metrics.Vpp, formatString: "0.000"), 102),
            W(DataGridTextColumn.Create<CaptureRecord, double>("Vrms V", r => r.PrimaryAnalysis.Metrics.Vrms, formatString: "0.000"), 102),
            W(DataGridTextColumn.Create<CaptureRecord, double>("THD %", r => r.PrimaryAnalysis.Metrics.ThdPercent,
                formatter: v => NaNFmt(v, "0.00")), 96),
            W(DataGridTextColumn.Create<CaptureRecord, string>("备注", r => r.Note, setter: OnNoteEdited), 250),
        ];
    }

    // ---------------------------------------------------------------- filter handlers

    void OnSearchChanged(string value) => _search.Value = value ?? "";
    void OnWaveFilterChanged(int index) => _waveFilter.Value = Math.Clamp(index, 0, _waveFilterLabels.Length - 1);

    void OnResetFilter()
    {
        _search.Value = "";
        _waveFilter.Value = 0;
    }

    // ---------------------------------------------------------------- selection / actions

    void OnSelectionChanged(DataGridSelectionChangedEventArgs e)
    {
        _selected.Clear();
        foreach (var item in e.SelectedItems)
            if (item is CaptureRecord record) _selected.Add(record);
        _selectedCount.Value = _selected.Count;
        _selectionText.Value = _selected.Count switch
        {
            0 => "未选择记录",
            1 => $"已选 1 条：{_selected[0].Name}",
            _ => $"已选 {_selected.Count} 条记录",
        };
    }

    void OnLoadSelected()
    {
        if (_selected.Count == 0) return;
        var first = _selected[0];
        _store.SetActive(first);
        ShellState.Current.Page.Value = 1;
    }

    void OnDeleteSelected()
    {
        if (_selected.Count == 0) return;
        var targets = _selected.ToList();
        int removed = _store.RemoveMany(targets);
        _selected.Clear();
        _selectedCount.Value = 0;
        _selectionText.Value = "未选择记录";
        ShowInfo(InfoBarSeverity.Success, "已删除", $"已删除 {removed} 条捕获记录（剩余 {_store.Captures.Count} 条）");
    }

    void OnRestoreExamples()
    {
        AppServices.SeedExamples();
        _selected.Clear();
        _selectedCount.Value = 0;
        _selectionText.Value = "未选择记录";
        ShowInfo(InfoBarSeverity.Success, "已恢复示例数据", "已重新生成 6 条示例捕获（双通道正交 / 方波 / 三角波 / 锯齿波 / 脉冲波 / 噪声）");
    }

    void OnClearHistory()
    {
        _store.Clear();
        _selected.Clear();
        _selectedCount.Value = 0;
        _selectionText.Value = "未选择记录";
        ShowInfo(InfoBarSeverity.Success, "已清空历史", "捕获历史已清空，可随时恢复示例数据或重新触发捕获");
    }

    void GoScope() => ShellState.Current.Page.Value = 0;

    // ---------------------------------------------------------------- inline edit handlers

    void OnNameEdited(CaptureRecord row, string value)
    {
        string trimmed = (value ?? "").Trim();
        if (trimmed.Length == 0 || trimmed == row.Name) return;
        row.Name = trimmed;
        _store.NotifyRowsEdited();
    }

    void OnNoteEdited(CaptureRecord row, string value)
    {
        string next = value ?? "";
        if (next == row.Note) return;
        row.Note = next;
        _store.NotifyRowsEdited();
    }

    // ---------------------------------------------------------------- CSV export

    void ExportFiltered() => _ = ExportRecordsAsync(FilteredRows.ToList(), "awscope-history-filtered.csv");
    void ExportSelected() => _ = ExportRecordsAsync(_selected.ToList(), "awscope-history-selected.csv");
    void ExportAll() => _ = ExportRecordsAsync(_store.Captures.ToList(), "awscope-history.csv");

    async Task ExportRecordsAsync(IReadOnlyList<CaptureRecord> records, string suggestedName)
    {
        if (records.Count == 0)
        {
            ShowInfo(InfoBarSeverity.Warning, "导出 CSV", "没有可导出的记录");
            return;
        }

        try
        {
            var options = new FilePickerOptions
            {
                Title = "导出捕获历史 CSV",
                SuggestedFileName = suggestedName,
                DefaultExtension = "csv",
            };
            var type = new FilePickerFileType("CSV 文件");
            type.Patterns.Add("*.csv");
            type.MimeTypes.Add("text/csv");
            options.FileTypes.Add(type);

            var result = await Platform.Files.PickSaveFileAsync(options);
            if (result.Status == PickerStatus.Cancelled)
            {
                ShowInfo(InfoBarSeverity.Informational, "已取消导出", "未写入任何文件");
                return;
            }
            if (!result.IsOk || result.Value is null)
            {
                ShowInfo(InfoBarSeverity.Error, "导出失败",
                    result.Error?.Message ?? "当前平台没有可用的保存文件对话框");
                return;
            }

            string csv = CsvExporter.BuildHistoryCsv(records);
            var file = result.Value;
            await using (var stream = await file.OpenWriteAsync())
            await using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)))
            {
                await writer.WriteAsync(csv);
                await writer.FlushAsync();
            }
            ShowInfo(InfoBarSeverity.Success, "导出完成", $"已导出 {records.Count} 条记录 → {file.Name}");
        }
        catch (Exception ex)
        {
            ShowInfo(InfoBarSeverity.Error, "导出失败", ex.Message);
        }
    }

    // ---------------------------------------------------------------- banner

    void ShowInfo(InfoBarSeverity severity, string title, string message)
    {
        _sev.Value = severity;
        _title.Value = title;
        _message.Value = message;
    }
}
