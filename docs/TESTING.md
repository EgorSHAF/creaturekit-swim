# Verification

## 0.2.0-preview.1

A fresh project on Windows x64 with Unity 6000.6.7f1, Built-in rendering and Test Framework 1.8.0 installed the packed tarball. All **22 Edit Mode tests** passed. FirstSwim and Compare imported through Package Manager and passed the Play Mode binding and tail displacement checks. The [catfish render](CATFISH.md) was a separate integration in an isolated Unity project.

- Archive SHA-256 `27b341fd1a9e01d8811a282d239984c1c95a53d6d005021b861aa238d5924951`.
- The new motion checks cover lateral displacement, pitch and roll, steering reversal with a teleport, fin restoration, duplicate targeting, and a two-second moving turn at 60 and 144 Hz. That last check compares the final tail position within 2.5% of the test chain length. It does not establish identical motion at every frame.
- Unity tests run locally. CI runs structural checks. Other Unity versions, pipelines and operating systems are unverified.

## Earlier preview

[0.1.0-preview.1](https://github.com/EgorSHAF/creaturekit-swim/releases/tag/v0.1.0-preview.1) was tested in disposable Built-in projects on Windows x64 with Unity 6000.6.7f1. The checks below were run locally. [GitHub Actions](https://github.com/EgorSHAF/creaturekit-swim/actions/workflows/package.yml) handles package integrity.

| Source | Resolved revision or SHA-256 | Edit Mode | Play Mode |
| --- | --- | --- | --- |
| [Tagged Git URL](https://github.com/EgorSHAF/creaturekit-swim/tree/v0.1.0-preview.1) with Git credentials disabled | `090e2de72d9da6cf87ec3862dc9dd2a0b6aec221` | 16 passed | Both scenes passed |
| Release tarball | `5f0697695eda37d95b64c6026483252fc890052f77d9d8ad8fdbc866ac52f1af` | 16 passed | Both scenes passed |

The two runs cover the same suite. In Play Mode each scene must bind the expected number of rigs and every tail tip must move more than 0.06 world units from its initial position in a common frame. No external models or other render pipelines were tested.

## Verify the current tag

To reproduce the current Git install, run this from a clone of the main branch containing the release tag. The script compares the exact README URL and resolved commit in Unity's package lock against the local tag before running the tests.

```powershell
python Tools/verify_unity.py "FULL_PATH_TO_UNITY_EDITOR_EXE" --git
```

[Share a result from your own rig](https://github.com/EgorSHAF/creaturekit-swim/issues/new?template=field-report.md). A description of the hierarchy and observed motion is enough. Keep your assets private.

## Without Unity

With Git and Python 3.10+ run `python Tools/check.py --pack` from the repository root. It checks tracked files, version references, meta GUIDs, sample scene references, local documentation links and assembly dependencies. Stage new files before running. The output is a UPM tarball. The GitHub workflow runs these structural checks. It does not claim to run Unity.

## With Unity 6000.6.7f1

1. Use a clean, disposable Built-in 3D project. Install from disk or use **Install package from tarball** with the generated file.
2. Install Unity Test Framework 1.8.0. Add `"testables": ["com.creaturekit.swim"]` at the top level of Packages/manifest.json, alongside dependencies.
3. Open Test Runner and run CreatureKit.Swim.Tests under EditMode. For automation run the editor with `-batchmode -nographics -projectPath PROJECT -runTests -testPlatform EditMode -testResults RESULTS.xml -logFile editor.log`. Do not pass -quit to the test runner.
4. Import Reef Lab through Package Manager. Run FirstSwim and Compare separately. Expect one and two skinned meshes respectively. Confirm the tips move, the two strokes differ and there are no missing materials.
5. For a custom model, disable the driver to confirm restoration. Check straight motion, a heading change, idle recovery and a teleport. Record any other animation system writing to the chain.

## Maintainer release checklist

Use a fresh project for sample import. Check the packed tarball independently of the working directory. Verify the SHA-256 digest, tag, change notes and asset rights before publishing. Report the exact environment and keep any skipped checks explicit.

## One-command local release test

On Windows with a licensed Unity 6000.6.7f1 editor, Python 3.10+ and Git, run:

```powershell
python Tools/verify_unity.py "FULL_PATH_TO_UNITY_EDITOR_EXE"
```

This packs the staged package, installs the tarball in a disposable project, imports Reef Lab via Package Manager, executes Edit Mode tests and enters Play Mode in both scenes. It needs graphics for the scene run and may need network access for Unity's own test framework. The temporary project and its logs are removed on exit. The motion check measures world-space tip displacement. It cannot grade visual quality.
