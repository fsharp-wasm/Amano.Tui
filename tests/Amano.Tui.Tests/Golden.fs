/// Golden files: the bytes a frame must have on EVERY operating system.  A test compares the output with the file; `AMANO_UPDATE_GOLDEN=1` writes the file instead
/// (then read the diff: a golden file that was only regenerated proves nothing).
module Golden

open System
open System.IO
open Expecto

let private dir = Path.Combine(__SOURCE_DIRECTORY__, "..", "golden")

let private escapes (s: string) = s.Replace("\x1b", "␛")

/// `actual` against `tests/golden/<name>`; the file is UTF-8 without a byte order mark, lines end with LF (`.gitattributes` leaves it alone).
let check (name: string) (actual: string) =
    let path = Path.Combine(dir, name)
    if Environment.GetEnvironmentVariable "AMANO_UPDATE_GOLDEN" = "1" then
        File.WriteAllBytes(path, Text.UTF8Encoding(false).GetBytes actual)
    else
        let expected = File.ReadAllBytes path |> Text.Encoding.UTF8.GetString
        Expect.equal (escapes actual) (escapes expected) $"{name}: the frame differs from the golden file"
