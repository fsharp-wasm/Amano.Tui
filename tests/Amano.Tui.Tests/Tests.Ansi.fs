module Tests.Ansi

open System.Globalization
open Expecto
open Amano.Tui

let private esc = "\x1b"

let private named =
    [ Color.Black, "30", "40"; Color.Red, "31", "41"; Color.Green, "32", "42"; Color.Yellow, "33", "43"
      Color.Blue, "34", "44"; Color.Magenta, "35", "45"; Color.Cyan, "36", "46"; Color.White, "37", "47"
      Color.BrightBlack, "90", "100"; Color.BrightRed, "91", "101"; Color.BrightGreen, "92", "102"; Color.BrightYellow, "93", "103"
      Color.BrightBlue, "94", "104"; Color.BrightMagenta, "95", "105"; Color.BrightCyan, "96", "106"; Color.BrightWhite, "97", "107" ]

let private every = (Color.Default :: (named |> List.map (fun (c, _, _) -> c))) @ [ Color.Indexed 0uy; Color.Indexed 255uy; Color.Rgb(0uy, 0uy, 0uy); Color.Rgb(255uy, 128uy, 1uy) ]

[<Tests>]
let tests =
    testList "Ansi" [
        testList "colour parameters" (
            [ for (c, fg, bg) in named ->
                test $"{c}: foreground {fg}, background {bg}" {
                    Expect.equal (Ansi.fgParam c) fg "foreground"
                    Expect.equal (Ansi.bgParam c) bg "background"
                } ]
            @ [ test "the default colour has no parameter (the terminal's own)" {
                    Expect.equal (Ansi.fgParam Color.Default) "" "fg"
                    Expect.equal (Ansi.bgParam Color.Default) "" "bg"
                }
                test "indexed and true colour" {
                    Expect.equal (Ansi.fgParam (Color.Indexed 208uy)) "38;5;208" "indexed fg"
                    Expect.equal (Ansi.bgParam (Color.Indexed 17uy)) "48;5;17" "indexed bg"
                    Expect.equal (Ansi.fgParam (Color.Rgb(255uy, 128uy, 1uy))) "38;2;255;128;1" "rgb fg"
                    Expect.equal (Ansi.bgParam (Color.Rgb(0uy, 10uy, 200uy))) "48;2;0;10;200" "rgb bg"
                }
                // The two modules say the same thing twice today (Color and Ansi); this pins them to each other until one of them goes.
                test "Color and Ansi agree on every colour" {
                    for c in every do
                        Expect.equal (Color.fgParam c) (Ansi.fgParam c) $"fg of {c}"
                        Expect.equal (Color.bgParam c) (Ansi.bgParam c) $"bg of {c}"
                } ])
        testList "style escapes" [
            test "the default style is a reset" { Expect.equal (Ansi.styleEscape Style.defaults) $"{esc}[0m" "reset" }
            test "colours and decorations, after the reset, in the order of the bits" {
                let s = { Fg = Color.Red; Bg = Color.Rgb(1uy, 2uy, 3uy); Deco = Decoration.Bold ||| Decoration.Underline ||| Decoration.Strikethrough }
                Expect.equal (Ansi.styleEscape s) $"{esc}[0;31;48;2;1;2;3;1;4;9m" "escape"
            }
            test "every decoration has its code" {
                let codes = [ Decoration.Bold, 1; Decoration.Dim, 2; Decoration.Italic, 3; Decoration.Underline, 4; Decoration.Blink, 5; Decoration.Reverse, 7; Decoration.Strikethrough, 9; Decoration.Overline, 53 ]
                for (d, n) in codes do
                    Expect.equal (Ansi.styleEscape { Style.defaults with Deco = d }) $"{esc}[0;{n}m" $"{d}"
            }
            test "no escape for a style that did not change" {
                Expect.equal (Ansi.transitionEscape Style.red Style.red) "" "same"
                Expect.equal (Ansi.transitionEscape Style.red Style.blue) $"{esc}[0;34m" "other"
            }
        ]
        testList "cursor" [
            test "moveTo is one-based, row first" {
                Expect.equal (Ansi.moveTo 0 0) $"{esc}[1;1H" "origin"
                Expect.equal (Ansi.moveTo 4 2) $"{esc}[3;5H" "col 4 row 2"
            }
            test "screen control sequences" {
                Expect.equal Ansi.altScreenEnter $"{esc}[?1049h" "alt on"
                Expect.equal Ansi.altScreenLeave $"{esc}[?1049l" "alt off"
                Expect.equal Ansi.hideCursor $"{esc}[?25l" "hide"
                Expect.equal Ansi.showCursor $"{esc}[?25h" "show"
            }
        ]
        // The output is read by a terminal, not by a person: a machine whose number format is Turkish or Arabic must write the same digits.
        testList "culture" [
            for name in [ "tr-TR"; "de-DE"; "ar-SA"; "fa-IR"; "th-TH" ] ->
                test $"the same bytes under {name}" {
                    let render () =
                        let frame = Dashboard.Frame.build ()
                        Renderer.toAnsiString frame + Ansi.styleEscape { Style.defaults with Fg = Color.Rgb(255uy, 128uy, 1uy) }
                    let before = render ()
                    let saved = CultureInfo.CurrentCulture
                    try
                        CultureInfo.CurrentCulture <- CultureInfo(name)
                        CultureInfo.CurrentUICulture <- CultureInfo(name)
                        Expect.equal (render ()) before "bytes"
                    finally
                        CultureInfo.CurrentCulture <- saved
                        CultureInfo.CurrentUICulture <- saved
                }
        ]
    ]
