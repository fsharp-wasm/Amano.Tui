namespace Amano.Tui

// ─────────────────────────────────────────────────────────────────────────────
// Ansi  —  ANSI SGR escape sequence construction
// ─────────────────────────────────────────────────────────────────────────────
//
// Responsible for converting Style values into the minimal ANSI escape strings
// needed to transition from one style to another.  The renderer calls this
// module to build output — nothing here performs I/O.
//
// Reference:  ECMA-48 §8.3.117  (SGR — Select Graphic Rendition)
// Reset:      ESC [ 0 m
// General:    ESC [ <p1> ; <p2> ; ... m
// ─────────────────────────────────────────────────────────────────────────────

module Ansi =

    // ── raw escape building ──────────────────────────────────────────────────

    let [<Literal>] private Esc = "\x1b"

    /// Build a raw SGR escape: ESC [ params m
    let private sgr (ps: string) = $"{Esc}[{ps}m"

    /// The full reset sequence (SGR 0).
    let reset = sgr "0"

    // ── color params ─────────────────────────────────────────────────────────

    /// ANSI SGR parameter for a foreground color (empty string → no-op).
    let fgParam (c: Color) =
        match c with
        | Color.Default                -> ""
        | Color.Black                  -> "30" | Color.Red            -> "31"
        | Color.Green                  -> "32" | Color.Yellow         -> "33"
        | Color.Blue                   -> "34" | Color.Magenta        -> "35"
        | Color.Cyan                   -> "36" | Color.White          -> "37"
        | Color.BrightBlack            -> "90" | Color.BrightRed      -> "91"
        | Color.BrightGreen            -> "92" | Color.BrightYellow   -> "93"
        | Color.BrightBlue             -> "94" | Color.BrightMagenta  -> "95"
        | Color.BrightCyan             -> "96" | Color.BrightWhite    -> "97"
        | Color.Indexed n              -> $"38;5;{n}"
        | Color.Rgb(r, g, b)           -> $"38;2;{r};{g};{b}"

    /// ANSI SGR parameter for a background color (empty string → no-op).
    let bgParam (c: Color) =
        match c with
        | Color.Default                -> ""
        | Color.Black                  -> "40" | Color.Red            -> "41"
        | Color.Green                  -> "42" | Color.Yellow         -> "43"
        | Color.Blue                   -> "44" | Color.Magenta        -> "45"
        | Color.Cyan                   -> "46" | Color.White          -> "47"
        | Color.BrightBlack           -> "100" | Color.BrightRed      -> "101"
        | Color.BrightGreen          -> "102"  | Color.BrightYellow   -> "103"
        | Color.BrightBlue           -> "104"  | Color.BrightMagenta  -> "105"
        | Color.BrightCyan           -> "106"  | Color.BrightWhite    -> "107"
        | Color.Indexed n              -> $"48;5;{n}"
        | Color.Rgb(r, g, b)           -> $"48;2;{r};{g};{b}"

    // ── decoration params ────────────────────────────────────────────────────

    let private decoParam (d: Decoration) : int =
        match d with
        | Decoration.Bold          -> 1
        | Decoration.Dim           -> 2
        | Decoration.Italic        -> 3
        | Decoration.Underline     -> 4
        | Decoration.Blink         -> 5
        | Decoration.Reverse       -> 7
        | Decoration.Strikethrough -> 9
        | Decoration.Overline      -> 53
        | _                        -> 0   // Decoration.None or unused bits

    // ── style → SGR ──────────────────────────────────────────────────────────

    /// Build the complete SGR escape sequence for a Style.
    /// Always starts with reset (0) so callers need not track reset state.
    let styleEscape (s: Style) =
        let parts = System.Collections.Generic.List<string>()
        parts.Add("0")  // reset first
        let fg = fgParam s.Fg
        if fg <> "" then parts.Add(fg)
        let bg = bgParam s.Bg
        if bg <> "" then parts.Add(bg)
        // Decoration is a [<Flags>] byte enum; enumerate set bits
        for bit in 0 .. 7 do
            let flag = LanguagePrimitives.EnumOfValue<byte, Decoration>(1uy <<< bit)
            if s.Deco &&& flag <> Decoration.None then
                let code = decoParam flag
                if code > 0 then parts.Add(string code)
        sgr (System.String.Join(";", parts))

    /// Returns the escape sequence needed to transition from `prev` to `next`.
    /// Returns "" if the style is unchanged; returns styleEscape if a full
    /// resequence is cheapest.
    let transitionEscape (prev: Style) (next: Style) =
        if prev = next then ""
        else styleEscape next

    // ── cursor movement ──────────────────────────────────────────────────────

    /// Move cursor to absolute (col+1, row+1) — terminal is 1-based.
    let moveTo (col: int) (row: int) = $"{Esc}[{row + 1};{col + 1}H"

    /// Save cursor position.
    let saveCursor = $"{Esc}[s"
    /// Restore cursor position.
    let restoreCursor = $"{Esc}[u"

    // ── screen control ───────────────────────────────────────────────────────

    /// Enter alternate-screen buffer.
    let altScreenEnter  = $"{Esc}[?1049h"
    /// Leave alternate-screen buffer.
    let altScreenLeave  = $"{Esc}[?1049l"
    /// Hide cursor.
    let hideCursor      = $"{Esc}[?25l"
    /// Show cursor.
    let showCursor      = $"{Esc}[?25h"
    /// Clear screen and move cursor to origin.
    let clearScreen     = $"{Esc}[2J{Esc}[H"
