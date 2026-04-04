namespace Amano.Tui

// ─────────────────────────────────────────────────────────────────────────────
// Color  —  terminal color representation
//
// Supports all modern terminal color models:
//   • Named ANSI-16 colors  (universal support)
//   • 256-color palette      (xterm-256color)
//   • 24-bit true-color      (most modern terminals)
// ─────────────────────────────────────────────────────────────────────────────

/// Terminal color specification.
[<RequireQualifiedAccess>]
type Color =
    /// No color — inherit terminal default.
    | Default
    // ── ANSI 8 standard colors ────────────────────────────────────────────────
    | Black | Red | Green | Yellow | Blue | Magenta | Cyan | White
    // ── ANSI 8 bright variants ────────────────────────────────────────────────
    | BrightBlack | BrightRed   | BrightGreen  | BrightYellow
    | BrightBlue  | BrightMagenta | BrightCyan | BrightWhite
    // ── Extended palette ──────────────────────────────────────────────────────
    /// xterm 256-color palette index (0–255).
    | Indexed of byte
    /// 24-bit true-color RGB (each component 0–255).
    | Rgb of r: byte * g: byte * b: byte

module Color =

    // ── ANSI SGR parameter strings ────────────────────────────────────────────

    let private namedFgCode = function
        | Color.Black          -> 30 | Color.Red            -> 31
        | Color.Green          -> 32 | Color.Yellow         -> 33
        | Color.Blue           -> 34 | Color.Magenta        -> 35
        | Color.Cyan           -> 36 | Color.White          -> 37
        | Color.BrightBlack    -> 90 | Color.BrightRed      -> 91
        | Color.BrightGreen    -> 92 | Color.BrightYellow   -> 93
        | Color.BrightBlue     -> 94 | Color.BrightMagenta  -> 95
        | Color.BrightCyan     -> 96 | Color.BrightWhite    -> 97
        | _                    -> 39  // default fg fallback

    /// ANSI SGR parameter for foreground use.  Empty string = no-op (Default).
    let fgParam = function
        | Color.Default    -> ""
        | Color.Indexed n  -> sprintf "38;5;%d" (int n)
        | Color.Rgb(r,g,b) -> sprintf "38;2;%d;%d;%d" (int r) (int g) (int b)
        | named            -> string (namedFgCode named)

    /// ANSI SGR parameter for background use.  Empty string = no-op (Default).
    let bgParam = function
        | Color.Default    -> ""
        | Color.Indexed n  -> sprintf "48;5;%d" (int n)
        | Color.Rgb(r,g,b) -> sprintf "48;2;%d;%d;%d" (int r) (int g) (int b)
        | named            -> string (namedFgCode named + 10)  // bg = fg + 10

    // ── Palette helpers ───────────────────────────────────────────────────────

    /// Linear blend between two Rgb colors.  t=0 → a,  t=1 → b.
    let blend (t: float) = function
        | Color.Rgb(r1,g1,b1), Color.Rgb(r2,g2,b2) ->
            let lerp x y = byte (float x + t * float (int y - int x))
            Color.Rgb(lerp r1 r2, lerp g1 g2, lerp b1 b2)
        | a, b -> if t < 0.5 then a else b

    /// Convenience constructor for true-color from int components (clamped 0-255).
    let rgb r g b = Color.Rgb(byte (max 0 (min 255 r)), byte (max 0 (min 255 g)), byte (max 0 (min 255 b)))

    // ── Common Rgb presets ────────────────────────────────────────────────────

    let navy    = Color.Rgb(0uy,   0uy,  128uy)
    let teal    = Color.Rgb(0uy,  128uy, 128uy)
    let orange  = Color.Rgb(255uy, 165uy, 0uy)
    let pink    = Color.Rgb(255uy, 105uy, 180uy)
    let purple  = Color.Rgb(128uy,  0uy, 128uy)
