namespace AwScope.Core;

/// <summary>
/// Continuous-phase, seeded signal generator. One <see cref="SignalGenerator"/> instance owns
/// two independent channel states so live sampling keeps phase across blocks.
/// </summary>
public sealed class SignalGenerator
{
    const double TwoPi = Math.PI * 2.0;
    const double DegToRad = Math.PI / 180.0;

    readonly ChannelState[] _channels;

    public SignalGenerator(int seed = 0x5EED)
    {
        ulong baseSeed = unchecked((ulong)(uint)seed * 0x9E3779B97F4A7C15UL + 0xD1B54A32D192ED03UL);
        _channels =
        [
            new ChannelState(baseSeed ^ 0xA5A5A5A5A5A5A5A5UL),
            new ChannelState(baseSeed ^ 0x5A5A5A5A5A5A5A5AUL),
        ];
    }

    /// <summary>Resets the phase accumulators and noise generators.</summary>
    public void Reset(int seed = 0x5EED)
    {
        ulong baseSeed = unchecked((ulong)(uint)seed * 0x9E3779B97F4A7C15UL + 0xD1B54A32D192ED03UL);
        _channels[0].Reset(baseSeed ^ 0xA5A5A5A5A5A5A5A5UL);
        _channels[1].Reset(baseSeed ^ 0x5A5A5A5A5A5A5A5AUL);
    }

    public void ResetChannel(int channel, int seed)
    {
        _channels[channel].Reset(unchecked((ulong)(uint)seed * 0x9E3779B97F4A7C15UL + 1UL));
    }

    /// <summary>Fills <paramref name="destination"/> with the next block of channel samples.</summary>
    public void Fill(int channel, ChannelSettings settings, double sampleRateHz, Span<double> destination)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(channel);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(channel, _channels.Length);
        ArgumentNullException.ThrowIfNull(settings);
        if (!(sampleRateHz > 0) || !double.IsFinite(sampleRateHz))
            throw new ArgumentOutOfRangeException(nameof(sampleRateHz), "Sample rate must be a positive finite value.");

        var state = _channels[channel];
        state.EnsureInitialized(settings.PhaseDeg);
        state.ApplyPhaseDelta(settings.PhaseDeg);

        double amplitude = settings.AmplitudeVp;
        double offset = settings.OffsetV;
        double noise = Math.Max(0.0, settings.NoiseVrms);
        double frequency = Math.Max(0.0, settings.FrequencyHz);
        double advance = TwoPi * frequency / sampleRateHz;
        double duty = Math.Clamp(settings.DutyPercent, 0.1, 99.9) / 100.0;
        WaveformKind waveform = settings.Waveform;
        bool addNoise = noise > 0.0;

        for (int i = 0; i < destination.Length; i++)
        {
            double theta = state.Theta;
            double value;
            switch (waveform)
            {
                case WaveformKind.Sine:
                    value = Math.Sin(theta);
                    break;
                case WaveformKind.Square:
                    value = (theta / TwoPi - Math.Floor(theta / TwoPi)) < duty ? 1.0 : -1.0;
                    break;
                case WaveformKind.Triangle:
                    value = (2.0 / Math.PI) * Math.Asin(Math.Clamp(Math.Sin(theta), -1.0, 1.0));
                    break;
                case WaveformKind.Sawtooth:
                    value = 2.0 * (theta / TwoPi - Math.Floor(theta / TwoPi)) - 1.0;
                    break;
                case WaveformKind.Pulse:
                    value = (theta / TwoPi - Math.Floor(theta / TwoPi)) < duty ? 1.0 : 0.0;
                    break;
                case WaveformKind.Noise:
                default:
                    value = state.NextGaussian();
                    break;
            }

            double y = offset + amplitude * value;
            if (addNoise)
                y += noise * state.NextGaussian();
            destination[i] = y;

            state.Theta = theta + advance;
            if (state.Theta >= TwoPi) state.Theta -= TwoPi;
            else if (state.Theta < 0.0) state.Theta += TwoPi;
        }
    }

    /// <summary>Convenience helper for offline frames (deterministic for a given seed).</summary>
    public static double[] GenerateFrame(ChannelSettings settings, double sampleRateHz, int count, int seed = 0x5EED)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var buffer = new double[Math.Max(0, count)];
        if (buffer.Length == 0) return buffer;
        var generator = new SignalGenerator(seed);
        generator.Fill(0, settings, sampleRateHz, buffer);
        return buffer;
    }

    sealed class ChannelState
    {
        ulong _rng;
        bool _hasSpare;
        double _spare;

        public double Theta;
        public double AppliedPhaseDeg;
        public bool Initialized;

        public ChannelState(ulong seed)
        {
            Reset(seed);
        }

        public void Reset(ulong seed)
        {
            _rng = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
            _hasSpare = false;
            _spare = 0;
            Initialized = false;
            Theta = 0;
            AppliedPhaseDeg = 0;
        }

        public void EnsureInitialized(double phaseDeg)
        {
            if (Initialized) return;
            Theta = Normalize(NormalizePhase(phaseDeg) * DegToRad);
            AppliedPhaseDeg = phaseDeg;
            Initialized = true;
        }

        /// <summary>Applies a changed UI phase offset without discarding accumulated cycles.</summary>
        public void ApplyPhaseDelta(double phaseDeg)
        {
            if (phaseDeg.Equals(AppliedPhaseDeg)) return;
            double delta = NormalizePhase(phaseDeg - AppliedPhaseDeg);
            Theta = Normalize(Theta + delta * DegToRad);
            AppliedPhaseDeg = phaseDeg;
        }

        static double NormalizePhase(double deg)
        {
            deg %= 360.0;
            if (deg < 0) deg += 360.0;
            return deg;
        }

        static double Normalize(double angle)
        {
            angle %= TwoPi;
            if (angle < 0) angle += TwoPi;
            return angle;
        }

        ulong NextUInt64()
        {
            // SplitMix64
            ulong z = unchecked(_rng += 0x9E3779B97F4A7C15UL);
            z = unchecked((z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL);
            z = unchecked((z ^ (z >> 27)) * 0x94D049BB133111EBUL);
            return z ^ (z >> 31);
        }

        double NextUniform()
        {
            return (NextUInt64() >> 11) * (1.0 / 9007199254740992.0);
        }

        public double NextGaussian()
        {
            if (_hasSpare)
            {
                _hasSpare = false;
                return _spare;
            }

            double u1 = 1.0 - NextUniform();
            double u2 = NextUniform();
            double magnitude = Math.Sqrt(-2.0 * Math.Log(u1));
            double angle = TwoPi * u2;
            _spare = magnitude * Math.Sin(angle);
            _hasSpare = true;
            return magnitude * Math.Cos(angle);
        }
    }
}
