namespace Amano.Tui

// ─────────────────────────────────────────────────────────────────────────────
// Table  —  grid layout with column sizing, optional borders, and headers
// ─────────────────────────────────────────────────────────────────────────────

/// Column descriptor.
type Column = {
    Header    : string
    HeaderSt  : Style
    Width     : Length       // Fixed / Fill / Min / Max
    Align     : HAlign
    CellStyle : Style
}

module Column =
    let make header width =
        { Header   = header; HeaderSt  = Style.bold
          Width    = width; Align     = Left
          CellStyle= Style.defaults }

    let withAlign a c     = { c with Align = a }
    let withStyle s c     = { c with CellStyle = s }
    let withHeaderStyle s c = { c with HeaderSt = s }

/// A table widget: headers + rows of string cells.
type Table = {
    Columns     : Column list
    Rows        : string list list
    ShowHeader  : bool
    RowStyle    : int -> Style     // row index → row style (for alternating colours etc.)
    RowGap      : int
    ColGap      : int
    Border      : BorderStyle option
    BorderStyle : Style
}

module Table =

    let defaults cols rows = {
        Columns    = cols
        Rows       = rows
        ShowHeader = true
        RowStyle   = fun _ -> Style.defaults
        RowGap     = 0
        ColGap     = 1
        Border     = None
        BorderStyle= Style.defaults
    }

    let withRowStyle f t  = { t with RowStyle = f }
    let withBorder   b t  = { t with Border = Some b }
    let withColGap   n t  = { t with ColGap  = n }
    let withRowGap   n t  = { t with RowGap  = n }
    let noHeader         t = { t with ShowHeader = false }

    // ── render ────────────────────────────────────────────────────────────────

    let render (tbl: Table) : Widget =
        fun canvas rect ->
            // Compute column rects from lengths
            let colLengths = tbl.Columns |> List.map (fun c -> c.Width)
            let colRects   = Layout.horizontal tbl.ColGap colLengths rect

            let mutable y  = rect.Y

            // Header row
            if tbl.ShowHeader then
                List.iteri2 (fun i (col: Column) cr ->
                    canvas.PutAligned(cr.X, y, cr.W, col.Header, col.Align, col.HeaderSt, 0)
                ) tbl.Columns colRects
                y <- y + 1

                // Header separator
                List.iteri2 (fun _ _ (cr: Rect) ->
                    canvas.HLine(cr.X, cr.X + cr.W - 1, y, '─', tbl.BorderStyle, 0)
                ) tbl.Columns colRects
                y <- y + 1

            // Data rows
            tbl.Rows |> List.iteri (fun ri row ->
                if y < rect.Y + rect.H then
                    let rs = tbl.RowStyle ri
                    List.iteri2 (fun ci (col: Column) (cr: Rect) ->
                        let text =
                            if ci < List.length row then row.[ci] else ""
                        let st = if rs <> Style.defaults then rs else col.CellStyle
                        canvas.PutAligned(cr.X, y, cr.W, text, col.Align, st, 0)
                    ) tbl.Columns colRects
                    y <- y + 1 + tbl.RowGap)

    let widget = render
