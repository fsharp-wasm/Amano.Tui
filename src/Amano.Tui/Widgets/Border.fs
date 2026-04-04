namespace Amano.Tui

// ─────────────────────────────────────────────────────────────────────────────
// Border  —  box-drawing glyph sets
// Block   —  bordered container with titles embedded in the border lines
// ─────────────────────────────────────────────────────────────────────────────

// ── Border glyph sets ────────────────────────────────────────────────────────

/// All box-drawing characters for a particular border style.
[<Struct>]
type BorderGlyph = {
    TL    : char   // top-left corner
    TR    : char   // top-right corner
    BL    : char   // bottom-left corner
    BR    : char   // bottom-right corner
    H     : char   // horizontal line
    V     : char   // vertical line
    TT    : char   // T-junction opening down  (top edge, interior column)
    BT    : char   // T-junction opening up    (bottom edge, interior column)
    LT    : char   // T-junction opening right (left edge, interior row)
    RT    : char   // T-junction opening left  (right edge, interior row)
    Cross : char   // full cross junction
}

/// Named border presets.
module BorderGlyph =
    let plain = {
        TL='┌'; TR='┐'; BL='└'; BR='┘'; H='─'; V='│'
        TT='┬'; BT='┴'; LT='├'; RT='┤'; Cross='┼' }

    let rounded = {
        TL='╭'; TR='╮'; BL='╰'; BR='╯'; H='─'; V='│'
        TT='┬'; BT='┴'; LT='├'; RT='┤'; Cross='┼' }

    let double_ = {
        TL='╔'; TR='╗'; BL='╚'; BR='╝'; H='═'; V='║'
        TT='╦'; BT='╩'; LT='╠'; RT='╣'; Cross='╬' }

    let thick = {
        TL='┏'; TR='┓'; BL='┗'; BR='┛'; H='━'; V='┃'
        TT='┳'; BT='┻'; LT='┣'; RT='┫'; Cross='╋' }

    let dashed = {
        TL='┌'; TR='┐'; BL='└'; BR='┘'; H='╌'; V='╎'
        TT='┬'; BT='┴'; LT='├'; RT='┤'; Cross='┼' }

    let ascii = {
        TL='+'; TR='+'; BL='+'; BR='+'; H='-'; V='|'
        TT='+'; BT='+'; LT='+'; RT='+'; Cross='+' }

/// Named border style selector.
type BorderStyle =
    | Plain
    | Rounded
    | Double
    | Thick
    | Dashed
    | Ascii
    | Custom of BorderGlyph

module BorderStyle =
    let glyph = function
        | Plain   -> BorderGlyph.plain
        | Rounded -> BorderGlyph.rounded
        | Double  -> BorderGlyph.double_
        | Thick   -> BorderGlyph.thick
        | Dashed  -> BorderGlyph.dashed
        | Ascii   -> BorderGlyph.ascii
        | Custom g -> g

// ── Title on a border edge ────────────────────────────────────────────────────

/// A text label embedded in a border line.
type Title = {
    Text  : string
    Style : Style
    Align : HAlign
}

module Title =
    let make text       = { Text = text; Style = Style.defaults; Align = Left }
    let withStyle s t   = { t with Style = s }
    let withAlign a t   = { t with Align = a }
    let centered text   = { Text = text; Style = Style.defaults; Align = Center }

// ── Block widget ─────────────────────────────────────────────────────────────

/// A bordered container with optional titles on the top and bottom borders,
/// optional inner padding, and an optional inner widget.
type Block = {
    Border      : BorderStyle option
    BorderStyle : Style
    TopTitle    : Title option
    BotTitle    : Title option
    Padding     : Padding
    Content     : Widget option
}

module Block =

    // ── constructors / setters ────────────────────────────────────────────────

    let empty = {
        Border      = Some Plain
        BorderStyle = Style.defaults
        TopTitle    = None
        BotTitle    = None
        Padding     = Padding.zero
        Content     = None
    }

    let withBorder  b   bl = { bl with Border      = Some b }
    let noBorder        bl = { bl with Border      = None  }
    let withBorderStyle s bl = { bl with BorderStyle = s   }
    let withTopTitle  t  bl = { bl with TopTitle    = Some t }
    let withBotTitle  t  bl = { bl with BotTitle    = Some t }
    let withPadding   p  bl = { bl with Padding     = p }
    let withContent   w  bl = { bl with Content     = Some w }

    /// Quick title setters — take a string for convenience.
    let topTitle text       bl = withTopTitle (Title.make text) bl
    let botTitle text       bl = withBotTitle (Title.make text) bl
    let topTitleC text      bl = withTopTitle (Title.centered text) bl
    let botTitleC text      bl = withBotTitle (Title.centered text) bl

    /// Alias so you can do  Block.empty |> Block.border Rounded
    let border b bl = withBorder b bl

    // ── inner-rect computation ────────────────────────────────────────────────

    /// The rect that content occupies (inside border + padding).
    let innerRect (bl: Block) (outer: Rect) : Rect =
        let bPad =
            match bl.Border with
            | None -> Padding.zero
            | Some _ -> Padding.all 1
        Rect.inset (Padding.make
                        (bPad.Top    + bl.Padding.Top)
                        (bPad.Right  + bl.Padding.Right)
                        (bPad.Bottom + bl.Padding.Bottom)
                        (bPad.Left   + bl.Padding.Left)) outer

    // ── private draw helpers ──────────────────────────────────────────────────

    /// Write a title string into a horizontal border segment starting at startX,
    /// spanning width `span`.  The title glyph replaces the border H chars.
    let private writeTitle (canvas: Canvas) (t: Title) (glH: char)
                           (y: int) (startX: int) (span: int) (st: Style) =
        let text  = t.Text
        // Clamp text to span with a leading/trailing space padding
        let maxLen = max 0 (span - 2)
        let shown  = if text.Length > maxLen then text.[..maxLen - 1] else text
        let x =
            match t.Align with
            | Left   -> startX + 1
            | Right  -> startX + span - shown.Length - 1
            | Center -> startX + (span - shown.Length) / 2
        canvas.PutStr(x, y, shown, t.Style, 1)

    // ── render ────────────────────────────────────────────────────────────────

    let private draw (bl: Block) (canvas: Canvas) (rect: Rect) =
        match bl.Border with
        | None -> ()
        | Some bs ->
            let g  = BorderStyle.glyph bs
            let st = bl.BorderStyle
            let z  = 0
            let x1 = rect.X
            let y1 = rect.Y
            let x2 = rect.X + rect.W - 1
            let y2 = rect.Y + rect.H - 1

            if rect.W < 2 || rect.H < 2 then
                canvas.Fill(rect, Cell.make g.H st z)
            else
                // Corners
                canvas.Set(x1, y1, Cell.make g.TL st z)
                canvas.Set(x2, y1, Cell.make g.TR st z)
                canvas.Set(x1, y2, Cell.make g.BL st z)
                canvas.Set(x2, y2, Cell.make g.BR st z)
                // Top / bottom edges
                canvas.HLine(x1 + 1, x2 - 1, y1, g.H, st, z)
                canvas.HLine(x1 + 1, x2 - 1, y2, g.H, st, z)
                // Left / right edges
                canvas.VLine(x1, y1 + 1, y2 - 1, g.V, st, z)
                canvas.VLine(x2, y1 + 1, y2 - 1, g.V, st, z)

                // Titles (overwrite border H-chars at z=1)
                let span = x2 - x1 - 1
                bl.TopTitle |> Option.iter (fun t ->
                    writeTitle canvas t g.H y1 x1 span st)
                bl.BotTitle |> Option.iter (fun t ->
                    writeTitle canvas t g.H y2 x1 span st)

    let render (bl: Block) : Widget =
        fun canvas rect ->
            draw bl canvas rect
            bl.Content |> Option.iter (fun w ->
                w canvas (innerRect bl rect))

    // ── widget alias ──────────────────────────────────────────────────────────
    let widget = render
