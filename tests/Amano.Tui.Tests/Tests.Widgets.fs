module Tests.Widgets

open Expecto
open Amano.Tui

let private draw (w: Widget) width height =
    let c = Canvas()
    w c (Rect.ofSize width height)
    c

let private plain (c: Canvas) = Renderer.plainLines c

let private tree =
    let n label children = TreeNode.branch label () children
    [ n "src" [ n "Core" [ TreeNode.leaf "Cell.fs" (); TreeNode.leaf "Canvas.fs" () ]; n "Widgets" [ TreeNode.leaf "Table.fs" () ] ]
      TreeNode.leaf "README.md" () ]

/// Every widget with something to show, by a name.
let private widgets : (string * Widget) list =
    [ "text", Text.plain "a paragraph that is longer than the little room it gets, so it wraps" |> Text.withWrap true |> Text.render
      "block", Block.empty |> Block.topTitle " title " |> Block.botTitle " bottom " |> Block.withContent (Text.plain "inside" |> Text.render) |> Block.render
      "gauge", Gauge.defaults |> Gauge.withRatio 0.5 |> Gauge.withLabel "half" |> Gauge.render
      "sparkline", Sparkline.make [ 1.0; 3.0; 2.0; 8.0; 5.0 ] |> Sparkline.render
      "table", Table.defaults [ Column.make "a" (Fill 1.0); Column.make "b" (Fixed 4) ] [ [ "one"; "1" ]; [ "two"; "2" ] ] |> Table.withBorder Rounded |> Table.render
      "list", SelectList.defaults [ ListItem.make "one"; ListItem.make "two"; ListItem.make "three" ] |> SelectList.withSelected 1 |> SelectList.render
      "tabs", Tabs.defaults [ "one"; "two"; "three" ] |> Tabs.withSelected 1 |> Tabs.render
      "tree", TreeWidget.defaults tree |> TreeWidget.render ]

[<Tests>]
let tests =
    testList "Widgets" [
        testList "gauge" [
            test "the ratio is kept between 0 and 1" {
                Expect.equal (Gauge.withRatio 1.5 Gauge.defaults).Ratio 1.0 "above"
                Expect.equal (Gauge.withRatio -0.5 Gauge.defaults).Ratio 0.0 "below"
            }
            test "the label and the percentage are centred over the bar" {
                let g = Gauge.defaults |> Gauge.withRatio 0.5 |> Gauge.withLabel "disk" |> Gauge.render
                Expect.equal (plain (draw g 14 1)) [ "   disk 50%   " ] "label"
            }
            test "the filled part is as wide as the ratio says" {
                let g = Gauge.defaults |> Gauge.withRatio 0.3 |> Gauge.noLabel |> Gauge.render
                let c = draw g 10 1
                let filled = [ 0 .. 9 ] |> List.filter (fun x -> (c.Get(x, 0)).Style = Gauge.defaults.FilledSt) |> List.length
                Expect.equal filled 3 "3 of 10 cells"
            }
        ]
        test "a sparkline of a series, the highest value is the full block" {
            let s = Sparkline.make [ 0.0; 1.0; 2.0; 3.0; 4.0; 5.0; 6.0; 7.0; 8.0 ] |> Sparkline.render
            Expect.equal (plain (draw s 9 1)) [ " ▁▂▃▄▅▆▇█" ] "blocks"
        }
        test "the selected entry has the marker and its own style" {
            let l = SelectList.defaults [ ListItem.make "one"; ListItem.make "two" ] |> SelectList.withSelected 1
            let c = draw (SelectList.render l) 8 2
            Expect.stringStarts (plain c).[1] "▶ two" "marker on the second row"
            Expect.isFalse ((plain c).[0].Contains "▶") "not on the first"
            Expect.equal (c.Get(2, 1)).Style l.SelectedSt "style"
        }
        test "a collapsed branch hides what is under it" {
            let open' = TreeWidget.defaults tree |> TreeWidget.render
            let shut = TreeWidget.defaults [ TreeNode.collapse tree.Head; tree.[1] ] |> TreeWidget.render
            Expect.isGreaterThan (plain (draw open' 30 10) |> List.filter ((<>) "" << fun s -> s.Trim()) |> List.length) 3 "open: every row"
            Expect.equal (plain (draw shut 30 10) |> List.filter (fun s -> s.Trim() <> "") |> List.length) 2 "shut: the two roots"
        }
        test "the tree, with its connectors" { Golden.check "tree.plain.txt" (Renderer.toPlainString (draw (TreeWidget.defaults tree |> TreeWidget.render) 24 6)) }
        // The layout gives every widget a slot and cuts it there: a table in a slot of no width, a tab bar wider than its slot, must not touch the neighbour.
        testList "in a slot of the layout" [
            for (name, w) in widgets do
                test $"{name} stays inside its slot" {
                    for (rw, rh) in [ 0, 0; 1, 1; 2, 1; 1, 5; 3, 3; 9, 4; 80, 24 ] do
                        let r = Rect.make 5 3 rw rh
                        let c = Canvas()
                        Layout.vStack 0 [ w, Fixed rh ] c r
                        for (x, y, _) in c.AllCells() do
                            Expect.isTrue (Rect.contains (Point.make x y) r) $"{name} wrote ({x},{y}) outside {r}"
                }
        ]
        test "clipped cuts a text at the edge of its slot" {
            let c = Canvas()
            Layout.clipped (fun cv r -> cv.Put(r.X, r.Y, "abcdefgh")) c (Rect.make 2 0 3 1)
            Expect.equal (Renderer.plainLines c) [ "  abc" ] "three cells"
        }
        test "a clip inside a clip is the part that both have" {
            let c = Canvas()
            c.Clipped(Rect.make 0 0 4 1, fun cv -> cv.Clipped(Rect.make 2 0 10 1, fun cv2 -> cv2.Put(0, 0, "xxxxxxxx") |> ignore; cv2.Put(2, 0, "abcdef")))
            Expect.equal (Renderer.plainLines c) [ "  ab" ] "the overlap, columns 2 and 3"
        }
    ]
