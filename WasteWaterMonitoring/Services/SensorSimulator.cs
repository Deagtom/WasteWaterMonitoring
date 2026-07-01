using WasteWaterMonitoring.Models;

namespace WasteWaterMonitoring.Services;

public class SensorSimulator
{
    // Вероятность запуска события, когда система находится в спокойном режиме.
    // Чем выше значение, тем чаще появляются предупреждения и превышения.
    private const double IncidentStartChance = 0.52;

    // Доля критических событий среди всех событий.
    // Остальные события будут предупредительными.
    private const double CriticalIncidentChance = 0.38;

    private readonly IReadOnlyDictionary<string, WaterParameterNorm> _norms;
    private readonly Dictionary<string, SensorState> _states = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SimulationProfile> _profiles;
    private readonly Random _random = new();

    private IncidentState? _activeIncident;
    private string? _lastIncidentParameterKey;
    private int _cooldownTicks;

    public SensorSimulator(IReadOnlyDictionary<string, WaterParameterNorm> norms)
    {
        _norms = norms;
        _profiles = CreateProfiles();
    }

    public WaterSample GenerateSample()
    {
        UpdateIncidentPlan();

        var sample = new WaterSample
        {
            MeasurementTime = DateTime.Now
        };

        foreach (var norm in _norms.Values)
        {
            sample.Parameters.Add(new WaterParameterValue
            {
                Key = norm.Key,
                Name = norm.Name,
                Unit = norm.Unit,
                Value = GenerateValue(norm)
            });
        }

        FinishSampleTick();

        return sample;
    }

    private void UpdateIncidentPlan()
    {
        if (_activeIncident is not null)
        {
            return;
        }

        if (_cooldownTicks > 0)
        {
            _cooldownTicks--;
            return;
        }

        var roll = _random.NextDouble();

        if (roll > IncidentStartChance)
        {
            return;
        }

        var mode = _random.NextDouble() < CriticalIncidentChance
            ? SimulationMode.Critical
            : SimulationMode.Warning;

        StartIncident(mode);
    }

    private void StartIncident(SimulationMode mode)
    {
        var parameterKey = ChooseIncidentParameterKey();

        if (!_profiles.TryGetValue(parameterKey, out var profile))
        {
            return;
        }

        _activeIncident = new IncidentState
        {
            ParameterKey = parameterKey,
            Mode = mode,
            TargetValue = ChooseIncidentTarget(profile, mode),
            TicksLeft = _random.Next(2, 5)
        };
    }

    private string ChooseIncidentParameterKey()
    {
        var keys = _profiles.Keys
            .Where(key => !string.Equals(key, _lastIncidentParameterKey, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (keys.Count == 0)
        {
            keys = _profiles.Keys.ToList();
        }

        return keys[_random.Next(keys.Count)];
    }

    private double GenerateValue(WaterParameterNorm norm)
    {
        var profile = _profiles.TryGetValue(norm.Key, out var configuredProfile)
            ? configuredProfile
            : CreateFallbackProfile(norm);

        if (!_states.TryGetValue(norm.Key, out var state))
        {
            state = new SensorState
            {
                Value = RandomBetween(profile.Normal.Min, profile.Normal.Max),
                Target = RandomBetween(profile.Normal.Min, profile.Normal.Max),
                TicksToRetarget = NextNormalRetargetTicks()
            };

            _states[norm.Key] = state;
        }

        if (_activeIncident is not null &&
            string.Equals(_activeIncident.ParameterKey, norm.Key, StringComparison.OrdinalIgnoreCase))
        {
            ApplyIncidentValue(state, profile, _activeIncident);
        }
        else
        {
            ApplyNormalValue(state, profile);
        }

        return Math.Round(state.Value, profile.Decimals);
    }

    private void ApplyIncidentValue(
        SensorState state,
        SimulationProfile profile,
        IncidentState incident)
    {
        state.Target = incident.TargetValue;

        if (!incident.JumpApplied)
        {
            var impulse = (state.Target - state.Value) * profile.EventJumpStrength;

            impulse = Clamp(
                impulse,
                -profile.EventJumpMax,
                profile.EventJumpMax
            );

            state.Value = Clamp(
                state.Value + impulse,
                profile.AbsoluteMin,
                profile.AbsoluteMax
            );

            incident.JumpApplied = true;
        }

        MoveToTarget(
            state,
            profile,
            profile.EventSmoothing,
            profile.EventMaxStep,
            profile.EventNoise
        );
    }

    private void ApplyNormalValue(SensorState state, SimulationProfile profile)
    {
        var outsideNormal = !profile.Normal.Contains(state.Value);

        if (outsideNormal)
        {
            if (!profile.Normal.Contains(state.Target))
            {
                state.Target = RandomBetween(profile.Normal.Min, profile.Normal.Max);
            }

            MoveToTarget(
                state,
                profile,
                profile.RecoverySmoothing,
                profile.RecoveryMaxStep,
                profile.EventNoise
            );

            return;
        }

        if (state.TicksToRetarget <= 0 ||
            Math.Abs(state.Target - state.Value) <= profile.TargetTolerance)
        {
            state.Target = RandomBetween(profile.Normal.Min, profile.Normal.Max);
            state.TicksToRetarget = NextNormalRetargetTicks();
        }
        else
        {
            state.TicksToRetarget--;
        }

        MoveToTarget(
            state,
            profile,
            profile.NormalSmoothing,
            profile.NormalMaxStep,
            profile.NormalNoise
        );
    }

    private void FinishSampleTick()
    {
        if (_activeIncident is null)
        {
            return;
        }

        _activeIncident.TicksLeft--;

        if (_activeIncident.TicksLeft > 0)
        {
            return;
        }

        _lastIncidentParameterKey = _activeIncident.ParameterKey;
        _activeIncident = null;

        // Небольшая пауза, чтобы события не накладывались друг на друга постоянно.
        _cooldownTicks = _random.Next(1, 3);
    }

    private double ChooseIncidentTarget(SimulationProfile profile, SimulationMode mode)
    {
        return mode switch
        {
            SimulationMode.Warning => PickFromAvailableRanges(
                profile.WarningLow,
                profile.WarningHigh,
                profile.Normal
            ),

            SimulationMode.Critical => PickFromAvailableRanges(
                profile.CriticalLow,
                profile.CriticalHigh,
                profile.Normal
            ),

            _ => RandomBetween(profile.Normal.Min, profile.Normal.Max)
        };
    }

    private double PickFromAvailableRanges(
        ValueRange? lowRange,
        ValueRange? highRange,
        ValueRange fallbackRange)
    {
        if (lowRange is not null && highRange is not null)
        {
            return _random.NextDouble() < 0.5
                ? RandomBetween(lowRange.Min, lowRange.Max)
                : RandomBetween(highRange.Min, highRange.Max);
        }

        if (lowRange is not null)
        {
            return RandomBetween(lowRange.Min, lowRange.Max);
        }

        if (highRange is not null)
        {
            return RandomBetween(highRange.Min, highRange.Max);
        }

        return RandomBetween(fallbackRange.Min, fallbackRange.Max);
    }

    private void MoveToTarget(
        SensorState state,
        SimulationProfile profile,
        double smoothing,
        double maxStep,
        double noise)
    {
        var correction = (state.Target - state.Value) * smoothing;
        var randomNoise = RandomBetween(-noise, noise);

        var step = Clamp(
            correction + randomNoise,
            -maxStep,
            maxStep
        );

        state.Value = Clamp(
            state.Value + step,
            profile.AbsoluteMin,
            profile.AbsoluteMax
        );
    }

    private int NextNormalRetargetTicks()
    {
        return _random.Next(4, 9);
    }

    private double RandomBetween(double min, double max)
    {
        if (max < min)
        {
            (min, max) = (max, min);
        }

        return min + _random.NextDouble() * (max - min);
    }

    private static double Clamp(double value, double min, double max)
    {
        if (value < min)
        {
            return min;
        }

        if (value > max)
        {
            return max;
        }

        return value;
    }

    private static Dictionary<string, SimulationProfile> CreateProfiles()
    {
        return new Dictionary<string, SimulationProfile>(StringComparer.OrdinalIgnoreCase)
        {
            ["ph"] = new SimulationProfile
            {
                Normal = new ValueRange(6.95, 8.0),
                WarningLow = new ValueRange(6.6, 6.79),
                WarningHigh = new ValueRange(8.22, 8.42),
                CriticalLow = new ValueRange(6.25, 6.48),
                CriticalHigh = new ValueRange(8.58, 8.9),
                AbsoluteMin = 6.0,
                AbsoluteMax = 9.2,

                NormalMaxStep = 0.05,
                EventMaxStep = 0.22,
                RecoveryMaxStep = 0.24,

                NormalNoise = 0.01,
                EventNoise = 0.025,
                TargetTolerance = 0.025,

                NormalSmoothing = 0.20,
                EventSmoothing = 0.48,
                RecoverySmoothing = 0.58,

                EventJumpStrength = 0.36,
                EventJumpMax = 0.35,

                Decimals = 2
            },

            ["temperature"] = new SimulationProfile
            {
                Normal = new ValueRange(20, 27),
                WarningHigh = new ValueRange(30.5, 34.4),
                CriticalHigh = new ValueRange(35.4, 39.5),
                AbsoluteMin = 15,
                AbsoluteMax = 42,

                NormalMaxStep = 0.35,
                EventMaxStep = 1.8,
                RecoveryMaxStep = 2.2,

                NormalNoise = 0.04,
                EventNoise = 0.12,
                TargetTolerance = 0.18,

                NormalSmoothing = 0.18,
                EventSmoothing = 0.50,
                RecoverySmoothing = 0.58,

                EventJumpStrength = 0.38,
                EventJumpMax = 3.0,

                Decimals = 2
            },

            ["turbidity"] = new SimulationProfile
            {
                Normal = new ValueRange(0.4, 1.6),
                WarningHigh = new ValueRange(2.05, 2.5),
                CriticalHigh = new ValueRange(2.75, 3.4),
                AbsoluteMin = 0.05,
                AbsoluteMax = 3.8,

                NormalMaxStep = 0.06,
                EventMaxStep = 0.28,
                RecoveryMaxStep = 0.34,

                NormalNoise = 0.008,
                EventNoise = 0.025,
                TargetTolerance = 0.03,

                NormalSmoothing = 0.20,
                EventSmoothing = 0.52,
                RecoverySmoothing = 0.58,

                EventJumpStrength = 0.38,
                EventJumpMax = 0.55,

                Decimals = 2
            },

            ["ammonium"] = new SimulationProfile
            {
                Normal = new ValueRange(0.25, 1.25),
                WarningHigh = new ValueRange(1.62, 1.92),
                CriticalHigh = new ValueRange(2.08, 2.55),
                AbsoluteMin = 0.03,
                AbsoluteMax = 2.8,

                NormalMaxStep = 0.05,
                EventMaxStep = 0.22,
                RecoveryMaxStep = 0.28,

                NormalNoise = 0.008,
                EventNoise = 0.025,
                TargetTolerance = 0.03,

                NormalSmoothing = 0.20,
                EventSmoothing = 0.52,
                RecoverySmoothing = 0.60,

                EventJumpStrength = 0.38,
                EventJumpMax = 0.42,

                Decimals = 2
            },

            ["nitrates"] = new SimulationProfile
            {
                Normal = new ValueRange(12, 30),
                WarningHigh = new ValueRange(36.5, 44.0),
                CriticalHigh = new ValueRange(46, 55),
                AbsoluteMin = 3,
                AbsoluteMax = 60,

                NormalMaxStep = 0.8,
                EventMaxStep = 4.2,
                RecoveryMaxStep = 5.0,

                NormalNoise = 0.10,
                EventNoise = 0.35,
                TargetTolerance = 0.35,

                NormalSmoothing = 0.18,
                EventSmoothing = 0.50,
                RecoverySmoothing = 0.58,

                EventJumpStrength = 0.38,
                EventJumpMax = 7.0,

                Decimals = 2
            },

            ["phosphates"] = new SimulationProfile
            {
                Normal = new ValueRange(0.5, 2.35),
                WarningHigh = new ValueRange(2.85, 3.35),
                CriticalHigh = new ValueRange(3.65, 4.35),
                AbsoluteMin = 0.05,
                AbsoluteMax = 4.8,

                NormalMaxStep = 0.07,
                EventMaxStep = 0.30,
                RecoveryMaxStep = 0.36,

                NormalNoise = 0.01,
                EventNoise = 0.03,
                TargetTolerance = 0.04,

                NormalSmoothing = 0.20,
                EventSmoothing = 0.52,
                RecoverySmoothing = 0.60,

                EventJumpStrength = 0.38,
                EventJumpMax = 0.65,

                Decimals = 2
            },

            ["oil_products"] = new SimulationProfile
            {
                Normal = new ValueRange(0.03, 0.18),
                WarningHigh = new ValueRange(0.24, 0.29),
                CriticalHigh = new ValueRange(0.32, 0.42),
                AbsoluteMin = 0.01,
                AbsoluteMax = 0.5,

                NormalMaxStep = 0.008,
                EventMaxStep = 0.04,
                RecoveryMaxStep = 0.055,

                NormalNoise = 0.001,
                EventNoise = 0.004,
                TargetTolerance = 0.004,

                NormalSmoothing = 0.20,
                EventSmoothing = 0.55,
                RecoverySmoothing = 0.62,

                EventJumpStrength = 0.40,
                EventJumpMax = 0.08,

                Decimals = 2
            },

            ["suspended_solids"] = new SimulationProfile
            {
                Normal = new ValueRange(2.5, 6.8),
                WarningHigh = new ValueRange(8.1, 9.7),
                CriticalHigh = new ValueRange(10.4, 12.8),
                AbsoluteMin = 0.5,
                AbsoluteMax = 14,

                NormalMaxStep = 0.25,
                EventMaxStep = 1.2,
                RecoveryMaxStep = 1.6,

                NormalNoise = 0.04,
                EventNoise = 0.12,
                TargetTolerance = 0.15,

                NormalSmoothing = 0.18,
                EventSmoothing = 0.50,
                RecoverySmoothing = 0.58,

                EventJumpStrength = 0.38,
                EventJumpMax = 2.1,

                Decimals = 2
            },

            ["cod"] = new SimulationProfile
            {
                Normal = new ValueRange(8, 20),
                WarningHigh = new ValueRange(24.5, 29),
                CriticalHigh = new ValueRange(31, 38),
                AbsoluteMin = 3,
                AbsoluteMax = 42,

                NormalMaxStep = 0.65,
                EventMaxStep = 3.2,
                RecoveryMaxStep = 4.0,

                NormalNoise = 0.08,
                EventNoise = 0.30,
                TargetTolerance = 0.30,

                NormalSmoothing = 0.18,
                EventSmoothing = 0.50,
                RecoverySmoothing = 0.58,

                EventJumpStrength = 0.38,
                EventJumpMax = 5.2,

                Decimals = 2
            }
        };
    }

    private static SimulationProfile CreateFallbackProfile(WaterParameterNorm norm)
    {
        if (norm.MinValue.HasValue && norm.MaxValue.HasValue)
        {
            var range = norm.MaxValue.Value - norm.MinValue.Value;

            return new SimulationProfile
            {
                Normal = new ValueRange(
                    norm.MinValue.Value + range * 0.25,
                    norm.MaxValue.Value - range * 0.25
                ),
                WarningLow = new ValueRange(
                    norm.MinValue.Value,
                    norm.MinValue.Value + range * 0.15
                ),
                WarningHigh = new ValueRange(
                    norm.MaxValue.Value - range * 0.15,
                    norm.MaxValue.Value
                ),
                CriticalLow = new ValueRange(
                    norm.MinValue.Value - range * 0.2,
                    norm.MinValue.Value - range * 0.05
                ),
                CriticalHigh = new ValueRange(
                    norm.MaxValue.Value + range * 0.05,
                    norm.MaxValue.Value + range * 0.2
                ),
                AbsoluteMin = norm.MinValue.Value - range * 0.3,
                AbsoluteMax = norm.MaxValue.Value + range * 0.3,

                NormalMaxStep = Math.Max(range * 0.03, 0.01),
                EventMaxStep = Math.Max(range * 0.12, 0.04),
                RecoveryMaxStep = Math.Max(range * 0.16, 0.05),

                NormalNoise = Math.Max(range * 0.004, 0.001),
                EventNoise = Math.Max(range * 0.015, 0.003),
                TargetTolerance = Math.Max(range * 0.01, 0.001),

                NormalSmoothing = 0.20,
                EventSmoothing = 0.52,
                RecoverySmoothing = 0.60,

                EventJumpStrength = 0.38,
                EventJumpMax = Math.Max(range * 0.2, 0.05),

                Decimals = 2
            };
        }

        if (norm.MaxValue.HasValue)
        {
            var max = norm.MaxValue.Value;

            return new SimulationProfile
            {
                Normal = new ValueRange(max * 0.2, max * 0.6),
                WarningHigh = new ValueRange(max * 0.82, max * 0.98),
                CriticalHigh = new ValueRange(max * 1.05, max * 1.2),
                AbsoluteMin = 0,
                AbsoluteMax = max * 1.3,

                NormalMaxStep = Math.Max(max * 0.03, 0.01),
                EventMaxStep = Math.Max(max * 0.12, 0.04),
                RecoveryMaxStep = Math.Max(max * 0.16, 0.05),

                NormalNoise = Math.Max(max * 0.004, 0.001),
                EventNoise = Math.Max(max * 0.015, 0.003),
                TargetTolerance = Math.Max(max * 0.01, 0.001),

                NormalSmoothing = 0.20,
                EventSmoothing = 0.52,
                RecoverySmoothing = 0.60,

                EventJumpStrength = 0.38,
                EventJumpMax = Math.Max(max * 0.2, 0.05),

                Decimals = 2
            };
        }

        return new SimulationProfile
        {
            Normal = new ValueRange(1, 5),
            WarningHigh = new ValueRange(6, 8),
            CriticalHigh = new ValueRange(9, 12),
            AbsoluteMin = 0,
            AbsoluteMax = 15,

            NormalMaxStep = 0.2,
            EventMaxStep = 1.0,
            RecoveryMaxStep = 1.3,

            NormalNoise = 0.02,
            EventNoise = 0.10,
            TargetTolerance = 0.1,

            NormalSmoothing = 0.20,
            EventSmoothing = 0.52,
            RecoverySmoothing = 0.60,

            EventJumpStrength = 0.38,
            EventJumpMax = 1.8,

            Decimals = 2
        };
    }

    private sealed class SensorState
    {
        public double Value { get; set; }

        public double Target { get; set; }

        public int TicksToRetarget { get; set; }
    }

    private sealed class IncidentState
    {
        public string ParameterKey { get; set; } = string.Empty;

        public SimulationMode Mode { get; set; }

        public double TargetValue { get; set; }

        public int TicksLeft { get; set; }

        public bool JumpApplied { get; set; }
    }

    private sealed class SimulationProfile
    {
        public ValueRange Normal { get; init; } = new(0, 1);

        public ValueRange? WarningLow { get; init; }

        public ValueRange? WarningHigh { get; init; }

        public ValueRange? CriticalLow { get; init; }

        public ValueRange? CriticalHigh { get; init; }

        public double AbsoluteMin { get; init; }

        public double AbsoluteMax { get; init; }

        public double NormalMaxStep { get; init; }

        public double EventMaxStep { get; init; }

        public double RecoveryMaxStep { get; init; }

        public double NormalNoise { get; init; }

        public double EventNoise { get; init; }

        public double TargetTolerance { get; init; }

        public double NormalSmoothing { get; init; }

        public double EventSmoothing { get; init; }

        public double RecoverySmoothing { get; init; }

        public double EventJumpStrength { get; init; }

        public double EventJumpMax { get; init; }

        public int Decimals { get; init; } = 2;
    }

    private sealed class ValueRange
    {
        public ValueRange(double min, double max)
        {
            Min = min;
            Max = max;
        }

        public double Min { get; }

        public double Max { get; }

        public bool Contains(double value)
        {
            return value >= Min && value <= Max;
        }
    }

    private enum SimulationMode
    {
        Normal,
        Warning,
        Critical
    }
}