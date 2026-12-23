using AwAUI.Controls;
using AwScope.Desktop.Components;

namespace AwScope.Desktop.Pages;

public partial class ScopePage
{
    readonly ScopeModel _m = AppServices.Scope;
    readonly AcquisitionEngine _eng = AppServices.Engine;
    readonly string[] _triggerLabels = ["CH1", "CH2"];

    IReadOnlyList<TabItem> ChannelTabs =>
    [
        new TabItem("CH1", new ChannelEditor { Channel = 0 }),
        new TabItem("CH2", new ChannelEditor { Channel = 1 }),
    ];

    string SingleButtonText => _eng.Phase switch
    {
        EnginePhase.Armed => "取消等待",
        EnginePhase.Collecting => "采集中…",
        _ => "单次触发",
    };

    void OnRunToggled(bool running)
    {
        if (running) _eng.Resume();
        else _eng.Pause();
    }

    void OnSingleClick() => _eng.ArmOrCancel();
    void OnAutoSetup() => _eng.AutoSetup();
    void OnClear() => _eng.Clear();
    void OnSaveFrame() => _eng.SaveCurrentFrame();

    void OnPresetChanged(int index) => _m.PresetIndex = index;

    void OnApplyPreset()
    {
        int index = _m.PresetIndex;
        _m.ApplyPreset(index);
        _eng.AnnouncePreset(PresetCatalog.All[index].Name);
    }

    void OnChannelTabChanged(int index) => _m.SelectedChannelTab = index;

    void OnTriggerSourceChanged(int index) => _m.TriggerSource = index;
    void OnRisingEdge(bool value) { if (value) _m.TriggerEdge = 0; }
    void OnFallingEdge(bool value) { if (value) _m.TriggerEdge = 1; }
    void OnTriggerLevelChanged(double? value) => _m.TriggerLevel = value ?? 0;
    void OnTimeBaseChanged(int index) => _m.TimePerDivIndex = index;
    void OnVoltsPerDivChanged(int index) => _m.VoltsPerDivIndex = index;
    void OnSampleRateChanged(int index) => _m.SampleRateIndex = index;
    void OnGridChanged(bool value) => _m.ShowGrid = value;
    void OnCrosshairChanged(bool value) => _m.ShowCrosshair = value;
}
