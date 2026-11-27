# Amano.Tui

[![CI](https://github.com/fsharp-wasm/amano.tui/actions/workflows/ci.yml/badge.svg?branch=develop)](https://github.com/fsharp-wasm/amano.tui/actions/workflows/ci.yml) · [Apache-2.0](LICENSE) · part of the [fsharp-wasm platform](https://fsharp-wasm.github.io/projects/)

A terminal UI library for F#: a framebuffer of styled cells, a layout engine, composable widgets, and a renderer that turns the frame into ANSI text. It is for
command-line tools that should look good: a build dashboard, a table of results, a progress bar that is more than a row of dots.

```
╭ build ───────────────────────────────────────────────────╮
│                       pipeline 62%                       │
╰──────────────────────────────────────────────────────────╯
╭ jobs ────────────────────────────────────────────────────╮
│ job                                        time state    │
│ ────────────────────────────────────── ──────── ──────── │
│ restore                                   1.2 s ok       │
│ build                                     8.4 s ok       │
│ test                                     31.0 s running  │
│ pack                                          - queued   │
│ publish                                       - queued   │
│                                                          │
│                                                          │
╰──────────────────────────────────────────────────────────╯
```

## Status

**Experimental (0.1.0-preview), and not the default for the command-line tools of the platform.** We do not know yet how it behaves in every terminal on every
operating system, and a library that writes bytes for terminals has to be shown on them first. The pipeline in [`.github/workflows/ci.yml`](.github/workflows/ci.yml)
is that gate; this is what it covers and what it does not (2026-11-27):

| | covered | how |
|---|---|---|
| The bytes of a frame (escape sequences, characters, layout) | yes, on Linux, macOS and Windows | unit tests and golden frames in `tests/golden`, compared byte for byte on every system |
| The same bytes under other cultures (Turkish, Arabic, Thai, …) | yes | tests that switch the culture |
| A real terminal, colour path (Linux, macOS) | yes | the example runs under a pseudo-terminal (`script`) and its output is checked |
| A real terminal on Windows (ConPTY, conhost, Windows Terminal) | **no** | virtual-terminal processing is not switched on by the library; not measured |
| Wide characters (CJK, emoji), combining marks | **no** | a cell is one UTF-16 character; wide characters will break the columns |
| The same frame as WebAssembly GC (compiled by [fsharp-wasm](https://github.com/fsharp-wasm/fsharp-wasm)) | yes | the compiler's gate draws the dashboard under .NET and as a wasm module and compares the checksums of the plain and the coloured text (`tests/Amano.Tui.Wasm`; same numbers, 2026-11-27) |
| Input: keys, mouse, resize, raw mode | **not in the library** | it draws; reading the keyboard is the program's job |
| Which colours a terminal supports (`COLORTERM`, `TERM`, `NO_COLOR`) | partly | the example decides (`examples/Dashboard/Program.fs`); the library does not detect it yet |

It becomes the default for the platform's tools when every row that says *no* has a test that is green on all three systems. Until then use it where you can see the
output, and tell us what you see: [open an issue](https://github.com/fsharp-wasm/amano.tui/issues) with the output of `dotnet run --project examples/Dashboard -- --probe`.

## Use it

It is not on NuGet yet. Clone it and reference the project:

```bash
git clone https://github.com/fsharp-wasm/amano.tui && cd amano.tui
dotnet run --project examples/Dashboard -c Release          # the frame above; --plain for no colour, --probe for what your terminal says about itself
dotnet run --project tests/Amano.Tui.Tests -c Release       # the tests
```

```fsharp
open Amano.Tui

let panel title content =
    Block.empty |> Block.withBorder Rounded |> Block.topTitle title |> Block.withPadding (Padding.xy 1 0) |> Block.withContent content |> Block.render

let jobs =
    Table.defaults [ Column.make "job" (Fill 1.0); Column.make "state" (Fixed 8) ] [ [ "build"; "ok" ]; [ "test"; "running" ] ]
    |> Table.render

let progress = Gauge.defaults |> Gauge.withRatio 0.62 |> Gauge.render

let screen : Widget = Layout.vStack 0 [ panel " build " progress, Fixed 3; panel " jobs " jobs, Fill 1.0 ]

let canvas = Canvas()
screen canvas (Rect.ofSize 60 14)
Renderer.print true canvas                // true: with colour
```

A **widget** is a function `Canvas -> Rect -> unit`; the **layout** splits a rectangle (`Fixed`, `Min`, `Max`, `Fill`) and cuts every widget at its slot; the **renderer** turns the canvas into
lines of ANSI text, or the difference between two frames (`Renderer.diffAnsi`) for a screen that is updated in place.

| Widgets | |
|---|---|
| `Text`, `Span` | styled runs, word wrap, alignment |
| `Block` | border (plain, rounded, double, thick, dashed, ASCII, your own), titles, padding |
| `Table`, `Column` | headers, alignment, row styles |
| `Gauge`, `Sparkline` | a ratio bar, a series as block characters |
| `SelectList`, `Tabs` | a list with a selected entry, a tab bar |
| `TreeWidget` | collapsible tree with connectors |

## Known issues

Found by the tests, not fixed yet: the label of a `Gauge` is drawn on the default background, not on the bar; `Color` and `Ansi` both build the colour parameters (a test pins them to each other
until one goes); a style change always writes a full reset and the colours again (correct, not minimal).

## Contributing, funding, licence

[CONTRIBUTING.md](CONTRIBUTING.md) says how to build, test and what a change needs; the organisation's [code of conduct](https://github.com/fsharp-wasm/.github/blob/main/CODE_OF_CONDUCT.md) and
[security policy](https://github.com/fsharp-wasm/.github/blob/main/SECURITY.md) apply here. The work is funded by [sponsors of fsharp-wasm](https://github.com/sponsors/fsharp-wasm).
Apache License 2.0, see [LICENSE](LICENSE) and [NOTICE](NOTICE).
