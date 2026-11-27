open System
open System.Runtime.InteropServices
open Amano.Tui
open Dashboard

/// Colour where it can be seen: not when the output goes to a file or a pipe, not with NO_COLOR (https://no-color.org), not on a dumb terminal.
let useColor =
    not Console.IsOutputRedirected
    && String.IsNullOrEmpty(Environment.GetEnvironmentVariable "NO_COLOR")
    && Environment.GetEnvironmentVariable "TERM" <> "dumb"

/// What this environment says about its terminal: the facts the cross-platform pipeline records on every operating system.
let probe () =
    let env name = match Environment.GetEnvironmentVariable name with null -> "(not set)" | v -> v
    let size () = try $"{Console.WindowWidth}x{Console.WindowHeight}" with e -> $"({e.GetType().Name})"
    printfn "os:                 %s" RuntimeInformation.OSDescription
    printfn "runtime:            %s" RuntimeInformation.FrameworkDescription
    printfn "TERM:               %s" (env "TERM")
    printfn "COLORTERM:          %s" (env "COLORTERM")
    printfn "NO_COLOR:           %s" (env "NO_COLOR")
    printfn "output redirected:  %b" Console.IsOutputRedirected
    printfn "input redirected:   %b" Console.IsInputRedirected
    printfn "output encoding:    %s" Console.OutputEncoding.WebName
    printfn "window size:        %s" (size ())
    printfn "colour used:        %b" useColor
    printfn ""

[<EntryPoint>]
let main argv =
    if Array.contains "--probe" argv then probe ()
    Renderer.print (useColor && not (Array.contains "--plain" argv)) (Frame.build ())
    0
