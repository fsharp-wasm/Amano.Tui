namespace Amano.Tui

// ─────────────────────────────────────────────────────────────────────────────
// Layout  —  constraint-based area splitting
// ─────────────────────────────────────────────────────────────────────────────
//
// A Widget is just a render function:  Canvas -> Rect -> unit
// Layout splits a Rect into sub-rects; callers render widgets into those.
//
// Length describes how a slot should be sized in one dimension:
//   Fixed n   — exactly n cells
//   Min   n   — at least n cells (takes remaining space)
//   Max   n   — at most n cells (takes remaining space capped at n)
//   Fill  w   — proportional share of free space (weight w)
//   Auto      — ask the widget (not used by the low-level splitter)
// ─────────────────────────────────────────────────────────────────────────────

/// Describes how a layout slot should be sized in one axis.
type Length =
    | Fixed of int         // exactly n cells
    | Min   of int         // at least n cells; uses all it can get
    | Max   of int         // at most n cells; uses all up to cap
    | Fill  of float       // fractional share of remaining space (default weight 1.0)

/// A widget is a pure render function — no type parameter complexity needed.
type Widget = Canvas -> Rect -> unit

module Layout =

    // ── low-level splitter ───────────────────────────────────────────────────

    /// Distribute `total` cells across slots described by `lengths`.
    /// Returns an array of allocated sizes (same length as `lengths`).
    let private distribute (total: int) (lengths: Length list) : int[] =
        let n = List.length lengths
        let sizes = Array.zeroCreate n
        let mutable remaining = total

        // Pass 1: satisfy Fixed / Min / Max minimums
        for i = 0 to n - 1 do
            match lengths.[i] with
            | Fixed v ->
                let v = max 0 v
                sizes.[i] <- v
                remaining <- remaining - v
            | Min v ->
                let v = max 0 v
                sizes.[i] <- v          // will grow later
                remaining <- remaining - v
            | Max _ | Fill _ ->
                ()                      // deferred

        // Pass 2: distribute remaining among Fill / Max / Min slots
        let fillSlots =
            lengths
            |> List.mapi (fun i l -> (i, l))
            |> List.choose (fun (i, l) ->
                match l with
                | Fill w -> Some (i, w)
                | Max v  -> Some (i, float v)  // Max: capped Fill(v)
                | Min _  -> Some (i, 1.0)       // Min can grow freely
                | Fixed _-> None)

        if fillSlots <> [] && remaining > 0 then
            let totalWeight = fillSlots |> List.sumBy snd
            let mutable leftover = remaining
            let last = List.last fillSlots |> fst
            for (i, w) in fillSlots do
                let share =
                    if i = last then leftover
                    else int (float remaining * w / totalWeight)
                let alloc =
                    match lengths.[i] with
                    | Max cap -> min cap share
                    | _       -> share
                sizes.[i] <- sizes.[i] + alloc
                leftover <- leftover - alloc
        sizes

    /// Split `rect` horizontally (left→right) into sub-rects.
    let horizontal (spacing: int) (lengths: Length list) (rect: Rect) : Rect list =
        let n = List.length lengths
        if n = 0 then []
        else
            let totalSpacing = spacing * (n - 1)
            let available = max 0 (rect.W - totalSpacing)
            let sizes = distribute available lengths
            let mutable x = rect.X
            [ for i = 0 to n - 1 do
                let r = { X = x; Y = rect.Y; W = max 0 sizes.[i]; H = rect.H }
                yield r
                x <- x + sizes.[i] + spacing ]

    /// Split `rect` vertically (top→bottom) into sub-rects.
    let vertical (spacing: int) (lengths: Length list) (rect: Rect) : Rect list =
        let n = List.length lengths
        if n = 0 then []
        else
            let totalSpacing = spacing * (n - 1)
            let available = max 0 (rect.H - totalSpacing)
            let sizes = distribute available lengths
            let mutable y = rect.Y
            [ for i = 0 to n - 1 do
                let r = { X = rect.X; Y = y; W = rect.W; H = max 0 sizes.[i] }
                yield r
                y <- y + sizes.[i] + spacing ]

    // ── high-level combinators ────────────────────────────────────────────────

    /// A widget limited to the rectangle it is given: one that draws more than fits (a long text, a narrow slot) is cut at the edge and does not spill over its neighbour.
    let clipped (w: Widget) : Widget =
        fun canvas rect -> canvas.Clipped(rect, fun c -> w c rect)

    /// Pad a widget with whitespace on all four sides.
    let pad (p: Padding) (inner: Widget) : Widget =
        fun canvas rect ->
            inner canvas (Rect.inset p rect)

    /// Pad uniformly on all sides.
    let padAll (n: int) (inner: Widget) : Widget =
        pad (Padding.all n) inner

    /// Centre a sub-widget of fixed size within a rect.
    let center (w: int) (h: int) (inner: Widget) : Widget =
        fun canvas rect ->
            let x = rect.X + max 0 (rect.W - w) / 2
            let y = rect.Y + max 0 (rect.H - h) / 2
            inner canvas { X = x; Y = y; W = min w rect.W; H = min h rect.H }

    /// Horizontally stack widgets with fixed lengths and optional gap.
    let hStack (spacing: int) (items: (Widget * Length) list) : Widget =
        fun canvas rect ->
            let lengths = items |> List.map snd
            let rects   = horizontal spacing lengths rect
            List.iter2 (fun (w, _) r -> clipped w canvas r) items rects

    /// Vertically stack widgets with fixed lengths and optional gap.
    let vStack (spacing: int) (items: (Widget * Length) list) : Widget =
        fun canvas rect ->
            let lengths = items |> List.map snd
            let rects   = vertical spacing lengths rect
            List.iter2 (fun (w, _) r -> clipped w canvas r) items rects

    /// Layer multiple widgets in the same rect (later renders on top / higher Z).
    let overlay (layers: Widget list) : Widget =
        fun canvas rect ->
            for w in layers do w canvas rect

    /// A widget that draws nothing.
    let empty : Widget = fun _ _ -> ()

    /// Fill a rect with a single styled character (e.g. blank background).
    let fill (ch: char) (style: Style) : Widget =
        fun canvas rect ->
            canvas.Fill(rect, Cell.styled ch style)

    // ── grid helper ──────────────────────────────────────────────────────────

    /// Arrange widgets in a grid.  `cells` is indexed [row][col].
    let grid (rowLengths: Length list) (colLengths: Length list)
             (rowGap: int) (colGap: int)
             (cells: Widget list list) : Widget =
        fun canvas rect ->
            let rowRects = vertical   rowGap rowLengths rect
            let colRects = horizontal colGap colLengths rect
            cells |> List.iteri (fun ri row ->
                if ri < List.length rowRects then
                    let rowRect = rowRects.[ri]
                    row |> List.iteri (fun ci w ->
                        if ci < List.length colRects then
                            let colRect = colRects.[ci]
                            let cellRect = { X = colRect.X; Y = rowRect.Y
                                             W = colRect.W; H = rowRect.H }
                            clipped w canvas cellRect))
