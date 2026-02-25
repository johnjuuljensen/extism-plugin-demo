#nowarn "0009"
#nowarn "0202"

namespace FSharpPlugin

open System.Runtime.InteropServices

// ============================================================
// Extism exports - framework boilerplate
// ============================================================

module Plugin =

    [<UnmanagedCallersOnly(EntryPoint = "process_contact")>]
    let processContact () : int =
        Framework.runContactHandler ContactHandler.processContact

    [<UnmanagedCallersOnly(EntryPoint = "http_get")>]
    let httpGet () : int =
        try
            let url = Extism.Pdk.GetInputString()
            let req = Extism.HttpRequest(url, Method = Extism.HttpMethod.GET)
            let resp = Extism.Pdk.SendRequest(req)
            Extism.Pdk.SetOutput(resp.Body)
            0
        with ex ->
            Extism.Pdk.SetError(sprintf "HTTP request failed: %s" ex.Message)
            1

    [<EntryPoint>]
    let main _ = 0
