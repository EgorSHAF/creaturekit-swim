using System;
using UnityEngine;

namespace CreatureKit.Swim
{
    [Serializable]
    public struct SwimSettings
    {
        [Range(0, 60)] public float tailDegrees;
        [Range(0, 5)] public float beatsPerSecond;
        [Range(0.1f, 2)] public float cyclesAlongBody;
        [Range(1, 5)] public float tailBias;
        [Range(0, 1)] public float idleFraction;
        [Range(0, 80)] public float turnLimit;
        [Range(0.01f, 1)] public float followSeconds;

        public static SwimSettings Default => new SwimSettings
        {
            tailDegrees = 26, beatsPerSecond = 1.15f, cyclesAlongBody = .83f,
            tailBias = 2.2f, idleFraction = .12f, turnLimit = 45, followSeconds = .28f
        };

        public bool IsValid => tailDegrees >= 0 && tailDegrees <= 60 &&
            beatsPerSecond >= 0 && beatsPerSecond <= 5 && cyclesAlongBody >= .1f &&
            cyclesAlongBody <= 2 && tailBias >= 1 && tailBias <= 5 &&
            idleFraction >= 0 && idleFraction <= 1 && turnLimit >= 0 && turnLimit <= 80 &&
            followSeconds >= .01f && followSeconds <= 1;
    }

    /// Stateful oscillator. Share settings between creatures, never the solver.
    public sealed class SwimSolver
    {
        float effort, turn;
        public float Phase { get; private set; }

        public void Reset(float initialPhase = 0)
        {
            if (!(Mathf.Abs(initialPhase) <= float.MaxValue)) throw new ArgumentOutOfRangeException(nameof(initialPhase));
            Phase = initialPhase - Mathf.Floor(initialPhase);
            effort = turn = 0;
        }

        public void Step(SwimSettings settings, float seconds, float lengthsPerSecond, float yawDegreesPerSecond)
        {
            if (!settings.IsValid) throw new ArgumentException("Invalid swim settings.", nameof(settings));
            if (!(seconds >= 0 && seconds <= float.MaxValue)) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (!(lengthsPerSecond >= 0 && lengthsPerSecond <= float.MaxValue)) throw new ArgumentOutOfRangeException(nameof(lengthsPerSecond));
            if (!(Mathf.Abs(yawDegreesPerSecond) <= float.MaxValue)) throw new ArgumentOutOfRangeException(nameof(yawDegreesPerSecond));
            float dt = Mathf.Min(seconds, .1f);
            float target = Mathf.Clamp01(lengthsPerSecond);
            const float response = .14f;
            float blend = 1 - Mathf.Exp(-dt / response);
            // Integrate the smoothed effort, so the phase is independent of render cadence.
            float integrated = target * dt + (effort - target) * response * blend;
            effort += (target - effort) * blend;
            Phase = Mathf.Repeat(Phase + settings.beatsPerSecond * (.32f * dt + .68f * integrated), 1);
            float lag = Mathf.Clamp(-yawDegreesPerSecond * settings.followSeconds, -settings.turnLimit, settings.turnLimit);
            turn += (lag - turn) * (1 - Mathf.Exp(-dt / settings.followSeconds));
        }

        /// Absolute tangent offset from the undeformed chain, in degrees.
        public float Angle(SwimSettings settings, float distance01)
        {
            float s = Mathf.Clamp01(distance01);
            float strength = Mathf.Lerp(settings.idleFraction, 1, effort);
            float phase = (Phase - settings.cyclesAlongBody * s) * 2 * Mathf.PI;
            return turn * s * s + settings.tailDegrees * strength * Mathf.Pow(s, settings.tailBias) * Mathf.Sin(phase);
        }
    }
}
