# TypeScript Extism Plugin

## Build

```
npm install
npm run build
```

This runs esbuild (TS → JS) then extism-js (JS → WASM via QuickJS embedding).

Output: `dist/plugin.wasm` (~2.1MB)

### Prerequisites

- `extism-js` CLI (v1.3.0) — compiles JS to WASM with embedded QuickJS runtime
- `wasm-merge` from binaryen — used by extism-js for WASM linking

## Architecture

### Three-state Undefinable patch semantics

TypeScript/JavaScript natively has the exact semantics needed:
- `undefined` (property omitted) → key absent from `JSON.stringify` output
- `null` → explicit JSON `null`
- value → JSON value

No separate patch DTOs needed. A `DeepPartial<T>` utility type makes all properties optional and nullable recursively, applied as `DeepPartial<Contact>`:
```typescript
type DeepPartial<T> = {
    [P in keyof T]?: T[P] extends any[]
        ? T[P] | null              // arrays: keep element type, add null
        : T[P] extends object
            ? DeepPartial<T[P]> | null  // objects: recurse, add null
            : T[P] | null;             // primitives: add null
};
// undefined=omit, null=null, "val"=value
```

### extism-js requirements

- Functions must be exported via `module.exports = { process_contact, http_get }`
  Without this, QuickJS aborts with exit code 134
- The `.d.ts` file must declare a `"main"` module with the exported functions
- Host globals `Host.inputString()`, `Host.outputString()`, `Http.request()` are provided by the QuickJS runtime — not imported

### File structure

| File | Role |
|------|------|
| `src/index.ts` | All-in-one: types, **user handler**, framework, exports |
| `src/index.d.ts` | WASM export declarations (`declare module "main"`) |
| `esbuild.js` | esbuild config (TS → JS transpilation, no bundling needed) |

### Exports

- `process_contact` — takes Contact JSON, returns PluginResult JSON with patch semantics
- `http_get` — takes URL string, makes GET request via `Http.request()`, returns response body

### HTTP

Uses the low-level `Http.request({ url, method: "GET", headers: {} })` API.
