module Main

[<EntryPoint>]
let main _ =
    printfn "rows=%d plainSum=%d ansiSum=%d" (Probe.rows ()) (Probe.plainSum ()) (Probe.ansiSum ())
    0
