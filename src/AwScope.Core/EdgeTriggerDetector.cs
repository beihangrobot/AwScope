namespace AwScope.Core;

/// <summary>
/// Streaming edge-trigger detector with a hysteresis band. Feed samples in order and the first
/// triggering sample of a pass returns true; call <see cref="ResetWith"/> after arming.
/// </summary>
public sealed class EdgeTriggerDetector
{
    readonly bool _rising;
    readonly double _level;
    readonly double _hysteresis;
    bool _armed;

    public EdgeTriggerDetector(bool rising, double levelV, double hysteresisV)
    {
        _rising = rising;
        _level = levelV;
        _hysteresis = Math.Max(0, hysteresisV);
    }

    /// <summary>Re-arms using the most recent sample value as the previous sample.</summary>
    public void ResetWith(double previousValue)
    {
        _armed = _rising
            ? previousValue < _level - _hysteresis
            : previousValue > _level + _hysteresis;
    }

    public bool Feed(double value)
    {
        if (_rising)
        {
            if (!_armed)
            {
                if (value < _level - _hysteresis) _armed = true;
                return false;
            }
            if (value >= _level)
            {
                _armed = false;
                return true;
            }
            return false;
        }

        if (!_armed)
        {
            if (value > _level + _hysteresis) _armed = true;
            return false;
        }
        if (value <= _level)
        {
            _armed = false;
            return true;
        }
        return false;
    }
}
