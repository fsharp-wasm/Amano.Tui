module Tests.Layout

open Expecto
open Expecto.Flip
open FsCheck
open Amano.Tui

let private widths lengths total = Layout.horizontal 0 lengths (Rect.ofSize total 1) |> List.map (fun r -> r.W)

/// Lengths a program could write: any mix, any weight.
let private lengthGen =
    Gen.oneof [ Gen.map (fun n -> Fixed n) (Gen.choose (0, 20))
                Gen.map (fun n -> Min n) (Gen.choose (0, 20))
                Gen.map (fun n -> Max n) (Gen.choose (0, 20))
                Gen.map (fun w -> Fill(float w / 4.0)) (Gen.choose (1, 16)) ]

type Lengths = Lengths of Length list * int * int

let private arb =
    gen { let! ls = Gen.listOfLength 4 lengthGen
          let! n = Gen.choose (1, 4)
          let! total = Gen.choose (0, 120)
          let! gap = Gen.choose (0, 3)
          return Lengths(List.truncate n ls, total, gap) }
    |> Arb.fromGen

[<Tests>]
let tests =
    testList "Layout" [
        testList "an example for each kind of length" [
            test "fixed and fill share what is left by weight" {
                Expect.equal "10, then half each" [ 10; 20; 20 ] (widths [ Fixed 10; Fill 1.0; Fill 1.0 ] 50)
                Expect.equal "weights 1 : 3" [ 5; 15 ] (widths [ Fill 1.0; Fill 3.0 ] 20)
            }
            test "a Max takes what is left but not more than its cap" {
                Expect.equal "capped" [ 4; 16 ] (widths [ Max 4; Fill 1.0 ] 20)
            }
            test "spacing is taken from the total and the rectangles do not touch" {
                let rs = Layout.horizontal 2 [ Fixed 3; Fixed 3; Fixed 3 ] (Rect.make 5 0 20 1)
                Expect.equal "x positions" [ 5; 10; 15 ] (rs |> List.map (fun r -> r.X))
            }
            test "no lengths, no rectangles" { Expect.equal "none" [] (Layout.vertical 0 [] (Rect.ofSize 10 10)) }
            test "vertical is horizontal turned" {
                let v = Layout.vertical 1 [ Fixed 2; Fill 1.0 ] (Rect.make 3 4 10 9)
                Expect.equal "rects" [ Rect.make 3 4 10 2; Rect.make 3 7 10 6 ] v
            }
        ]
        testList "for every mix of lengths" [
            testProperty "no size is negative, the slots lie inside the rectangle and in order" <|
                Prop.forAll arb (fun (Lengths(ls, total, gap)) ->
                    let rect = Rect.ofSize total 1
                    let rs = Layout.horizontal gap ls rect
                    let fixedMin = ls |> List.sumBy (function Fixed n | Min n -> n | _ -> 0)
                    // when the minimums do not fit nothing can be promised
                    fixedMin + gap * (ls.Length - 1) > total
                    || (rs.Length = ls.Length
                        && rs |> List.forall (fun r -> r.W >= 0 && r.X >= rect.X && Rect.right r <= Rect.right rect)
                        && rs |> List.pairwise |> List.forall (fun (a, b) -> Rect.right a + gap <= b.X)))
        ]
        testList "combinators" [
            test "pad shrinks the rectangle the widget sees" {
                let seen = ref Rect.zero
                Layout.padAll 2 (fun _ r -> seen.Value <- r) (Canvas()) (Rect.make 1 1 10 6)
                Expect.equal "inset" (Rect.make 3 3 6 2) seen.Value
            }
            test "center puts a fixed size in the middle and never outside" {
                let seen = ref Rect.zero
                Layout.center 4 2 (fun _ r -> seen.Value <- r) (Canvas()) (Rect.ofSize 10 6)
                Expect.equal "middle" (Rect.make 3 2 4 2) seen.Value
                Layout.center 40 20 (fun _ r -> seen.Value <- r) (Canvas()) (Rect.ofSize 10 6)
                Expect.equal "cut to the rectangle" (Rect.make 0 0 10 6) seen.Value
            }
            test "overlay draws the later layer over the earlier" {
                let c = Canvas()
                Layout.overlay [ Layout.fill 'a' Style.defaults; Layout.fill 'b' Style.defaults ] c (Rect.ofSize 2 1)
                Expect.equal "same layer, the later wins" "bb" (Renderer.toPlainString c)
            }
            test "grid puts every cell in its row and column" {
                let c = Canvas()
                let cell ch = Layout.fill ch Style.defaults
                Layout.grid [ Fixed 1; Fixed 1 ] [ Fixed 2; Fixed 1 ] 0 0 [ [ cell 'a'; cell 'b' ]; [ cell 'c'; cell 'd' ] ] c (Rect.ofSize 3 2)
                Expect.equal "2 x 2" "aab\nccd" (Renderer.toPlainString c)
            }
        ]
    ]
