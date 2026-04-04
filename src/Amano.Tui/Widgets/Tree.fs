namespace Amano.Tui

// ─────────────────────────────────────────────────────────────────────────────
// Tree  —  collapsible tree view widget
// ─────────────────────────────────────────────────────────────────────────────

type TreeNode<'T> = {
    Label    : string
    Data     : 'T
    Children : TreeNode<'T> list
    Expanded : bool
}

module TreeNode =
    let leaf label data =
        { Label = label; Data = data; Children = []; Expanded = true }

    let branch label data children =
        { Label = label; Data = data; Children = children; Expanded = true }

    let collapse n = { n with Expanded = false }
    let expand   n = { n with Expanded = true  }

    let rec map f (n: TreeNode<'a>) : TreeNode<'b> =
        { Label    = n.Label
          Data     = f n.Data
          Children = n.Children |> List.map (map f)
          Expanded = n.Expanded }

type TreeWidget<'T> = {
    Roots        : TreeNode<'T> list
    Selected     : int                  // flat visible-row index
    Offset       : int
    Connector    : string               // e.g. "├─ " or "│  "
    LastConn     : string               // e.g. "└─ "
    ContinueConn : string               // e.g. "│  "
    SpaceConn    : string               // e.g. "   "
    ItemStyle    : Style
    SelectedSt   : Style
    ExpMark      : string               // expanded marker
    ColMark      : string               // collapsed marker
}

module TreeWidget =

    let defaults roots = {
        Roots        = roots
        Selected     = 0
        Offset       = 0
        Connector    = "├─ "
        LastConn     = "└─ "
        ContinueConn = "│  "
        SpaceConn    = "   "
        ItemStyle    = Style.defaults
        SelectedSt   = { Style.defaults with Bg = Color.Blue; Fg = Color.White }
        ExpMark      = "▾ "
        ColMark      = "▸ "
    }

    // ── flatten tree to visible rows ─────────────────────────────────────────

    type private VisRow<'T> = {
        Label    : string
        Depth    : int
        Prefix   : string
        IsLast   : bool
        NodeData : 'T
        HasKids  : bool
        Expanded : bool
    }

    let private flatten (t: TreeWidget<'T>) : VisRow<'T> list =
        let rec go (prefix: string) (isLast: bool) (node: TreeNode<'T>) =
            let self = {
                Label    = node.Label
                Depth    = prefix.Length / 3
                Prefix   = prefix
                IsLast   = isLast
                NodeData = node.Data
                HasKids  = node.Children <> []
                Expanded = node.Expanded
            }
            if node.Expanded && node.Children <> [] then
                let kids : TreeNode<'T> list = node.Children
                let n    = kids.Length
                let childRows =
                    kids |> List.mapi (fun i child ->
                        let last = i = n - 1
                        let cont = if isLast then t.SpaceConn else t.ContinueConn
                        go (prefix + cont) last child)
                    |> List.concat
                self :: childRows
            else
                [self]
        t.Roots
        |> List.mapi (fun i root ->
            let isLast = i = List.length t.Roots - 1
            go "" isLast root)
        |> List.concat

    // ── render ────────────────────────────────────────────────────────────────

    let render (t: TreeWidget<'T>) : Widget =
        fun canvas rect ->
            let rows   = flatten t
            let total  = List.length rows
            let offset = min t.Offset (max 0 (total - 1))
            for rowIdx = 0 to rect.H - 1 do
                let flatIdx = offset + rowIdx
                if flatIdx < total then
                    let vr  = rows.[flatIdx]
                    let sel = flatIdx = t.Selected
                    let st  = if sel then t.SelectedSt else t.ItemStyle
                    let conn =
                        if vr.Prefix = "" then ""
                        elif vr.IsLast then t.LastConn
                        else t.Connector
                    let marker =
                        if vr.HasKids then
                            if vr.Expanded then t.ExpMark else t.ColMark
                        else "  "
                    let text = vr.Prefix + conn + marker + vr.Label
                    canvas.PutAligned(rect.X, rect.Y + rowIdx, rect.W, text, Left, st, 0)

    let widget = render
