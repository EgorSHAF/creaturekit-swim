# Runtime and editor API

Use `using CreatureKit.Swim;`. All motion is visual. The driver is the GameObject with `SwimRig`. No method moves its root or edits mesh weights.

## SwimRig

| Member | Contract |
|---|---|
| `first`, `tip` | Start pivot below driver and final, unrotated marker. Every parent on the path is included. |
| `static TryTrace(root, start, end, out path, out error)` | Checks ancestry, positive uniform local scales through the scene root, at least three transforms and segment lengths above 0.000001 world units. Returns a new ordered array on success. |
| `Validate(out string error)` | Also checks settings and axis. Returns false if all segments run parallel to the axis. |
| `Bind(out string error)` | Restores any previous bind, saves local rotations, computes cumulative world distances and resets motion. Call after assigning runtime endpoints. Allocates during setup. |
| `Length`, `IsBound` | World-space arc length and binding status. Length is zero while unbound. |
| `automatic` | True by default. LateUpdate uses driver displacement and angular velocity projected onto the local bend axis. Turn off before manual driving. |
| `Evaluate(float seconds, float worldSpeed, float yawRate)` | Manual step. Use nonnegative speed and signed degrees/s about the bend axis. Requires a bound path. |
| `ResetMotion()` | Resets oscillator and motion history, retaining the bind. Use after teleporting or switching to automatic mode. |
| `Restore()` | Restores captured rotations and unbinds. Called automatically when disabled. |
| `phaseOffset` | Initial cycles, taken on bind or reset. |
| `bendAxis` | Driver-local normal to the wave plane. A nonzero vector, usually (0, 1, 0). |

Place the movement script before the rig in execution order. OnEnable binds when both endpoints are present. Call Restore before reparenting, modifying scale or destroying individual bones. Apply the changes and bind again. A disabled component should not be stepped manually.

## Whole Body and Tail Driven

Select `rig.stroke = Stroke.WholeBody` for broad bends, or `Stroke.TailDriven` to hold the front of the chain stiffer. `Stroke.Classic` is the default for existing scenes and new components. Changing the mode triggers a rebind on evaluation. Bind your rig in its neutral pose, with the head and root controlled independently. For the inertial modes the line between First and Tip must be nonzero and off the bend axis.

In the two inertial modes, previous world positions guide the spine through changes in heading, depth and position. The guide is separate from the stroke, which keeps the wave from accumulating into the next frame. Position, orientation and steering rate are sampled in substeps (up to 48 per evaluation). Call `ResetMotion()` after intentional jumps. A gap above 0.25 s or anchor displacement over two lengths resets the guide. Manual evaluation still uses the actual root path in addition to the supplied water speed and steering.

- `curvature` controls the bend budget in degrees across the chain, distributed by segment length and capped at 50° per segment. Range 30–360, default 210.
- `turnLimit` caps guide deflection. `followSeconds` sets the relaxation time scale. Effective bias is Tail Bias × 0.76 in Whole Body and × 1.4 in Tail Driven.
- `Phase` returns the active stroke phase in cycles. At rest the inertial modes settle to 27% of the configured beat frequency. Steering can drive a stroke in place.
- The guide models a flexible, approximately straight body. It does not simulate buoyancy or exact fluid forces. See [the catfish settings](CATFISH.md).

## Fin channels

Assign `Fin[] fins` before binding. Call Bind again after editing the array or changing axes. Use a unique off-spine descendant for each channel. Restore resets all captured rotations. The axis is specified in driver space at bind and then follows the parent. Delay is in cycles from 0 to 1. Stroke and steering angles each range from −45 to 45 degrees. The beat amplitude decreases as swimming speed rises.

```csharp
rig.stroke = Stroke.WholeBody;
rig.fins = new[] {
    new Fin { bone = left, axis = Vector3.forward, degrees = 12, delay = .25f, steering = -8 },
    new Fin { bone = right, axis = Vector3.forward, degrees = -12, delay = .25f, steering = -8 }
};
if (!rig.Bind(out var error)) Debug.LogError(error);
```

## SwimSettings

Start with `SwimSettings.Default`. A zero-initialized struct is invalid.

| Field | Default | Effect |
|---|---:|---|
| tailDegrees | 26 | Peak absolute wave angle at the last segment, 0–60° |
| beatsPerSecond | 1.15 | Frequency at one or more body lengths/s, 0–5 Hz |
| cyclesAlongBody | 0.83 | Phase difference along the path, 0.1–2 cycles |
| tailBias | 2.2 | Exponent of normalized arc length, 1–5. Higher keeps the front stiffer. |
| idleFraction | 0.12 | Stationary wave amplitude relative to cruise, 0–1 |
| turnLimit | 45 | Independent maximum turn offset, 0–80°. Wave and lag add. |
| followSeconds | 0.28 | Turn response time and lag multiplier, 0.01–1 s |

## SwimSolver

The standalone solver implements Classic. Use one instance per creature. Call `Reset(initialPhase)` with a finite phase in cycles. `Step(settings, seconds, lengthsPerSecond, yawDegreesPerSecond)` integrates one frame. `Angle(settings, distance01)` returns a tangent displacement in degrees. Subtract the previous displacement for a joint-local bend. `Phase` wraps every cycle.

```csharp
var solver = new CreatureKit.Swim.SwimSolver();
var profile = CreatureKit.Swim.SwimSettings.Default;
solver.Step(profile, 1f / 60f, 0.75f, -30f);
float rear = solver.Angle(profile, 1f);
```

Speed saturates at one length/s. Idle frequency is 32% of cruise. Each call consumes at most 0.1 seconds to bound jumps. Automatic mode resets history for displacement above two chain lengths or frames longer than 0.25 seconds. For deterministic offline evaluation use smaller fixed time steps. Invalid settings or non-finite motion inputs throw argument exceptions. An unbound Evaluate throws InvalidOperationException.

## Editor

`CreatureKit.Swim.Editor.RigTools.FromTip(root, tip, out first)` finds the child directly below root. `SaveFresh(rig, path)` saves an unbound configured scene instance under Assets using a new .prefab path. It returns null on validation failure, an occupied path or a Play Mode request. Always check the chosen branch in Scene view before saving.
