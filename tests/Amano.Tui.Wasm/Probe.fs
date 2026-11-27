/// What the two runtimes have to agree on.  The functions of the last file of a compiled module are its exports; under .NET Main.fs prints them.
module Probe

open Amano.Tui

let private checksum (s: string) : int =
    let mutable h = 17
    for c in s do h <- (h * 31 + int c) &&& 0x7FFFFFFF
    h

/// The rows of the dashboard frame, and a checksum of its plain text and of its text with colour.
let rows () : int = (Dashboard.Frame.build ()).Height
let plainSum () : int = checksum (Renderer.toPlainString (Dashboard.Frame.build ()))
let ansiSum () : int = checksum (Renderer.toAnsiString (Dashboard.Frame.build ()))
