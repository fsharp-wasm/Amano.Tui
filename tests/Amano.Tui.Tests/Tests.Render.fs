module Tests.Render

open Expecto
open Amano.Tui

let private esc = "\x1b"

let private draw (w: Widget) width height =
    let c = Canvas()
    w c (Rect.ofSize width height)
    c

let private styled ch style = Cell.styled ch style

/// Every border style, one under the other: the characters a terminal has to be able to show.
let private borders : Widget =
    let box style = Block.empty |> Block.withBorder style |> Block.render
    Layout.vStack 0 [ for s in [ Plain; Rounded; Double; Thick; Dashed; Ascii ] -> box s, Fixed 3 ]

[<Tests>]
let tests =
    testList "Renderer" [
        testList "golden frames (the same bytes on every operating system)" [
            test "the dashboard, plain" { Golden.check "dashboard.plain.txt" (Renderer.toPlainString (Dashboard.Frame.build ())) }
            test "the dashboard, with colour" { Golden.check "dashboard.ansi.txt" (Renderer.toAnsiString (Dashboard.Frame.build ())) }
            test "the border styles" { Golden.check "borders.plain.txt" (Renderer.toPlainString (draw borders 10 18)) }
            test "a frame drawn twice is the same frame" {
                Expect.equal (Renderer.toAnsiString (Dashboard.Frame.build ())) (Renderer.toAnsiString (Dashboard.Frame.build ())) "deterministic"
            }
        ]
        testList "lines" [
            test "lines are joined by LF whatever the operating system's newline is" {
                let s = Renderer.toAnsiString (Dashboard.Frame.build ())
                Expect.isFalse (s.Contains '\r') "no CR"
                Expect.equal (s.Split('\n').Length) Dashboard.Frame.height "one line per row"
            }
            test "a style is switched when it changes, and reset only if the row ends in one" {
                let c = Canvas()
                c.Set(0, 0, styled 'a' Style.red)
                c.Set(1, 0, Cell.plain 'b')
                c.Set(0, 1, Cell.plain 'c')
                c.Set(1, 1, styled 'd' Style.red)
                Expect.equal (Renderer.ansiLines c) [ $"{esc}[0;31ma{esc}[0mb"; $"c{esc}[0;31md{esc}[0m" ] "rows"
            }
            test "a region is cut out of the frame and padded where the canvas has nothing" {
                let c = Canvas()
                c.Put(0, 0, "abcd")
                c.Put(0, 1, "efgh")
                Expect.equal (Renderer.regionAnsiLines c (Rect.make 1 0 5 2)) [ "bcd  "; "fgh  " ] "region"
            }
        ]
        testList "diff" [
            let snap (c: Canvas) = c.Snapshot(3, 2)
            test "nothing changed, nothing written" {
                let c = Canvas()
                c.Put(0, 0, "abc")
                Expect.equal (Renderer.diffAnsi (snap c) (snap c)) "" "empty"
            }
            test "one cell changed: move to it, style, character, reset" {
                let a = Canvas()
                a.Put(0, 0, "abc")
                let b = Canvas()
                b.Put(0, 0, "abc")
                b.Set(1, 1, styled 'x' Style.red)
                Expect.equal (Renderer.diffAnsi (snap a) (snap b)) $"{esc}[2;2H{esc}[0;31mx{esc}[0m" "diff"
            }
            test "the cells of a smaller of the two frames are compared, not more" {
                let a = Canvas()
                a.Put(0, 0, "abc")
                let b = Canvas()
                b.Put(0, 0, "abcd")
                Expect.equal (Renderer.diffAnsi (a.Snapshot(3, 1)) (b.Snapshot(4, 1))) "" "same where both have cells"
            }
        ]
    ]
