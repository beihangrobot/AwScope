using AwAUI;
using AwAUI.UI;
using AwScope.Core;

namespace AwScope.Desktop;

/// <summary>Reactive per-channel editor state, kept in sync with the plain Core settings object.</summary>
public sealed class ChannelEditState
{
    readonly State<bool> _enabled;
    readonly State<int> _waveform;
    readonly State<double> _frequency;
    readonly State<double> _amplitude;
    readonly State<double> _offset;
    readonly State<double> _phase;
    readonly State<double> _duty;
    readonly State<double> _noise;
    readonly State<Color> _color;

    public ChannelSettings Config { get; }

    public ChannelEditState(ChannelSettings initial, Color color)
    {
        Config = initial.Clone();
        _enabled = new(initial.Enabled);
        _waveform = new(WaveformCatalog.IndexOf(initial.Waveform));
        _frequency = new(initial.FrequencyHz);
        _amplitude = new(initial.AmplitudeVp);
        _offset = new(initial.OffsetV);
        _phase = new(initial.PhaseDeg);
        _duty = new(initial.DutyPercent);
        _noise = new(initial.NoiseVrms);
        _color = new(color);
    }

    public bool Enabled
    {
        get => _enabled.Value;
        set { _enabled.Value = value; Config.Enabled = value; }
    }

    public int Waveform
    {
        get => _waveform.Value;
        set
        {
            value = Math.Clamp(value, 0, WaveformCatalog.Names.Length - 1);
            _waveform.Value = value;
            Config.Waveform = (WaveformKind)value;
        }
    }

    public double Frequency
    {
        get => _frequency.Value;
        set { value = Math.Clamp(value, 10, 10_000); _frequency.Value = value; Config.FrequencyHz = value; }
    }

    public double Amplitude
    {
        get => _amplitude.Value;
        set { value = Math.Clamp(value, 0, 5); _amplitude.Value = value; Config.AmplitudeVp = value; }
    }

    public double Offset
    {
        get => _offset.Value;
        set { value = Math.Clamp(value, -2, 2); _offset.Value = value; Config.OffsetV = value; }
    }

    public double Phase
    {
        get => _phase.Value;
        set { value = Math.Clamp(value, 0, 360); _phase.Value = value; Config.PhaseDeg = value; }
    }

    public double Duty
    {
        get => _duty.Value;
        set { value = Math.Clamp(value, 5, 95); _duty.Value = value; Config.DutyPercent = value; }
    }

    public double Noise
    {
        get => _noise.Value;
        set { value = Math.Clamp(value, 0, 1); _noise.Value = value; Config.NoiseVrms = value; }
    }

    public Color Color
    {
        get => _color.Value;
        set => _color.Value = value;
    }

    public WaveformKind Kind => (WaveformKind)Waveform;
    public bool UsesFrequency => WaveformCatalog.UsesFrequency(Kind);
    public bool UsesDuty => WaveformCatalog.UsesDuty(Kind);
    public bool IsNoise => Kind == WaveformKind.Noise;

    public bool CanEditWaveform => Enabled;
    public bool CanEditFrequency => Enabled && UsesFrequency;
    public bool CanEditPhase => Enabled && UsesFrequency;
    public bool CanEditDuty => Enabled && UsesDuty;
    public bool CanEditAmplitude => Enabled;
    public bool CanEditOffset => Enabled;
    public bool CanEditNoise => Enabled;
    public bool CanEditColor => Enabled;

    public void LoadFrom(ChannelSettings settings)
    {
        Enabled = settings.Enabled;
        Waveform = WaveformCatalog.IndexOf(settings.Waveform);
        Frequency = settings.FrequencyHz;
        Amplitude = settings.AmplitudeVp;
        Offset = settings.OffsetV;
        Phase = settings.PhaseDeg;
        Duty = settings.DutyPercent;
        Noise = settings.NoiseVrms;
    }
}

/// <summary>Application-wide reactive settings for the scope page.</summary>
public sealed class ScopeModel
{
    readonly State<int> _triggerSource = new(0);
    readonly State<int> _triggerEdge = new(0);
    readonly State<double> _triggerLevel = new(0);
    readonly State<bool> _showGrid = new(true);
    readonly State<bool> _showCrosshair = new(true);
    readonly State<int> _windowSamples = new(ScopeOptions.WindowPointsDefault);
    readonly State<int> _voltsPerDivIndex = new(2);
    readonly State<int> _sampleRateIndex = new(1);
    readonly State<int> _refreshIndex = new(0);
    readonly State<int> _presetIndex = new(0);
    readonly State<int> _measurementChannel = new(0);
    readonly State<int> _selectedChannelTab = new(0);
    readonly State<int> _liveViewMode = new(0);

    public ChannelEditState[] Channels { get; }
    public ChannelEditState Ch1 => Channels[0];
    public ChannelEditState Ch2 => Channels[1];

    public ScopeModel()
    {
        var preset = PresetCatalog.All[0];
        Channels =
        [
            new ChannelEditState(preset.Ch1, Color.FromRgb(59, 130, 246)),
            new ChannelEditState(preset.Ch2, Color.FromRgb(245, 158, 11)),
        ];
    }

    public int TriggerSource { get => _triggerSource.Value; set => _triggerSource.Value = Math.Clamp(value, 0, 1); }
    public int TriggerEdge { get => _triggerEdge.Value; set => _triggerEdge.Value = value == 0 ? 0 : 1; }
    public double TriggerLevel { get => _triggerLevel.Value; set => _triggerLevel.Value = Math.Clamp(value, -5, 5); }
    public bool ShowGrid { get => _showGrid.Value; set => _showGrid.Value = value; }
    public bool ShowCrosshair { get => _showCrosshair.Value; set => _showCrosshair.Value = value; }
    /// <summary>Visible window in samples. 100–100000; timebase is derived from it and the sample rate.</summary>
    public int WindowSamples
    {
        get => _windowSamples.Value;
        set => _windowSamples.Value = Math.Clamp(value, ScopeOptions.WindowPointsMin, ScopeOptions.WindowPointsMax);
    }
    public int VoltsPerDivIndex { get => _voltsPerDivIndex.Value; set => _voltsPerDivIndex.Value = Math.Clamp(value, 0, ScopeOptions.VoltsPerDiv.Length - 1); }
    public int SampleRateIndex { get => _sampleRateIndex.Value; set => _sampleRateIndex.Value = Math.Clamp(value, 0, ScopeOptions.SampleRates.Length - 1); }
    public int RefreshIndex { get => _refreshIndex.Value; set => _refreshIndex.Value = Math.Clamp(value, 0, ScopeOptions.RefreshRates.Length - 1); }
    public int PresetIndex { get => _presetIndex.Value; set => _presetIndex.Value = Math.Clamp(value, 0, PresetCatalog.All.Length - 1); }
    public int MeasurementChannel { get => _measurementChannel.Value; set => _measurementChannel.Value = value == 0 ? 0 : 1; }
    public int SelectedChannelTab { get => _selectedChannelTab.Value; set => _selectedChannelTab.Value = value == 0 ? 0 : 1; }
    /// <summary>0 = time-domain waveform, 1 = FFT spectrum, 2 = eye diagram.</summary>
    public int LiveViewMode { get => _liveViewMode.Value; set => _liveViewMode.Value = Math.Clamp(value, 0, 2); }

    public double SampleRateHz => ScopeOptions.SampleRates[SampleRateIndex];
    public double VoltsPerDiv => ScopeOptions.VoltsPerDiv[VoltsPerDivIndex];
    public int RefreshHz => ScopeOptions.RefreshRates[RefreshIndex];

    /// <summary>Actual duration of the visible sample window (ms).</summary>
    public double WindowSpanMs => WindowSamples * 1000.0 / SampleRateHz;

    /// <summary>Derived horizontal scale for the visible window: duration / 10 divisions.</summary>
    public double TimePerDivMs => WindowSpanMs / 10.0;

    public bool AnyChannelEnabled => Ch1.Enabled || Ch2.Enabled;

    /// <summary>Applies a preset definition to the reactive model (writing through Config as well).</summary>
    public void ApplyPreset(int index)
    {
        index = Math.Clamp(index, 0, PresetCatalog.All.Length - 1);
        var preset = PresetCatalog.All[index];
        Ch1.LoadFrom(preset.Ch1);
        Ch2.LoadFrom(preset.Ch2);
        SampleRateIndex = ScopeOptions.NearestIndex(ScopeOptions.SampleRates, preset.SampleRateHz);
        WindowSamples = (int)Math.Round(preset.TimePerDivMs * 10.0 * SampleRateHz / 1000.0);
        VoltsPerDivIndex = ScopeOptions.NearestIndex(ScopeOptions.VoltsPerDiv, preset.VoltsPerDiv);
        TriggerSource = Ch1.Enabled ? 0 : Ch2.Enabled ? 1 : 0;
        TriggerEdge = 0;
        TriggerLevel = 0;
        PresetIndex = index;
    }
}
