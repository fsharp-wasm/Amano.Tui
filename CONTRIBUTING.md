# Contributing to Amano.Tui

Thank you for looking. This repository follows the [contributing guide of the organisation](https://github.com/fsharp-wasm/.github/blob/main/CONTRIBUTING.md): open an issue first for anything larger than a fix, cut a branch from `develop`,
keep the change small, open the pull request against `develop`. What is particular here:

## Build and test

You need the .NET SDK 10. Nothing else.

```bash
dotnet build src/Amano.Tui -c Release
dotnet run --project tests/Amano.Tui.Tests -c Release       # all tests; add  --filter "Layout"  to run some
dotnet run --project examples/Dashboard -c Release          # one frame, in colour if your terminal is one;  -- --plain  or  -- --probe
```

## Golden frames

`tests/golden/` holds the exact bytes of a few frames, and the tests compare with them on Linux, macOS and Windows. If you change how something is drawn on purpose:

```bash
AMANO_UPDATE_GOLDEN=1 dotnet run --project tests/Amano.Tui.Tests -c Release
git diff tests/golden        # read it: a golden file that was only regenerated proves nothing
```

Do not let git change their line endings (`.gitattributes` keeps them as they are).

## What a change needs

- A test that fails without it. A widget is tested in the slot of a layout (it must stay inside it) and, where its look matters, as a golden frame.
- A terminal is not a browser: anything that depends on the operating system or the terminal (colour support, the width of a character, raw mode) goes with a test in the pipeline on all three systems, or is written down as not covered in the README.
- No new dependency in `src/`: the library needs `FSharp.Core` and nothing else.
- Code in the style of the existing modules: small functions, records and modules, no inheritance; a comment says why, not what.

## Licence

By contributing you agree that your contribution is licensed under the [Apache License 2.0](LICENSE).
