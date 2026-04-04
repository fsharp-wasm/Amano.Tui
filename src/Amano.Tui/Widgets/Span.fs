namespace Amano.Tui

// ─────────────────────────────────────────────────────────────────────────────
// Span  —  a styled text run
// Text  —  multi-span paragraph with wrapping and alignment
// ─────────────────────────────────────────────────────────────────────────────

/// A run of text in a single style.
[<Struct>]
type Span = { Text: string; Style: Style }

module Span =
    let make text style : Span = { Text = text; Style = style }
    let plain text      : Span = { Text = text; Style = Style.defaults }
    let styled text s   : Span = { Text = text; Style = s }
    let width (sp: Span)        = sp.Text.Length

/// A paragraph of spans, rendered into a rect with optional wrapping + alignment.
type TextWidget =
    { Spans  : Span list
      Wrap   : bool
      Align  : HAlign
      VAlign : VAlign }

module Text =

    let make spans =
        { Spans = spans; Wrap = false; Align = Left; VAlign = Top }

    let plain (s: string) =
        make [ Span.plain s ]

    let styled (s: string) (style: Style) =
        make [ Span.styled s style ]

    let withWrap    w  t = { t with Wrap   = w  }
    let withAlign   a  t = { t with Align  = a  }
    let withVAlign  a  t = { t with VAlign = a  }

    // ── word-wrap ─────────────────────────────────────────────────────────────

    /// Break spans into logical lines by wrapping at width `w`.
    /// Returns rows of (char, style) pairs.
    let private wrapSpans (w: int) (wrap: bool) (spans: Span list) : (char * Style) list list =
        // Flatten to (char, style) sequence
        let flat =
            spans
            |> Seq.collect (fun sp -> sp.Text |> Seq.map (fun ch -> (ch, sp.Style)))
            |> Seq.toList

        if not wrap then
            // No wrapping: split only on '\n'
            let mutable lines = []
            let mutable cur = []
            for (ch, st) in flat do
                if ch = '\n' then
                    lines <- List.rev cur :: lines
                    cur <- []
                else
                    cur <- (ch, st) :: cur
            lines <- List.rev cur :: lines
            List.rev lines
        else
            // Simple greedy word-wrap
            let words =
                flat
                |> List.fold (fun (acc, cur) (ch, st) ->
                    if ch = ' ' || ch = '\n' then
                        if cur <> [] then (List.rev cur :: acc, [])
                        else (acc, [])
                    else (acc, (ch, st) :: cur)) ([], [])
                |> fun (acc, cur) -> if cur <> [] then List.rev cur :: acc else acc
                |> List.rev

            let mutable lines    = []
            let mutable lineChars = []
            let mutable lineLen  = 0

            for word in words do
                let wlen = List.length word
                if lineLen = 0 then
                    lineChars <- word
                    lineLen   <- wlen
                elif lineLen + 1 + wlen <= w then
                    lineChars <- lineChars @ [ (' ', Style.defaults) ] @ word
                    lineLen   <- lineLen + 1 + wlen
                else
                    lines <- lineChars :: lines
                    lineChars <- word
                    lineLen   <- wlen

            if lineChars <> [] then lines <- lineChars :: lines
            List.rev lines

    // ── render ───────────────────────────────────────────────────────────────

    let render (t: TextWidget) : Widget =
        fun canvas rect ->
            let rows = wrapSpans rect.W t.Wrap t.Spans
            let totalLines = List.length rows
            let startRow =
                match t.VAlign with
                | Top    -> rect.Y
                | Middle -> rect.Y + max 0 (rect.H - totalLines) / 2
                | Bottom -> rect.Y + max 0 (rect.H - totalLines)

            rows |> List.iteri (fun ri row ->
                let y = startRow + ri
                if y >= rect.Y && y < rect.Y + rect.H then
                    let len = min (List.length row) rect.W
                    let startCol =
                        match t.Align with
                        | Left   -> rect.X
                        | Center -> rect.X + max 0 (rect.W - len) / 2
                        | Right  -> rect.X + max 0 (rect.W - len)
                    row |> List.iteri (fun ci (ch, st) ->
                        let x = startCol + ci
                        if x >= rect.X && x < rect.X + rect.W then
                            canvas.Set(x, y, Cell.styled ch st)))

    // ── convenience widget builders ───────────────────────────────────────────

    let widget = render
    let plainWidget (s: string) = render (plain s)
    let styledWidget (s: string) (style: Style) = render (styled s style)
