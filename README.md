# CreatureKit Swim

**Add a swimming stroke and turn follow-through to a rigged creature in Unity.** Pick the first pivot and a tail marker. The bones between them define the path, even if the skeleton branches or the joints have different orientations.

![A blue wels catfish turns and accelerates, with a travelling stroke and staggered fins.](docs/reef.gif)

*Real Unity capture with the Evolution catfish rig. Seven spine pivots and ten fin bones are driven by CreatureKit. Camera, water and whisker motion are specific to the shoot. The model and artwork remain with Evolution. The [capture notes](docs/CATFISH.md) include the rig settings.*

[Download the Unity package](https://github.com/EgorSHAF/creaturekit-swim/releases/download/v0.2.0-preview.1/com.creaturekit.swim-0.2.0-preview.1.tgz) · [Install from Git](#install) · [Test results](docs/TESTING.md) · [Report a rig setup](https://github.com/EgorSHAF/creaturekit-swim/issues/new?template=field-report.md)

## When to use it

For Unity developers with a skinned model, a movement controller and no matching swim clips. Keep navigation, buoyancy and collision on the moving root. CreatureKit rotates the visual chain and leaves movement to your own code. The Classic oscillator also works without a Transform hierarchy.

The design grew out of work on procedural creature motion in Evolution. This standalone implementation uses a travelling wave and filtered steering. The two bundled practice rigs are generated locally.

**0.2.0-preview.1** · MIT code and bundled examples · [Catfish footage excluded](docs/CATFISH.md) · Target and tested editor: Unity 6000.6.7f1 on Windows x64, Built-in Render Pipeline. Earlier editors, other platforms, URP and HDRP have not been verified.

## Install

In Unity, open **Window → Package Management → Package Manager**. Choose **+ → Install package from Git URL** and paste the tagged path below. The repository must be accessible to your Git client.

```text
https://github.com/EgorSHAF/creaturekit-swim.git?path=/Packages/com.creaturekit.swim#v0.2.0-preview.1
```

To install the downloaded `.tgz`, choose **Install package from tarball** and select the file directly. From a repository clone, choose **Install package from disk** and pick `Packages/com.creaturekit.swim/package.json`. If your scripts use assembly definitions, add a reference to `CreatureKit.Swim`.

## Try the included rigs

1. In Package Manager, select **CreatureKit Swim → Samples → Reef Lab → Import**.
2. Open **FirstSwim** from the imported folder under Assets/Samples. Press Play. The mesh and bones are generated on startup.
3. Open **Compare** to see how joint spacing, tail bias and wavelength change the silhouette. While playing, select **Ribbon** and change **Tail Bias** from 1.12 to 3. The front should stiffen while the tail still swings.

## Use your own model

1. Place an instance in a scene under its own top-level movement root. Keep the bones exposed and apply positive uniform scale throughout the hierarchy.
2. Select the terminal tail transform. Choose **Tools → CreatureKit → Bind selected tail tip**. Check the proposed root. If your rig has a skeleton wrapper, add **Swim Rig** directly to the moving object and assign **First** and **Tip** manually.
3. Check the turquoise path in Scene view. First is the first rotating pivot. Tip is an endpoint, so add a terminal marker if the last pivot should rotate. Use at least two pivots and a marker.
4. Select **Whole Body** for a flexible swimmer or **Tail Driven** for a stiff front. The default **Classic** preserves the first preview's motion. Choose **Bend Axis** in driver space. Use Y for a horizontal wave when Y is up. Remove competing animation tracks on these joints. **Save as new prefab** is optional and requires an unused path.
5. Press Play and move or turn the driver. Set **Idle Fraction** to zero for a still resting pose. At one chain length per second, the oscillator reaches **Beats Per Second**.

### Two example integrations

- **An aquarium with a moving spline controller.** Leave Automatic enabled and assign a Whole Body chain behind the gills. Set Tail Bias near 1.5. Let the controller update the root first. The spine retains the lag from bends in the route.
- **A fast fish in a current.** Use Tail Driven, start Tail Bias near 2.2, and feed the speed relative to water through the manual API below. Add the paired pectoral bones under Fins, using opposite angles and a small delay between sides.

These are setup examples. For measured results see [verification](docs/TESTING.md).

### Drive the rig from a current or controller

Attach this script to an already configured moving root. Manual speed is in world units per second and yaw is in degrees per second about the bend axis.

```csharp
using CreatureKit.Swim;
using UnityEngine;

[RequireComponent(typeof(SwimRig))]
public sealed class CurrentDriver : MonoBehaviour
{
    SwimRig rig;

    void Start()
    {
        rig = GetComponent<SwimRig>();
        rig.automatic = false;
        if (!rig.Bind(out var error))
        {
            Debug.LogError(error, this);
            enabled = false;
        }
    }

    void LateUpdate()
    {
        rig.Evaluate(Time.deltaTime, rig.Length * 0.8f,
            35f * Mathf.Sin(Time.time));
    }
}
```

## How the chain moves

Whole Body and Tail Driven retain a guide chain in world space. As the root moves and turns, each guide segment trails behind, keeps its length and relaxes toward a steering target. The solver limits local curvature and adds the wave separately so old strokes cannot drive the next one. Fin channels use the same phase with their own steering response. The driver never changes the controller's position or rotation.

In Classic mode, `SwimSolver` integrates a smoothed speed signal, wave phase and signed turn lag. `SwimRig` measures arc length at bind time. It samples the tangent at each segment end, then applies adjacent differences in each parent's space relative to the saved rest rotations. This avoids summing a full wave amplitude at every joint. `RigTools` handles editor selection and prefab output.

## Limits

- One continuous exposed Transform path with a single writer. No skin weight generation, automatic rigging, clip blending or automatic fin detection.
- The model should already be in its rest pose at bind time. Rebind after hierarchy or scale changes. Root motion, collisions, IK and networking are outside the package.
- The inertial modes approximate a trailing spine. They preserve the original bind rotations and assume a roughly straight resting chain. For a teleport call `ResetMotion()`.
- Samples target the Built-in pipeline. There are no runtime UPM dependencies beyond Unity.

[API and tuning](docs/API.md) · [Verification](docs/TESTING.md) · [Contributing](CONTRIBUTING.md) · [Roadmap](ROADMAP.md) · [Changes](CHANGELOG.md) · [License](LICENSE)
