namespace AwScope.Core;

public enum TriggerEdge
{
    Rising = 0,
    Falling = 1,
}

public sealed class TriggerSettings
{
    /// <summary>0 = CH1, 1 = CH2.</summary>
    public int SourceChannel { get; set; }
    public TriggerEdge Edge { get; set; } = TriggerEdge.Rising;
    public double LevelV { get; set; }

    public TriggerSettings Clone() => (TriggerSettings)MemberwiseClone();
}
