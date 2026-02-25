#nullable enable
namespace CsharpPlugin;

// ============================================================
// This is what the plugin author writes.
// ============================================================

static class ContactHandler
{
    public static PluginResult ProcessContact(ContactDto contact)
    {
        NameDtoPatch? namePatch = !string.IsNullOrEmpty(contact.Name?.Company)
            ? new() {
                First = null,   // explicit null in JSON
                Middle = null,  // explicit null in JSON
                Last = null,    // explicit null in JSON
                                // Company: not mentioned → undefined → omitted
            }
            : null;

        AddressDtoPatch? addressPatch = contact.Address?.Country == "DK"
            ? new()
            {
                Country = "DNK",  // implicit cast to Undefinable<string>
                                  // Street, City, Zipcode: not mentioned → omitted
            }
            : null;

        return new()
        {
            ContactPatch = new()
            {
                Name = namePatch,
                Address = addressPatch,
                // Email, PhoneNumbers: not mentioned → omitted
            },
            Log = ["Processed contact", $"Company: {contact.Name?.Company ?? "N/A"}"],
            Misc = new() { ["pluginVersion"] = "1.0", ["language"] = "C#" },
        };
    }
}
