using System;
using UnityEngine;

namespace CreatureKit.Swim
{
    public enum Stroke { Classic, WholeBody, TailDriven }

    [Serializable]
    public struct Fin
    {
        public Transform bone;
        [Tooltip("Rotation axis in driver space at bind time.")]
        public Vector3 axis;
        [Range(-45, 45)] public float degrees;
        [Range(0, 1)] public float delay;
        [Range(-45, 45)] public float steering;

        internal bool Valid => bone && axis.sqrMagnitude > .000001f && axis.sqrMagnitude < float.MaxValue &&
            Mathf.Abs(degrees) <= 45 && Mathf.Abs(steering) <= 45 && delay >= 0 && delay <= 1;
    }

    // A guide chain in water space. Keep the swimming stroke out of the
    // persistent points so the previous beat cannot feed back into the next.
    internal sealed class Wake
    {
        readonly Vector3[] points;
        readonly float[] lengths;
        readonly Quaternion[] bend;
        readonly Vector3 backward;
        readonly float shortest;
        Vector3 anchor;
        Quaternion orientation;
        float steering, intensity, frequency, phase;
        public float Phase => phase;
        public float Steering => steering;
        public Quaternion Offset(int i) => bend[i];

        public Wake(Transform driver, Transform[] bones)
        {
            int n = bones.Length - 1;
            points = new Vector3[n + 1];
            lengths = new float[n];
            bend = new Quaternion[n];
            shortest = float.MaxValue;
            backward = driver.InverseTransformDirection((bones[n].position - bones[0].position).normalized);
            for (int i = 0; i < n; ++i)
            {
                lengths[i] = Vector3.Distance(bones[i].position, bones[i + 1].position);
                shortest = Mathf.Min(lengths[i], shortest);
            }
        }

        public void Reset(SwimRig rig)
        {
            orientation = rig.transform.rotation;
            anchor = points[0] = rig.first.position;
            steering = intensity = frequency = 0;
            phase = rig.phaseOffset;
            for (int i = 0; i < lengths.Length; i++)
            {
                points[i + 1] = points[i] + orientation * backward * lengths[i];
                bend[i] = Quaternion.identity;
            }
        }

        public void Advance(SwimRig rig, float[] arcs, float dt, float pace, float yaw)
        {
            var target = rig.transform.rotation;
            var pivot = rig.first.position;
            float travel = Vector3.Distance(pivot, anchor);
            if (travel > 2 * rig.Length || dt > .25f) { Reset(rig); return; }
            if (dt <= 0) return;
            int count = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(dt * 100f,
                Mathf.Max(travel * 4 / shortest, Quaternion.Angle(orientation, target) / 4))), 1, 48);
            var axis = rig.bendAxis.normalized;
            var start = anchor;
            var initial = orientation;
            var cfg = rig.settings;
            bool stiff = rig.stroke == Stroke.TailDriven;
            float h = dt / count;
            float effort = Mathf.Clamp01(pace);
            for (int step = 1; step <= count; step++)
            {
                float fraction = (float)step / count;
                orientation = Quaternion.Slerp(initial, target, fraction);
                anchor = Vector3.Lerp(start, pivot, fraction);
                float rate = Mathf.Clamp(yaw / 105f, -1, 1);
                steering = Smooth(steering, rate, h, .12f);
                float drive = Mathf.Max(effort, Mathf.Abs(steering) * .68f);
                intensity = Smooth(intensity, drive, h, drive > intensity ? .12f : .38f);
                frequency = Smooth(frequency, .27f + .73f * drive, h, .18f);
                phase = Mathf.Repeat(phase + h * cfg.beatsPerSecond * frequency, 1);
                var up = orientation * axis;
                var rest = orientation * backward;
                var preceding = rest;
                var posed = Quaternion.identity;
                points[0] = anchor;
                float arcStart = 0;
                for (int i = 0; i < lengths.Length; i++)
                {
                    float t = arcs[i];
                    float share = t - arcStart;
                    arcStart = t;
                    // Project the previous endpoint back onto a fixed-length segment.
                    var trail = points[i + 1] - points[i];
                    var guide = trail.sqrMagnitude > 1e-14f ? trail.normalized : preceding;
                    float bias = stiff ? t * t : t;
                    float turn = -cfg.turnLimit * steering * bias * (1f - .5f * effort);
                    var desired = Quaternion.AngleAxis(turn, up) * rest;
                    float settle = cfg.followSeconds * (.42f + .9f * bias);
                    guide = Vector3.Slerp(guide, desired, 1 - Mathf.Exp(-h / settle)).normalized;
                    float limit = Mathf.Min(50, rig.curvature * share);
                    guide = Vector3.RotateTowards(preceding, guide, limit * Mathf.Deg2Rad, 0);
                    guide = Vector3.RotateTowards(rest, guide, cfg.turnLimit * Mathf.Deg2Rad, 0);
                    points[i + 1] = points[i] + guide * lengths[i];
                    preceding = guide;

                    // Reduce the outside stroke during a tight turn without stopping the beat.
                    float sweep = Mathf.Sin(2 * Mathf.PI * (phase - t * cfg.cyclesAlongBody));
                    float power = cfg.tailBias * (stiff ? 1.4f : .76f);
                    float strength = Mathf.Lerp(cfg.idleFraction, 1, intensity);
                    float wave = cfg.tailDegrees * strength * Mathf.Pow(t, power) * sweep;
                    wave *= 1f - .48f * Mathf.Max(0, steering * sweep);
                    var pose = Quaternion.AngleAxis(wave, up) * Quaternion.FromToRotation(rest, guide);
                    bend[i] = Quaternion.RotateTowards(posed, pose, limit);
                    posed = bend[i];
                }
            }
        }

        static float Smooth(float value, float goal, float dt, float response)
            => Mathf.Lerp(value, goal, 1f - Mathf.Exp(-dt / response));
    }
}
