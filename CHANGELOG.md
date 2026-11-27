# Changelog

All notable changes are written here, newest first. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versions follow [Semantic Versioning](https://semver.org/) once there is a release.

## [Unreleased]

### Added
- Apache-2.0 licence, `NOTICE`, contributing guide, funding link and the project files for contributors.
- A test project (`tests/Amano.Tui.Tests`): ANSI sequences, the framebuffer, the layout engine, the renderer and the widgets, with golden frames compared byte for byte.
- A CI pipeline that builds and tests on Linux, macOS and Windows, and reports what each terminal environment looks like (`examples/Dashboard` renders one frame).

- `tests/Amano.Tui.Wasm`: the dashboard frame under .NET and as WebAssembly GC, with the same checksums; the gate of the fsharp-wasm compiler (`tests/Dogfood/run.sh tui`). Under fsharp-wasm the project file imports the portable base library of fsharp-wasm-core (a sibling checkout or `FSHARP_WASM_CORE_DIR`); under .NET nothing changes.

### Changed
- The package licence is Apache-2.0 (the first commit said MIT).
