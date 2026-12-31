# Verification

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
