namespace Amano.Tui

// ─────────────────────────────────────────────────────────────────────────────
// Cell  —  a single rendered terminal character
//
// Z is the layer index used for compositing: a cell with higher Z wins when
// two writes target the same position.  Default layer is 0.
// ─────────────────────────────────────────────────────────────────────────────

/// A single character cell in the framebuffer.
[<Struct>]
type Cell = {
    Char  : char
    Style : Style
    Z     : int
}

module Cell =

    /// The empty cell: space with default style on layer 0.
    let empty = { Char = ' '; Style = Style.defaults; Z = 0 }

    /// Construct a cell on a specific layer.
    let make ch style z = { Char = ch; Style = style; Z = z }

    /// Construct a cell on layer 0 with default style.
    let plain ch = { Char = ch; Style = Style.defaults; Z = 0 }

    /// Construct a cell on layer 0 with the given style.
    let styled ch style = { Char = ch; Style = style; Z = 0 }

    /// True when this cell has a non-default style or non-space character.
    let isBlank c = c.Char = ' ' && c.Style = Style.defaults
