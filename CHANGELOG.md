# Changelog

All notable changes are written here, newest first. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versions follow [Semantic Versioning](https://semver.org/) once there is a release.

## [Unreleased]

### Added
- Apache-2.0 licence, `NOTICE`, contributing guide, funding link and the project files for contributors.
- A test project (`tests/Amano.Tui.Tests`): ANSI sequences, the framebuffer, the layout engine, the renderer and the widgets, with golden frames compared byte for byte.
- A CI pipeline that builds and tests on Linux, macOS and Windows, and reports what each terminal environment looks like (`examples/Dashboard` renders one frame).

### Changed
- The package licence is Apache-2.0 (the first commit said MIT).
