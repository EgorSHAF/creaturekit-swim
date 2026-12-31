# Changelog

## 0.2.0-preview.1

- Added Whole Body and Tail Driven strokes with persistent spine positions, bounded steering and pitch response. Existing rigs keep Classic.
- Added fin channels with phase delay, steering and pose restoration. Updated both generated demos to exercise the new modes.
- Added six Edit Mode tests including turn reversal, teleport recovery and comparison at 60 and 144 Hz.
- Fixed the verification script so it imports samples from the installed package version.
- Documented the Evolution catfish integration. The rendered example is excluded from the MIT package.

## 0.1.0-preview.1

- Introduced distance-based stroke sampling and filtered turn lag for Transform chains.
- Added endpoint tracing, Scene view handles, rig diagnostics and new-prefab output.
- Added two generated fish scenes, manual speed control and Edit Mode tests.

This preview can change its serialized fields and API. Keep original prefab copies.
