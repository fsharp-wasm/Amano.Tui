namespace Amano.Tui

// ─────────────────────────────────────────────────────────────────────────────
// Style  —  complete character rendering style
//
// Decorations use a [<Flags>] enum backed by a byte, so a Style fits in
// two Color values + one byte — compact enough to keep in every Cell.
// ─────────────────────────────────────────────────────────────────────────────

/// Text decoration flags.  Combine with ||| .
[<System.Flags>]
type Decoration =
    | None          = 0uy
    | Bold          = 1uy   // SGR 1
    | Dim           = 2uy   // SGR 2
    | Italic        = 4uy   // SGR 3
    | Underline     = 8uy   // SGR 4
    | Blink         = 16uy  // SGR 5
    | Reverse       = 32uy  // SGR 7
    | Strikethrough = 64uy  // SGR 9
    | Overline      = 128uy // SGR 53

/// Complete rendering style for a single cell.
[<Struct>]
type Style = {
    Fg   : Color
    Bg   : Color
    Deco : Decoration
}

module Style =

    // ── Defaults ──────────────────────────────────────────────────────────────

    let defaults  = { Fg = Color.Default; Bg = Color.Default; Deco = Decoration.None }
    let normal    = defaults

    // ── Decoration presets ────────────────────────────────────────────────────

    let bold          = { defaults with Deco = Decoration.Bold }
    let dim           = { defaults with Deco = Decoration.Dim }
    let italic        = { defaults with Deco = Decoration.Italic }
    let underline     = { defaults with Deco = Decoration.Underline }
    let strikethrough = { defaults with Deco = Decoration.Strikethrough }
    let reverse       = { defaults with Deco = Decoration.Reverse }

    // ── Foreground color presets ──────────────────────────────────────────────

    let fg c            = { defaults with Fg = c }
    let black           = fg Color.Black
    let red             = fg Color.Red
    let green           = fg Color.Green
    let yellow          = fg Color.Yellow
    let blue            = fg Color.Blue
    let magenta         = fg Color.Magenta
    let cyan            = fg Color.Cyan
    let white           = fg Color.White
    let gray            = fg Color.BrightBlack
    let brightRed       = fg Color.BrightRed
    let brightGreen     = fg Color.BrightGreen
    let brightYellow    = fg Color.BrightYellow
    let brightBlue      = fg Color.BrightBlue
    let brightMagenta   = fg Color.BrightMagenta
    let brightCyan      = fg Color.BrightCyan
    let brightWhite     = fg Color.BrightWhite

    // ── Composition helpers ───────────────────────────────────────────────────

    let withFg  c s = { s with Fg   = c }
    let withBg  c s = { s with Bg   = c }
    let withDeco d s = { s with Deco = s.Deco ||| d }
    let withBold          s = withDeco Decoration.Bold          s
    let withDim           s = withDeco Decoration.Dim           s
    let withItalic        s = withDeco Decoration.Italic        s
    let withUnderline     s = withDeco Decoration.Underline     s
    let withBlink         s = withDeco Decoration.Blink         s
    let withReverse       s = withDeco Decoration.Reverse       s
    let withStrikethrough s = withDeco Decoration.Strikethrough s
    let withOverline      s = withDeco Decoration.Overline      s

    // ── ANSI decoration SGR codes ─────────────────────────────────────────────

    /// Collect all active SGR codes for the decoration flags.
    let decoSgrCodes (d: Decoration) : int list =
        [ if d &&& Decoration.Bold          <> Decoration.None then yield 1
          if d &&& Decoration.Dim           <> Decoration.None then yield 2
          if d &&& Decoration.Italic        <> Decoration.None then yield 3
          if d &&& Decoration.Underline     <> Decoration.None then yield 4
          if d &&& Decoration.Blink         <> Decoration.None then yield 5
          if d &&& Decoration.Reverse       <> Decoration.None then yield 7
          if d &&& Decoration.Strikethrough <> Decoration.None then yield 9
          if d &&& Decoration.Overline      <> Decoration.None then yield 53 ]
