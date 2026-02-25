#nullable enable
using System.Collections.Generic;

namespace CsharpPlugin;

// ============================================================
// Domain types - [Patch] auto-generates {Name}Patch records
// ============================================================

[Patch]
record NameDto
{
    public string? First { get; init; }
    public string? Middle { get; init; }
    public string? Last { get; init; }
    public string? Company { get; init; }
}

[Patch]
record AddressDto
{
    public string? Street { get; init; }
    public string? City { get; init; }
    public string? Zipcode { get; init; }
    public string? Country { get; init; }
}

[Patch]
record ContactDto
{
    public NameDto? Name { get; init; }
    public AddressDto? Address { get; init; }
    public string? Email { get; init; }
    public string[]? PhoneNumbers { get; init; }
}

// Forward declarations with properties - the JSON source generator needs to see
// these at compile time (source generators run in parallel). The [Patch] generator
// adds the init interceptor (field = value ?? Undefinable.Null) to each property.
partial record NameDtoPatch
{
    public partial Undefinable<string>? First { get; init; }
    public partial Undefinable<string>? Middle { get; init; }
    public partial Undefinable<string>? Last { get; init; }
    public partial Undefinable<string>? Company { get; init; }
}
partial record AddressDtoPatch
{
    public partial Undefinable<string>? Street { get; init; }
    public partial Undefinable<string>? City { get; init; }
    public partial Undefinable<string>? Zipcode { get; init; }
    public partial Undefinable<string>? Country { get; init; }
}
partial record ContactDtoPatch
{
    public NameDtoPatch? Name { get; init; }
    public AddressDtoPatch? Address { get; init; }
    public partial Undefinable<string>? Email { get; init; }
    public partial Undefinable<string[]>? PhoneNumbers { get; init; }
}

// ============================================================
// Plugin result
// ============================================================

record PluginResult
{
    public ContactDtoPatch? ContactPatch { get; init; }
    public string[] Log { get; init; } = [];
    public Dictionary<string, string> Misc { get; init; } = new();
}
