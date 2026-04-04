namespace Amano.Tui

// ─────────────────────────────────────────────────────────────────────────────
// SelectList  —  scrollable selectable list
// ─────────────────────────────────────────────────────────────────────────────

type ListItem = {
    Text     : string
    Tag      : obj option   // arbitrary user data
}

module ListItem =
    let make text       = { Text = text; Tag = None }
    let tagged text tag = { Text = text; Tag = Some tag }

type SelectList = {
    Items       : ListItem list
    Selected    : int            // index
    Offset      : int            // scroll offset
    ItemStyle   : Style
    SelectedSt  : Style
    Marker      : string         // prefix before selected item
}

module SelectList =
    let defaults items = {
        Items      = items
        Selected   = 0
        Offset     = 0
        ItemStyle  = Style.defaults
        SelectedSt = { Style.defaults with Bg = Color.Blue; Fg = Color.White }
        Marker     = "▶ "
    }

    let withSelected i l = { l with Selected = i }
    let withOffset   o l = { l with Offset   = o }
    let withStyle    s l = { l with ItemStyle = s }
    let withSelStyle s l = { l with SelectedSt = s }

    /// Scroll so that Selected is visible.
    let ensureVisible (l: SelectList) (visibleH: int) =
        let off =
            if l.Selected < l.Offset then l.Selected
            elif l.Selected >= l.Offset + visibleH then l.Selected - visibleH + 1
            else l.Offset
        { l with Offset = off }

    let render (l: SelectList) : Widget =
        fun canvas rect ->
            let ll = ensureVisible l rect.H
            let items = ll.Items |> List.toArray
            for row = 0 to rect.H - 1 do
                let idx = ll.Offset + row
                if idx < items.Length then
                    let item = items.[idx]
                    let isSel = idx = ll.Selected
                    let st = if isSel then ll.SelectedSt else ll.ItemStyle
                    let prefix = if isSel then ll.Marker else String.replicate ll.Marker.Length " "
                    let text = prefix + item.Text
                    canvas.PutAligned(rect.X, rect.Y + row, rect.W, text, Left, st, 0)

    let widget = render

// ─────────────────────────────────────────────────────────────────────────────
// Tabs  —  horizontal tab bar
// ─────────────────────────────────────────────────────────────────────────────

type Tabs = {
    Titles    : string list
    Selected  : int
    TabStyle  : Style
    SelStyle  : Style
    DivChar   : char
    DivStyle  : Style
}

module Tabs =
    let defaults titles = {
        Titles   = titles
        Selected = 0
        TabStyle = Style.defaults
        SelStyle = { Style.defaults with Fg = Color.Yellow }
        DivChar  = '│'
        DivStyle = Style.defaults
    }

    let withSelected i t = { t with Selected = i }
    let withTabStyle s t = { t with TabStyle = s }
    let withSelStyle s t = { t with SelStyle = s }

    let render (tabs: Tabs) : Widget =
        fun canvas rect ->
            let mutable x = rect.X
            let y = rect.Y
            tabs.Titles |> List.iteri (fun i title ->
                let isSel = i = tabs.Selected
                let st    = if isSel then tabs.SelStyle else tabs.TabStyle
                let text  = $" {title} "
                canvas.PutStr(x, y, text, st, 0)
                x <- x + text.Length
                if i < tabs.Titles.Length - 1 && x < rect.X + rect.W then
                    canvas.Set(x, y, Cell.make tabs.DivChar tabs.DivStyle 0)
                    x <- x + 1)

    let widget = render
