# Wels catfish · integration notes

The README is a render of a private Evolution model animated with the public SwimRig. The GIF may be viewed on GitHub. Rights to this footage and artwork are reserved by their respective owners. The MIT package contains neither the GIF nor any game asset.

## Reproduce the motion on your rig

Choose a continuous chain starting behind the head. This example used seven rotating pivots and a terminal marker on the tail edge. The neutral arc measured 0.7292 Unity units. Rig the fins as branches with separate pivots. Keep the root and head under your controller.

| Control | Value used |
|---|---|
| Stroke | Whole Body |
| Bend Axis | Y |
| Curvature | 310° across the chain |
| Tail Degrees / Tail Bias | 60° / 1.38 |
| Cycles Along Body | 0.68 |
| Beats Per Second | 1.179 at full speed |
| Idle Fraction | 0.13 |
| Follow Seconds / Turn Limit | 0.36 s / 64° |

Drive speed from 0.73 to 0.95 chain lengths per second, turning gently while rolling up to 5°. The camera follows the moving root. Each 4.8 s pass covers 2.94 world units and five beats. Capture used a 0.01 s step and recorded every fourth frame at 800 × 400. The recorded root-relative tail endpoint differed by less than 0.000002 world units at the seam.

The camera looks down across the spine. Each captured frame draws the mesh baked at that simulation step. In root space the tip moved from −0.244 to +0.247 along the lateral axis while the middle pivot ranged from −0.088 to +0.092. This isolates bending from a rigid turn of the entire model.

## Branches

The paired pectoral fins have opposite 16° strokes and delays of 0.22 and 0.32 cycles. The pelvic pair uses ±9°. The dorsal uses 6°. Five anal rays share 12° amplitude with another 0.123 cycles of delay between neighbors. Two gill covers and the jaw also use the accessory channels at small amplitudes. The shot uses separate secondary motion for whiskers and a custom water shader.

The two generated Reef Lab scenes do not require these assets. They illustrate the chain settings in isolation. This demonstration was produced by the project team.
