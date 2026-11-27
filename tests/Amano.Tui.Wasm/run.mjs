// node run.mjs <module.wasm>: the numbers of Probe.fs as the compiled module computes them, in the line that Main.fs prints under .NET.
import { readFileSync } from "node:fs";

const { instance } = await WebAssembly.instantiate(readFileSync(process.argv[2]), {});
const e = instance.exports;
console.log(`rows=${e.rows()} plainSum=${e.plainSum()} ansiSum=${e.ansiSum()}`);
