// Types
interface ContactName {
    first?: string | null;
    middle?: string | null;
    last?: string | null;
    company?: string | null;
}

interface Address {
    street?: string | null;
    city?: string | null;
    zipcode?: string | null;
    country?: string | null;
}

interface Contact {
    name: ContactName;
    address: Address;
    email?: string | null;
    phoneNumbers: string[];
}

type DeepPartial<T> = {
    [P in keyof T]?: T[P] extends any[]
        ? T[P] | null
        : T[P] extends object
            ? DeepPartial<T[P]> | null
            : T[P] | null;
};

interface PluginResult {
    contactPatch?: DeepPartial<Contact> | null;
    log: string[];
    misc: Record<string, string>;
}

// ============================================================
// This is what the plugin author writes.
// ============================================================

function processContactHandler(contact: Contact): PluginResult {
    // Example: if company name exists, clear the personal name fields
    const namePatch = contact.name?.company
        ? { first: null, middle: null, last: null }  // company: undefined → omitted
        : undefined;

    // Example: normalize Danish country code
    const addressPatch = contact.address?.country === "DK"
        ? { country: "DNK" }  // street, city, zipcode: undefined → omitted
        : undefined;

    return {
        contactPatch: { name: namePatch, address: addressPatch },
        log: ["Processed contact", `Company: ${contact.name?.company ?? "N/A"}`],
        misc: { pluginVersion: "1.0", language: "TypeScript" },
    };
}

// ============================================================
// Framework - reads input, calls user handler, writes output
// ============================================================

function runContactHandler(handler: (contact: Contact) => PluginResult): number {
    try {
        const input = Host.inputString();
        const contact: Contact = JSON.parse(input);
        const result = handler(contact);
        Host.outputString(JSON.stringify(result));
        return 0;
    } catch (e) {
        Host.outputString(JSON.stringify({ error: String(e) }));
        return 1;
    }
}

// ============================================================
// Extism exports
// ============================================================

function process_contact(): number {
    return runContactHandler(processContactHandler);
}

function http_get(): number {
    try {
        const url = Host.inputString();
        const resp = Http.request({ url, method: "GET", headers: {} });
        Host.outputString(resp.body);
        return 0;
    } catch (e) {
        Host.outputString(JSON.stringify({ error: String(e) }));
        return 1;
    }
}

module.exports = { process_contact, http_get };
