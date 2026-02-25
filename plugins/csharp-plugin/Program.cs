#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Extism;

namespace CsharpPlugin;

// ============================================================
// Framework
// ============================================================

static class Framework
{
    public static int RunContactHandler(Func<ContactDto, PluginResult> handler)
    {
        var contact = Pdk.GetInputJson(PluginJsonContext.Default.ContactDto);
        if (contact is null)
        {
            Pdk.SetError("Failed to parse contact JSON");
            return 1;
        }
        var result = handler(contact);
        Pdk.SetOutputJson(result, PluginJsonContext.Default.PluginResult);
        return 0;
    }
}

// ============================================================
// Extism export - framework boilerplate
// ============================================================

public static class Plugin
{
    public static void Main() { }

    [UnmanagedCallersOnly(EntryPoint = "process_contact")]
    public static int ExtismProcessContact() => Framework.RunContactHandler(ContactHandler.ProcessContact);

    [UnmanagedCallersOnly(EntryPoint = "http_get")]
    public static int ExtismHttpGet()
    {
        try
        {
            var url = Pdk.GetInputString();
            var req = new HttpRequest(url) { Method = HttpMethod.GET };
            var resp = Pdk.SendRequest(req);
            Pdk.SetOutput(resp.Body);
            return 0;
        }
        catch (Exception ex)
        {
            Pdk.SetError($"HTTP request failed: {ex.Message}");
            return 1;
        }
    }
}
