# Extism Plugin Test

Testing [Extism](https://extism.org/) with C# as host and plugins in C# and MoonBit.
Follow-up to the [wasmtest](../wasmtest) Spin project.

## Results

```
=== Extism Plugin Test ===

--- C# Plugin ---
  WASM size: 25,268,870 bytes
  Load time: 1499 ms
  Call time: 44 ms
  Output:    Hej fra C# WebAssembly med Extism, Verden!

--- MoonBit Plugin ---
  WASM size: 20,473 bytes
  Load time: 21 ms
  Call time: 0 ms
  Output:    Hej fra MoonBit WebAssembly med Extism, Verden!
```

| Plugin | WASM Size | Load Time | Call Time |
|--------|-----------|-----------|-----------|
| C# | 25 MB | ~1500 ms | ~44 ms |
| MoonBit | 20 KB | ~21 ms | <1 ms |

MoonBit produces a **1200x smaller** WASM and loads **70x faster**.

## Spin vs Extism: MoonBit Comparison

The MoonBit plugin for Spin (in wasmtest) required:
- Full WIT definitions with WASI HTTP deps (~10 .wit files)
- wit-bindgen generated code (~20 files across interface/, gen/, world/)
- Raw WASI HTTP streaming APIs (IncomingRequest, ResponseOutparam, OutgoingBody, etc.)
- Multi-step build: `moon build && wasm-tools component embed && wasm-tools component new`
- ~50+ lines of application code dealing with HTTP plumbing

The MoonBit plugin for Extism requires:
- 5 lines of application code
- `moon build --target wasm`
- No WIT files, no generated code, no wasm-tools

```moonbit
pub fn greet() -> Int {
  let name = @host.input_string()
  let greeting = "Hej fra MoonBit WebAssembly med Extism, \{name}!"
  @host.output_string(greeting)
  0
}
```

## Architecture Notes

- **Extism does NOT support the Component Model** - it uses its own ABI (`extism:host/env` imports).
  This is by design: Extism targets multiple WASM runtimes (Wasmtime, Wazero, V8, browser),
  while the Component Model is currently Wasmtime-only.
- WASI Preview 1 is supported for basic I/O.
- Grain is not supported (no Extism PDK exists).

## Prerequisites

- .NET 10 SDK (for the host)
- .NET 8 SDK with `wasi-experimental` workload (for the C# plugin - Extism PDK is pinned to .NET 8)
- MoonBit toolchain (`moon`)

## Build

### C# Plugin
```bash
# Requires .NET 8 SDK (global.json pins it)
cd plugins/csharp-plugin
dotnet build -c Release
# Output: bin/Release/net8.0/wasi-wasm/AppBundle/CsharpPlugin.wasm
```

### MoonBit Plugin
```bash
cd plugins/moonbit_plugin
moon build --target wasm
# Output: target/wasm/release/build/main/main.wasm
```

### Run Host
```bash
cd host
dotnet run
```

## Project Structure

```
extismtest/
  host/                              # C# host (Extism.Sdk)
    Program.cs
    Host.csproj
  plugins/
    csharp-plugin/                   # C# plugin (Extism.Pdk, .NET 8)
      Program.cs
      CsharpPlugin.csproj
      global.json
    moonbit_plugin/                  # MoonBit plugin (extism/moonbit-pdk)
      main/
        main.mbt                     # 5 lines of plugin code
        moon.pkg.json
      moon.mod.json
```
