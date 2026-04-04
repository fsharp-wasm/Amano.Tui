namespace Amano.Tui

// ─────────────────────────────────────────────────────────────────────────────
// Geometry  —  spatial primitives for layout
// ─────────────────────────────────────────────────────────────────────────────

/// A 2-D point (column, row).
[<Struct>]
type Point = { X: int; Y: int }

/// Dimensions of a rectangular region.
[<Struct>]
type Size = { W: int; H: int }

/// A rectangular region (position + size).
[<Struct>]
type Rect = { X: int; Y: int; W: int; H: int }

/// Horizontal alignment.
type HAlign = Left | Center | Right

/// Vertical alignment.
type VAlign = Top | Middle | Bottom

/// Uniform padding on all four sides.
[<Struct>]
type Padding = { Top: int; Right: int; Bottom: int; Left: int }

module Point =
    let origin          = { X = 0; Y = 0 }
    let make x y        = { X = x; Y = y }
    let move dx dy p    = { X = p.X + dx; Y = p.Y + dy }
    let add a b         = { X = a.X + b.X; Y = a.Y + b.Y }

module Size =
    let zero            = { W = 0; H = 0 }
    let make w h        = { W = w; H = h }
    let clamp mn mx s   = { W = max mn.W (min mx.W s.W); H = max mn.H (min mx.H s.H) }
    let expand dw dh s  = { W = s.W + dw; H = s.H + dh }
    let shrink dw dh s  = { W = max 0 (s.W - dw); H = max 0 (s.H - dh) }

module Rect =
    let zero            = { X = 0; Y = 0; W = 0; H = 0 }
    let make x y w h    = { X = x; Y = y; W = w; H = h }
    let ofSize w h      = { X = 0; Y = 0; W = w; H = h }
    let right   r       = r.X + r.W
    let bottom  r       = r.Y + r.H
    let size    r       = { W = r.W; H = r.H }
    let origin  r       = { X = r.X; Y = r.Y }

    let contains (p: Point) r =
        p.X >= r.X && p.X < r.X + r.W &&
        p.Y >= r.Y && p.Y < r.Y + r.H

    /// Inset rect by padding.
    let inset (p: Padding) r =
        { X = r.X + p.Left
          Y = r.Y + p.Top
          W = max 0 (r.W - p.Left - p.Right)
          H = max 0 (r.H - p.Top  - p.Bottom) }

    /// Clip rect to fit within outer.
    let clamp (outer: Rect) r =
        let x  = max r.X outer.X
        let y  = max r.Y outer.Y
        let x2 = min (r.X + r.W) (outer.X + outer.W)
        let y2 = min (r.Y + r.H) (outer.Y + outer.H)
        { X = x; Y = y; W = max 0 (x2 - x); H = max 0 (y2 - y) }

    /// Offset rect by dx, dy.
    let offset dx dy (r: Rect) = ({ r with X = r.X + dx; Y = r.Y + dy } : Rect)

    /// Split horizontally at relative x. Returns (left, right).
    let splitH x (r: Rect) =
        let l  = ({ r with W = min x r.W }           : Rect)
        let rr = ({ r with X = r.X + l.W; W = max 0 (r.W - l.W) } : Rect)
        (l, rr)

    /// Split vertically at relative y. Returns (top, bottom).
    let splitV y (r: Rect) =
        let t = ({ r with H = min y r.H }           : Rect)
        let b = ({ r with Y = r.Y + t.H; H = max 0 (r.H - t.H) } : Rect)
        (t, b)

module Padding =
    let zero  = { Top = 0; Right = 0; Bottom = 0; Left = 0 }
    let all n = { Top = n; Right = n; Bottom = n; Left = n }
    let xy x y = { Top = y; Right = x; Bottom = y; Left = x }
    let make t r b l = { Top = t; Right = r; Bottom = b; Left = l }
    let total (p: Padding) = (p.Left + p.Right, p.Top + p.Bottom)
