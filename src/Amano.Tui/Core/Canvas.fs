namespace Amano.Tui

// ─────────────────────────────────────────────────────────────────────────────
// Canvas  —  mutable 2-D cell framebuffer
// ─────────────────────────────────────────────────────────────────────────────
//
// Canvas uses a Dictionary keyed on struct(col * row) so it is sparse —
// only cells that have been written take any memory.  Writing a cell with a
// lower Z-index than one already present is a no-op; equal Z overwrites.
//
// Coordinate convention:  X = column (left→right), Y = row (top→down), 0-based.
//
// ─────────────────────────────────────────────────────────────────────────────

open System.Collections.Generic

/// Mutable 2-D framebuffer of styled terminal cells.
type Canvas() =
    let cells = Dictionary<struct(int * int), Cell>()
    let mutable maxX = -1
    let mutable maxY = -1
    let mutable clip : Rect voption = ValueNone

    // ──────────────────────────────────────────────── core read / write ───

    /// Write a cell at (x, y).  Higher Z-index wins; equal Z overwrites.
    member _.Set(x: int, y: int, cell: Cell) =
        if x >= 0 && y >= 0 && (match clip with ValueNone -> true | ValueSome r -> Rect.contains (Point.make x y) r) then
            let key = struct(x, y)
            match cells.TryGetValue(key) with
            | true, existing when cell.Z < existing.Z -> ()
            | _ ->
                cells[key] <- cell
                if x > maxX then maxX <- x
                if y > maxY then maxY <- y

    /// Run `draw` with every write limited to `rect` (and to the clip that is set already): what a widget is given is all it may touch.
    member self.Clipped(rect: Rect, draw: Canvas -> unit) : unit =
        let saved = clip
        clip <- ValueSome (match saved with ValueNone -> rect | ValueSome outer -> Rect.clamp outer rect)
        try draw self
        finally clip <- saved

    /// Read the cell at (x, y); returns Cell.empty if not set.
    member _.Get(x: int, y: int) =
        match cells.TryGetValue(struct(x, y)) with
        | true, c -> c
        | _       -> Cell.empty

    /// True if any cell has been written at (x, y).
    member _.HasCell(x: int, y: int) = cells.ContainsKey(struct(x, y))

    /// Width of bounding box (0 if nothing written).
    member _.Width  = if maxX < 0 then 0 else maxX + 1

    /// Height of bounding box (0 if nothing written).
    member _.Height = if maxY < 0 then 0 else maxY + 1

    /// All written cells: sequence of (x, y, cell).
    member _.AllCells() =
        cells |> Seq.map (fun kv ->
            let struct(x, y) = kv.Key in (x, y, kv.Value))

    /// Erase everything from the canvas.
    member _.Clear() =
        cells.Clear()
        maxX <- -1
        maxY <- -1

    // ──────────────────────────────────────────────── bulk writes ─────────

    /// Fill a rectangular region with a single cell value.
    member self.Fill(rect: Rect, cell: Cell) =
        for row = rect.Y to Rect.bottom rect - 1 do
            for col = rect.X to Rect.right rect - 1 do
                self.Set(col, row, cell)

    /// Erase (fill with Cell.empty / space) a rectangular region.
    member self.Erase(rect: Rect) =
        self.Fill(rect, Cell.empty)

    // ──────────────────────────────────────────────── string writes ───────

    /// Write a string left-to-right starting at (x, y) with given style and z.
    member self.PutStr(x: int, y: int, s: string, style: Style, z: int) =
        let mutable col = x
        for ch in s do
            self.Set(col, y, Cell.make ch style z)
            col <- col + 1

    /// Write a string with default style and z = 0.
    member self.Put(x: int, y: int, s: string) =
        self.PutStr(x, y, s, Style.defaults, 0)

    /// Write a string centred within a horizontal span [x, x+w).
    member self.PutCentered(x: int, y: int, w: int, s: string, style: Style, z: int) =
        let len = s.Length
        if len <= w then
            let pad = (w - len) / 2
            self.PutStr(x + pad, y, s, style, z)
        else
            self.PutStr(x, y, s.[..w - 1], style, z)

    /// Write a string aligned within [x, x+w) with Left | Center | Right.
    member self.PutAligned(x: int, y: int, w: int, s: string, align: HAlign, style: Style, z: int) =
        match align with
        | Left   -> self.PutStr(x, y, s.[..min s.Length w - 1], style, z)
        | Center -> self.PutCentered(x, y, w, s, style, z)
        | Right  ->
            let len = min s.Length w
            self.PutStr(x + w - len, y, s.[s.Length - len..], style, z)

    // ──────────────────────────────────────────────── composite ──────────

    /// Draw a single horizontal line of char `ch` across x1..x2 (inclusive) at row y.
    member self.HLine(x1: int, x2: int, y: int, ch: char, style: Style, z: int) =
        for col = x1 to x2 do
            self.Set(col, y, Cell.make ch style z)

    /// Draw a single vertical line of char `ch` at column x, rows y1..y2 (inclusive).
    member self.VLine(x: int, y1: int, y2: int, ch: char, style: Style, z: int) =
        for row = y1 to y2 do
            self.Set(x, row, Cell.make ch style z)

    // ──────────────────────────────────────────────── snapshot ───────────

    /// Take an immutable snapshot of the canvas as a 2-D array [row, col].
    member self.Snapshot(w: int, h: int) : Cell[,] =
        let snap = Array2D.create h w Cell.empty
        for (x, y, cell) in self.AllCells() do
            if x < w && y < h then
                snap.[y, x] <- cell
        snap

    member self.Snapshot() = self.Snapshot(self.Width, self.Height)

    // ──────────────────────────────────────────────── blit ───────────────

    /// Copy all cells from `src` canvas onto this canvas with an (ox, oy) offset
    /// and an additional Z-index bump.
    member self.Blit(src: Canvas, ox: int, oy: int, zBump: int) =
        for (x, y, cell) in src.AllCells() do
            self.Set(x + ox, y + oy, { cell with Z = cell.Z + zBump })

    member self.Blit(src: Canvas, ox: int, oy: int) = self.Blit(src, ox, oy, 0)
