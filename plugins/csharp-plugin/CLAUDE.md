# C# Extism Plugin

WASM target built with .NET 8 SDK + Roslyn 4.12.0 override (`Microsoft.Net.Compilers.Toolset`).

## Build

Requires the .NET 8 SDK (not 9/10 — the WASI bundler is tied to .NET 8's runtime pack):

```
%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe build -c Release
```

Output: `bin/Release/net8.0/wasi-wasm/AppBundle/CsharpPlugin.wasm` (~25MB)

## Architecture

### Three-state Undefinable patch semantics

The `[Patch]` source generator (`csharp-plugin-generator`) creates patch records from domain types. Each POCO property becomes `Undefinable<T>?` with a `field` init interceptor:

- `null` assignment → intercepted to `Undefinable.Null` → serialized as JSON `null`
- Not mentioned → stays `null` (C# default) → omitted from JSON (`WhenWritingNull`)
- Value assignment → implicit cast to `Undefinable<T>` → serialized as the value

### Parallel source generator constraint

Two source generators run in parallel:
1. `PatchRecordGenerator` — emits patch record properties with `field` init interceptors
2. `System.Text.Json` source generator — emits JSON serialization code

The JSON SG can't see properties emitted by the Patch SG. Fix: **C# 13 partial properties**.
- `Domain.cs` declares `public partial Undefinable<T>? Prop { get; init; }` (visible to JSON SG)
- Generator emits `public partial Undefinable<T>? Prop { get; init { field = value ?? Undefinable.Null; } }` (provides init interceptor)

This requires C# 13 (`field` keyword + `partial` properties), provided by `Microsoft.Net.Compilers.Toolset` 4.12.0.

### File roles

| File | Role |
|------|------|
| `Domain.cs` | Input DTOs, patch forward declarations (with partial property signatures), PluginResult |
| `ContactHandler.cs` | **User code** — handler logic, uses natural `null` for explicit JSON null |
| `Program.cs` | Framework (RunContactHandler) + Extism exports (process_contact, http_get) |
| `PluginJsonContext.cs` | JSON source generation config (camelCase, WhenWritingNull, UndefinableConverterFactory) |

### Exports

- `process_contact` — takes Contact JSON, returns PluginResult JSON with patch semantics
- `http_get` — takes URL string, makes GET request, returns response body
