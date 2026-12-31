# Contributing

Start with [the setup and verification guide](docs/TESTING.md). Please open a discussion in an issue before proposing a breaking API change.

- Use a small branch. Include a regression test for behavior changes and a short recording for visible motion changes.
- State the editor version, platform, render pipeline and steps to reproduce. Reduce model issues to a hierarchy of empty objects when possible.
- Keep runtime code independent of UnityEditor. Avoid allocations during steady-state animation. Preserve rest rotations and keep root movement under the caller's control.
- Include Unity meta files and use stable GUIDs. Only submit material you have the right to license under MIT. Never include a commercial model or customer project in a reproduction.
- Describe AI assistance and what you verified yourself. Review every proposed change.

Maintainers reproduce new bugs, label scope and severity, review tests and document release decisions. Resolve duplicates by linking the original. A release needs a clean installation, passing tests, a sample run and updated limitations.
