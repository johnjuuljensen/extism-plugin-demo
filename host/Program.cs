using System.Text.Json;
using System.Text.Json.Serialization;
using Extism.Sdk;

var pluginsDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "plugins"));

var plugins = new (string Language, string WasmPath)[]
{
    ("C#", Path.Combine(pluginsDir, "csharp-plugin", "bin", "Release", "net8.0", "wasi-wasm", "AppBundle", "CsharpPlugin.wasm")),
    ("MoonBit", Path.Combine(pluginsDir, "moonbit_plugin", "target", "wasm", "release", "build", "main", "main.wasm")),
    ("TypeScript", Path.Combine(pluginsDir, "ts-plugin", "dist", "plugin.wasm")),
    ("F#", Path.Combine(pluginsDir, "fsharp-plugin", "bin", "Release", "net8.0", "wasi-wasm", "AppBundle", "FSharpPlugin.wasm")),
};

var contact = new Contact
{
    Name = new ContactName { First = "Anders", Middle = null, Last = "Jensen", Company = "Acme A/S" },
    Address = new Address { Street = "Vestergade 12", City = "København", Zipcode = "1456", Country = "DK" },
    Email = "anders@example.dk",
    PhoneNumbers = ["+45 12 34 56 78", "+45 87 65 43 21"],
};

var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
var contactJson = JsonSerializer.Serialize(contact, jsonOptions);

Console.WriteLine("=== Extism Plugin Test ===");
Console.WriteLine();
Console.WriteLine($"Input JSON:");
Console.WriteLine($"  {contactJson}");
Console.WriteLine();

var httpTestUrl = "https://jsonplaceholder.typicode.com/todos/1";

foreach (var (language, wasmPath) in plugins)
{
    Console.WriteLine($"--- {language} Plugin ---");

    if (!File.Exists(wasmPath))
    {
        Console.WriteLine($"  WASM not found: {wasmPath}");
        Console.WriteLine();
        continue;
    }

    var fileInfo = new FileInfo(wasmPath);
    Console.WriteLine($"  WASM size: {fileInfo.Length:N0} bytes");

    try
    {
        var manifest = new Manifest(new PathWasmSource(wasmPath))
        {
            AllowedHosts = ["jsonplaceholder.typicode.com"],
        };
        using var plugin = new Plugin(manifest, [], withWasi: true);

        // process_contact
        var result = plugin.Call("process_contact", contactJson);
        Console.WriteLine($"  process_contact result:");

        var parsed = JsonSerializer.Deserialize<JsonElement>(result);
        var pretty = JsonSerializer.Serialize(parsed, new JsonSerializerOptions { WriteIndented = true });
        foreach (var line in pretty.Split('\n'))
            Console.WriteLine($"    {line.TrimEnd()}");

        // http_get
        Console.WriteLine();
        Console.WriteLine($"  http_get ({httpTestUrl}):");
        var httpResult = plugin.Call("http_get", httpTestUrl);
        var httpParsed = JsonSerializer.Deserialize<JsonElement>(httpResult);
        var httpPretty = JsonSerializer.Serialize(httpParsed, new JsonSerializerOptions { WriteIndented = true });
        foreach (var line in httpPretty.Split('\n'))
            Console.WriteLine($"    {line.TrimEnd()}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  ERROR: {ex.Message}");
    }

    Console.WriteLine();
}

record ContactName
{
    public string? First { get; init; }
    public string? Middle { get; init; }
    public string? Last { get; init; }
    public string? Company { get; init; }
}

record Address
{
    public string? Street { get; init; }
    public string? City { get; init; }
    public string? Zipcode { get; init; }
    public string? Country { get; init; }
}

record Contact
{
    public required ContactName Name { get; init; }
    public required Address Address { get; init; }
    public string? Email { get; init; }
    public required string[] PhoneNumbers { get; init; }
}
