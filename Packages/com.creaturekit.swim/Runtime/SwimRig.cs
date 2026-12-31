using System;
using System.Collections.Generic;
using UnityEngine;

namespace CreatureKit.Swim
{
    [DisallowMultipleComponent, DefaultExecutionOrder(120)]
    public sealed class SwimRig : MonoBehaviour
    {
        [Tooltip("First pivot below the moving root. Its parent need not be the root.")]
        public Transform first;
        [Tooltip("Last marker. The unique parent path defines all joints.")]
        public Transform tip;
        public SwimSettings settings = SwimSettings.Default;
        [Tooltip("Normal to the swimming plane, relative to this object.")]
        public Vector3 bendAxis = Vector3.up;
        [Tooltip("Classic keeps preview 1 behavior. The other strokes retain world-space history.")]
        public Stroke stroke;
        [Range(30, 360)] public float curvature = 210;
        public Fin[] fins = Array.Empty<Fin>();
        public bool automatic = true;
        [Range(0, 1)] public float phaseOffset;
        public float Length { get; private set; }
        public bool IsBound => chain != null;

        Transform[] chain;
        Wake wake;
        Stroke boundStroke;
        Quaternion[] neutral, finRest;
        Fin[] boundFins;
        Vector3[] localAxes;
        public float Phase => wake == null ? solver.Phase : wake.Phase;
        Quaternion[] rest;
        float[] distance;
        readonly SwimSolver solver = new SwimSolver();
        Vector3 lastPosition;
        Quaternion lastRotation;

        public static bool TryTrace(Transform root, Transform start, Transform end,
            out Transform[] path, out string error)
        {
            path = null;
            if (!root || !start || !end) { error = "Assign both First and Tip."; return false; }
            if (start == root || !start.IsChildOf(root))
            { error = "First must be a child below the driver."; return false; }
            if (!end.IsChildOf(start)) { error = "Tip must descend from First."; return false; }
            var list = new List<Transform>();
            for (var t = end; t != null; t = t.parent)
            {
                list.Add(t);
                if (t == start) break;
            }
            if (list.Count < 3) { error = "Use at least two pivots and a tip marker."; return false; }
            for (var t = end; t != null; t = t.parent)
            {
                var s = t.localScale;
                if (!(s.x > 0 && Mathf.Approximately(s.x, s.y) && Mathf.Approximately(s.x, s.z)))
                { error = "Apply positive uniform scale on " + t.name + " and its ancestors."; return false; }
            }
            list.Reverse();
            for (int i = 1; i < list.Count; i++)
                if (!(Vector3.Distance(list[i-1].position, list[i].position) > .000001f))
                { error = "Zero length before " + list[i].name + ". Remove coincident pivots."; return false; }
            path = list.ToArray();
            error = null;
            return true;
        }

        public bool Validate(out string error)
        {
            if (!(phaseOffset >= 0 && phaseOffset <= 1)) { error = "Phase offset must be between zero and one."; return false; }
            if (!settings.IsValid) { error = "Check settings against Inspector ranges."; return false; }
            if (!(bendAxis.sqrMagnitude > .000001f && bendAxis.sqrMagnitude < float.MaxValue))
            { error = "Choose a nonzero bend axis."; return false; }
            if (!TryTrace(transform, first, tip, out var bones, out error)) return false;
            if (stroke != Stroke.Classic)
            {
                if (!(curvature >= 30 && curvature <= 360)) { error = "Curvature must be 30 to 360."; return false; }
                var span = (tip.position - first.position).normalized;
                if (Vector3.Cross(transform.TransformDirection(bendAxis.normalized), span).sqrMagnitude < .001f)
                { error = "Check the spine endpoints and bend axis."; return false; }
            }
            if (fins != null)
            {
                var used = new HashSet<Transform>();
                foreach (var fin in fins)
                    if (!fin.Valid || !fin.bone.IsChildOf(transform) || tip.IsChildOf(fin.bone) || !used.Add(fin.bone))
                    { error = "Use unique fin bones off the spine, with a nonzero axis and valid angles."; return false; }
            }
            var axis = transform.TransformDirection(bendAxis.normalized);
            for (int i = 1; i < bones.Length; i++)
                if (Vector3.Cross(axis, (bones[i].position - bones[i-1].position).normalized).sqrMagnitude > .001f)
                    return true;
            error = "The axis is parallel to the chain. Pick the normal to its bending plane.";
            return false;
        }

        public bool Bind(out string error)
        {
            Restore();
            if (!Validate(out error) || !TryTrace(transform, first, tip, out chain, out error)) return false;
            rest = new Quaternion[chain.Length - 1];
            distance = new float[chain.Length - 1];
            Length = 0;
            for (int i = 0; i < rest.Length; i++)
            {
                rest[i] = chain[i].localRotation;
                Length += Vector3.Distance(chain[i].position, chain[i+1].position);
                distance[i] = Length;
            }
            for (int i = 0; i < rest.Length; i++) distance[i] /= Length;
            boundStroke = stroke;
            var inverse = Quaternion.Inverse(transform.rotation);
            neutral = new Quaternion[rest.Length];
            for (int i = 0; i < neutral.Length; ++i) neutral[i] = inverse * chain[i].rotation;
            wake = stroke == Stroke.Classic ? null : new Wake(transform, chain);
            boundFins = fins == null ? Array.Empty<Fin>() : (Fin[])fins.Clone();
            finRest = new Quaternion[boundFins.Length];
            localAxes = new Vector3[boundFins.Length];
            for (int i = 0; i < boundFins.Length; i++)
            {
                var f = boundFins[i];
                finRest[i] = f.bone.localRotation;
                localAxes[i] = f.bone.parent.InverseTransformDirection(transform.TransformDirection(f.axis.normalized));
            }
            ResetMotion();
            return true;
        }

        public void ResetMotion()
        {
            lastPosition = transform.position;
            lastRotation = transform.rotation;
            solver.Reset(phaseOffset);
            wake?.Reset(this);
        }

        public void Restore()
        {
            if (!IsBound) return;
            for (int i = 0; i < rest.Length; i++)
                if (chain[i]) chain[i].localRotation = rest[i];
            for (int i = 0; i < boundFins.Length; i++)
                if (boundFins[i].bone) boundFins[i].bone.localRotation = finRest[i];
            boundFins = null;
            wake = null;
            chain = null;
            Length = 0;
        }

        public void Evaluate(float seconds, float worldSpeed, float yawRate)
        {
            if (!IsBound) throw new InvalidOperationException("Bind the rig first.");
            if (stroke != boundStroke && !Bind(out var reason)) throw new InvalidOperationException(reason);
            float pace = worldSpeed / Length;
            if (wake == null)
            {
                solver.Step(settings, seconds, pace, yawRate);
                ApplyClassic();
            }
            else
            {
                if (!settings.IsValid || !(seconds >= 0 && seconds < float.MaxValue) ||
                    !(pace >= 0 && pace < float.MaxValue) || !(Mathf.Abs(yawRate) < float.MaxValue))
                    throw new ArgumentOutOfRangeException("Invalid swim input.");
                wake.Advance(this, distance, seconds, pace, yawRate);
                var rotation = transform.rotation;
                for (int i = 0; i < rest.Length; ++i)
                    chain[i].rotation = wake.Offset(i) * rotation * neutral[i];
            }
            float steer = wake == null ? Mathf.Clamp(yawRate / 105, -1, 1) : wake.Steering;
            for (int i = 0; i < boundFins.Length; ++i)
            {
                var fin = boundFins[i];
                float beat = Mathf.Sin(2 * Mathf.PI * (Phase - fin.delay));
                float amount = fin.degrees * beat / (1 + Mathf.Clamp01(pace)) + fin.steering * steer;
                fin.bone.localRotation = Quaternion.AngleAxis(amount, localAxes[i]) * finRest[i];
            }
        }

        void ApplyClassic()
        {
            Vector3 axis = transform.TransformDirection(bendAxis.normalized);
            float previous = 0;
            for (int i = 0; i < rest.Length; i++)
            {
                var joint = chain[i];
                float angle = solver.Angle(settings, distance[i]);
                var localAxis = joint.parent.InverseTransformDirection(axis);
                joint.localRotation = Quaternion.AngleAxis(angle - previous, localAxis) * rest[i];
                previous = angle;
            }
        }

        void OnEnable()
        {
            if (first && tip && !Bind(out var reason)) Debug.LogWarning(reason, this);
        }
        void OnDisable() => Restore();

        void LateUpdate()
        {
            UpdateFromRoot(Time.deltaTime);
        }

        internal void UpdateFromRoot(float dt)
        {
            if (!automatic || !IsBound || dt <= 0) return;
            var current = transform.rotation;
            var delta = Quaternion.Inverse(lastRotation) * current;
            delta.ToAngleAxis(out float degrees, out Vector3 axis);
            float turn = Mathf.DeltaAngle(0, degrees) * Vector3.Dot(axis, bendAxis.normalized);
            float drift = Vector3.Distance(lastPosition, transform.position);
            if (drift > Length * 2 || dt > .25f) { ResetMotion(); drift = turn = 0; }
            Evaluate(dt, drift / dt, turn / dt);
            lastPosition = transform.position;
            lastRotation = current;
        }
    }
}
