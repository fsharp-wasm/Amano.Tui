namespace Amano.Tui

// ─────────────────────────────────────────────────────────────────────────────
// Gauge  —  horizontal progress / ratio bar
// Sparkline  —  compact bar-chart from a data series
// ─────────────────────────────────────────────────────────────────────────────

// ── Gauge ─────────────────────────────────────────────────────────────────────

type GaugeWidget = {
    Ratio     : float      // 0.0 … 1.0
    Label     : string     // shown centred over the bar
    FilledSt  : Style      // style of the filled segment
    EmptySt   : Style      // style of the empty segment
    FilledCh  : char       // character for filled cells (default '█')
    EmptyCh   : char       // character for empty cells  (default ' ')
    ShowRatio : bool       // append "nn%" label
}

module Gauge =
    let defaults = {
        Ratio    = 0.0
        Label    = ""
        FilledSt = { Style.defaults with Bg = Color.Green; Fg = Color.White }
        EmptySt  = { Style.defaults with Bg = Color.BrightBlack }
        FilledCh = ' '
        EmptyCh  = ' '
        ShowRatio = true
    }

    let withRatio r g     = { g with Ratio = max 0.0 (min 1.0 r) }
    let withLabel l g     = { g with Label = l }
    let withFilledSt s g  = { g with FilledSt = s }
    let withEmptySt  s g  = { g with EmptySt  = s }
    let noLabel g         = { g with ShowRatio = false; Label = "" }

    let render (g: GaugeWidget) : Widget =
        fun canvas rect ->
            let w = rect.W
            if w <= 0 || rect.H <= 0 then ()
            else
                let filled = int (float w * g.Ratio)
                let y = rect.Y + rect.H / 2
                for col = 0 to w - 1 do
                    let st = if col < filled then g.FilledSt else g.EmptySt
                    let ch = if col < filled then g.FilledCh else g.EmptyCh
                    canvas.Set(rect.X + col, y, Cell.make ch st 0)

                // Overlay label
                let label =
                    if g.ShowRatio then
                        let pct = sprintf "%d%%" (int (g.Ratio * 100.0))
                        if g.Label = "" then pct else $"{g.Label} {pct}"
                    else g.Label
                if label <> "" then
                    canvas.PutCentered(rect.X, y, w, label, Style.defaults, 1)

    let widget = render

// ── Sparkline ─────────────────────────────────────────────────────────────────

type SparklineWidget = {
    Data    : float list   // raw values
    Max     : float option // override maximum (None = auto)
    Style   : Style
    Label   : string
}

module Sparkline =
    /// The eight block-element characters from empty to full.
    let private blockElems = [| ' '; '▁'; '▂'; '▃'; '▄'; '▅'; '▆'; '▇'; '█' |]

    let make data = { Data = data; Max = None; Style = Style.cyan; Label = "" }
    let withMax m s  = { s with Max = Some m }
    let withStyle st s = { s with Style = st }
    let withLabel l s  = { s with Label = l }

    let render (sp: SparklineWidget) : Widget =
        fun canvas rect ->
            if rect.W <= 0 || rect.H <= 0 then ()
            else
                let data  = sp.Data |> List.toArray
                let n     = data.Length
                let vmax  = sp.Max |> Option.defaultWith (fun () -> Array.fold max 0.0 data)
                let vmax  = if vmax = 0.0 then 1.0 else vmax

                // For multi-row sparklines we render vertically too
                let rows = rect.H
                let cols = min rect.W n

                for ci = 0 to cols - 1 do
                    let di     = n - cols + ci
                    let v      = if di >= 0 && di < n then data.[di] else 0.0
                    // Filled height in sub-row blocks
                    let frac   = max 0.0 (min 1.0 (v / vmax))
                    let totalBlocks = rows * 8
                    let filled = int (frac * float totalBlocks)
                    for ri = 0 to rows - 1 do
                        let rowBlocks = max 0 (filled - (rows - 1 - ri) * 8)
                        let idx       = min 8 rowBlocks
                        let ch        = blockElems.[idx]
                        canvas.Set(rect.X + ci, rect.Y + ri, Cell.make ch sp.Style 0)

                // Label in top-right
                if sp.Label <> "" then
                    canvas.PutAligned(rect.X, rect.Y, rect.W, sp.Label, Right, sp.Style, 1)

    let widget = render
