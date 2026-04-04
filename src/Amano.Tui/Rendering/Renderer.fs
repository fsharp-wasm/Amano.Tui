namespace Amano.Tui

// ─────────────────────────────────────────────────────────────────────────────
// Renderer  —  Canvas → terminal string / diff
// ─────────────────────────────────────────────────────────────────────────────

open System.Text

module Renderer =

    // ── helpers ──────────────────────────────────────────────────────────────

    let private appendStyle (sb: StringBuilder) (prev: Style byref) (next: Style) =
        let esc = Ansi.transitionEscape prev next
        if esc <> "" then
            sb.Append(esc) |> ignore
            prev <- next

    // ── full render ──────────────────────────────────────────────────────────

    /// Render a canvas snapshot as a list of plain strings (no ANSI codes).
    let toPlainLines (snap: Cell[,]) : string list =
        let h = Array2D.length1 snap
        let w = Array2D.length2 snap
        [ for row = 0 to h - 1 do
            let sb = StringBuilder(w)
            for col = 0 to w - 1 do
                sb.Append(snap.[row, col].Char) |> ignore
            yield sb.ToString() ]

    /// Render a canvas snapshot as a list of ANSI-coloured strings, one per row.
    let toAnsiLines (snap: Cell[,]) : string list =
        let h = Array2D.length1 snap
        let w = Array2D.length2 snap
        [ for row = 0 to h - 1 do
            let sb = StringBuilder()
            let mutable cur = Style.defaults
            for col = 0 to w - 1 do
                let cell = snap.[row, col]
                appendStyle sb &cur cell.Style
                sb.Append(cell.Char) |> ignore
            if cur <> Style.defaults then
                sb.Append(Ansi.reset) |> ignore
            yield sb.ToString() ]

    // ── Canvas convenience ───────────────────────────────────────────────────

    /// Render a Canvas to plain lines (no colour).
    let plainLines (canvas: Canvas) : string list =
        toPlainLines (canvas.Snapshot())

    /// Render a Canvas to ANSI-coloured lines.
    let ansiLines (canvas: Canvas) : string list =
        toAnsiLines (canvas.Snapshot())

    /// Render a Canvas to a single ANSI string (lines joined with newline).
    let toAnsiString (canvas: Canvas) : string =
        ansiLines canvas |> String.concat "\n"

    /// Render a Canvas to a plain string (lines joined with newline).
    let toPlainString (canvas: Canvas) : string =
        plainLines canvas |> String.concat "\n"

    /// Print a Canvas to stdout.
    let print (useColor: bool) (canvas: Canvas) =
        let lines = if useColor then ansiLines canvas else plainLines canvas
        for line in lines do
            printfn "%s" line

    // ── diff render ──────────────────────────────────────────────────────────
    // Compare two snapshots of the same size; only emit ANSI for cells that changed.
    // Uses absolute cursor positioning (ANSI CSI H) so the caller must have already
    // placed the cursor at the correct origin.

    /// Emit a diff update string that moves the cursor to each changed cell and
    /// updates only that cell.  `prev` is the previously rendered frame.
    let diffAnsi (prev: Cell[,]) (next: Cell[,]) : string =
        let h = min (Array2D.length1 prev) (Array2D.length1 next)
        let w = min (Array2D.length2 prev) (Array2D.length2 next)
        let sb = StringBuilder()
        let mutable cur = Style.defaults
        for row = 0 to h - 1 do
            for col = 0 to w - 1 do
                let p = prev.[row, col]
                let n = next.[row, col]
                if p <> n then
                    sb.Append(Ansi.moveTo col row) |> ignore
                    appendStyle sb &cur n.Style
                    sb.Append(n.Char) |> ignore
        if cur <> Style.defaults then
            sb.Append(Ansi.reset) |> ignore
        sb.ToString()

    // ── region render ────────────────────────────────────────────────────────

    /// Render only the cells within `rect` (canvas-absolute coordinates).
    /// Returns ANSI lines clipped to that rect, each starting at column 0.
    let regionAnsiLines (canvas: Canvas) (rect: Rect) : string list =
        let snap = canvas.Snapshot(Rect.right rect, Rect.bottom rect)
        [ for row = rect.Y to Rect.bottom rect - 1 do
            let sb = StringBuilder()
            let mutable cur = Style.defaults
            for col = rect.X to Rect.right rect - 1 do
                if row < Array2D.length1 snap && col < Array2D.length2 snap then
                    let cell = snap.[row, col]
                    appendStyle sb &cur cell.Style
                    sb.Append(cell.Char) |> ignore
                else
                    appendStyle sb &cur Style.defaults
                    sb.Append(' ') |> ignore
            if cur <> Style.defaults then
                sb.Append(Ansi.reset) |> ignore
            yield sb.ToString() ]
