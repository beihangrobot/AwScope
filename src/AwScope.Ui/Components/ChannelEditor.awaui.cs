using AwAUI;
using AwScope.Desktop;

namespace AwScope.Desktop.Components;

public partial class ChannelEditor
{
    /// <summary>0 = CH1, 1 = CH2 (set by the parent).</summary>
    public int Channel { get; set; }

    ChannelEditState _ch => AppServices.Scope.Channels[Channel == 0 ? 0 : 1];

    void OnEnabledChanged(bool? value) => _ch.Enabled = value == true;
    void OnWaveformChanged(int index) => _ch.Waveform = index;
    void OnFrequencyChanged(double? value) => _ch.Frequency = value ?? _ch.Frequency;
    void OnAmplitudeChanged(double? value) => _ch.Amplitude = value ?? _ch.Amplitude;
    void OnOffsetChanged(double? value) => _ch.Offset = value ?? _ch.Offset;
    void OnPhaseChanged(double value) => _ch.Phase = value;
    void OnDutyChanged(double value) => _ch.Duty = value;
    void OnNoiseChanged(double value) => _ch.Noise = value;
    void OnColorChanged(Color color) => _ch.Color = color;
}
