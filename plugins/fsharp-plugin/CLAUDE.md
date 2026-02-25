# F# Extism Plugin

WASM target built with .NET 8 SDK.

## Build

Requires the .NET 8 SDK (the WASI bundler is tied to .NET 8's runtime pack):

```
%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe build -c Release
```

Output: `bin/Release/net8.0/wasi-wasm/AppBundle/FSharpPlugin.wasm` (~29MB)

## Architecture

### Three-state Undefinable patch semantics

F# discriminated union:
```fsharp
type Undefinable<'T> = Undefined | Null | Value of 'T
```

- `Undefined` → key omitted from JSON output
- `Null` → explicit JSON `null`
- `Value of v` → JSON value

### JSON strategy (AOT-safe, no reflection)

- **Input:** `JsonDocument.Parse()` with helper functions → F# records. Manual field extraction, no System.Text.Json source generators or attributes.
- **Output:** `Utf8JsonWriter` that walks the PluginResult, skips `Undefined` fields, writes `null` for `Null`, writes value for `Value of v`.

F# has no source generators (no partial classes), so everything is explicit.

### File order (matters in F#)

Files are compiled in order; later files can reference earlier ones. `Program.fs` must be last (`[<EntryPoint>]` requirement).

| File | Role |
|------|------|
| `Properties/AssemblyInfo.fs` | WASI platform attribute |
| `Domain.fs` | `Undefinable<'T>` DU, input DTOs, patch output records, PluginResult |
| `Framework.fs` | JSON parsing (JsonDocument), JSON writing (Utf8JsonWriter), runContactHandler |
| `Handler.fs` | **User code** — processContact function |
| `Program.fs` | `[<UnmanagedCallersOnly>]` exports (process_contact, http_get) + `[<EntryPoint>]` main |

### Exports

- `process_contact` — takes Contact JSON, returns PluginResult JSON with patch semantics
- `http_get` — takes URL string, makes GET request via `Pdk.SendRequest`, returns response body

### Notes

- `#nowarn "0009"` and `#nowarn "0202"` suppress warnings for `[<UnmanagedCallersOnly>]` (not natively supported by F# compiler but works at the WASM level)
- `[<EntryPoint>]` must be the last declaration in the last file
