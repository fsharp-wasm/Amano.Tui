module Tests.Canvas

open Expecto
open Amano.Tui

let private at ch z = Cell.make ch Style.defaults z

[<Tests>]
let tests =
    testList "Canvas" [
        test "an empty canvas has no size, and reads as the empty cell" {
            let c = Canvas()
            Expect.equal (c.Width, c.Height) (0, 0) "size"
            Expect.equal (c.Get(3, 4)) Cell.empty "cell"
            Expect.isFalse (c.HasCell(3, 4)) "has"
        }
        test "the size is the box around what was written" {
            let c = Canvas()
            c.Set(4, 2, Cell.plain 'x')
            Expect.equal (c.Width, c.Height) (5, 3) "size"
        }
        test "a negative position is ignored" {
            let c = Canvas()
            c.Set(-1, 0, Cell.plain 'x')
            c.Set(0, -1, Cell.plain 'x')
            Expect.equal (c.Width, c.Height) (0, 0) "nothing written"
        }
        test "the higher layer wins, a lower one does not overwrite, an equal one does" {
            let c = Canvas()
            c.Set(0, 0, at 'a' 1)
            c.Set(0, 0, at 'b' 0)
            Expect.equal (c.Get(0, 0)).Char 'a' "lower layer is a no-op"
            c.Set(0, 0, at 'c' 1)
            Expect.equal (c.Get(0, 0)).Char 'c' "equal layer overwrites"
            c.Set(0, 0, at 'd' 2)
            Expect.equal (c.Get(0, 0)).Char 'd' "higher layer wins"
        }
        test "Clear forgets everything" {
            let c = Canvas()
            c.Put(0, 0, "abc")
            c.Clear()
            Expect.equal (c.Width, c.Height) (0, 0) "size"
            Expect.isFalse (c.HasCell(0, 0)) "cell"
        }
        test "Fill and Erase cover the rectangle and nothing else" {
            let c = Canvas()
            c.Fill(Rect.make 1 1 2 2, Cell.plain '#')
            Expect.equal (Renderer.toPlainString c) "   \n ##\n ##" "filled"
            c.Erase(Rect.make 1 1 1 1)
            Expect.equal (c.Get(1, 1)) Cell.empty "erased"
            Expect.equal (c.Get(2, 1)).Char '#' "neighbour kept"
        }
        testList "text" [
            test "PutAligned left, right and centre, and the text is cut to the width" {
                let line align s =
                    let c = Canvas()
                    c.PutAligned(0, 0, 6, s, align, Style.defaults, 0)
                    (Renderer.plainLines c).Head
                Expect.equal (line Left "ab") "ab" "left"
                Expect.equal (line Right "ab") "    ab" "right"
                Expect.equal (line Center "ab") "  ab" "centre"
                Expect.equal (line Left "abcdefgh") "abcdef" "cut, left"
                Expect.equal (line Right "abcdefgh") "cdefgh" "cut, right"
            }
        ]
        test "Blit copies with an offset and lifts the layer" {
            let src = Canvas()
            src.Set(0, 0, at 'a' 0)
            let dst = Canvas()
            dst.Set(2, 1, at 'x' 1)
            dst.Blit(src, 2, 1, 0)
            Expect.equal (dst.Get(2, 1)).Char 'x' "a lower layer does not cover"
            dst.Blit(src, 2, 1, 5)
            Expect.equal (dst.Get(2, 1)).Char 'a' "a lifted one does"
            Expect.equal (dst.Get(2, 1)).Z 5 "layer"
        }
        test "a snapshot is the size that was asked for, rows first" {
            let c = Canvas()
            c.Put(0, 0, "ab")
            c.Put(0, 1, "cd")
            let snap = c.Snapshot(3, 3)
            Expect.equal (Array2D.length1 snap, Array2D.length2 snap) (3, 3) "size"
            Expect.equal snap.[1, 0].Char 'c' "[row, col]"
            Expect.equal snap.[2, 2] Cell.empty "outside what was written"
        }
    ]
