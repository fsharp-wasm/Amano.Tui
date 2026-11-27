namespace Dashboard

open Amano.Tui

/// One frame of a small build dashboard at a fixed size.  The example prints it and the tests compare it byte for byte (`tests/golden`), so every operating
/// system has to produce the same bytes from the same widgets.
module Frame =
    let width, height = 60, 14

    let private columns =
        [ Column.make "job" (Fill 1.0)
          Column.make "time" (Fixed 8) |> Column.withAlign Right
          Column.make "state" (Fixed 8) ]

    let private rows =
        [ [ "restore"; "1.2 s"; "ok" ]
          [ "build"; "8.4 s"; "ok" ]
          [ "test"; "31.0 s"; "running" ]
          [ "pack"; "-"; "queued" ]
          [ "publish"; "-"; "queued" ] ]

    let private rowStyle i =
        match i with
        | 0 | 1 -> Style.green
        | 2 -> Style.yellow
        | _ -> Style.gray

    let private panel title content =
        Block.empty
        |> Block.withBorder Rounded
        |> Block.withBorderStyle Style.cyan
        |> Block.topTitle title
        |> Block.withPadding (Padding.xy 1 0)
        |> Block.withContent content
        |> Block.render

    let widget : Widget =
        let progress = Gauge.defaults |> Gauge.withRatio 0.62 |> Gauge.withLabel "pipeline" |> Gauge.render
        let jobs = Table.defaults columns rows |> Table.withRowStyle rowStyle |> Table.render
        Layout.vStack 0 [ panel " build " progress, Fixed 3; panel " jobs " jobs, Fill 1.0 ]

    /// The frame, drawn.
    let build () : Canvas =
        let canvas = Canvas()
        widget canvas (Rect.ofSize width height)
        canvas
