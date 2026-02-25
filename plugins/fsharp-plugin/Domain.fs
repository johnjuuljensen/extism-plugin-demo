#nowarn "0009"
#nowarn "0202"

namespace FSharpPlugin

// ============================================================
// Undefinable<'T> - three-state JSON patch semantics
//
// Undefined  → key omitted from JSON
// Null       → key present, value is null
// Value of v → key present, value is v
// ============================================================

type Undefinable<'T> =
    | Undefined
    | Null
    | Value of 'T

// ============================================================
// Domain types - input
// ============================================================

type ContactNameDto =
    { First: string option
      Middle: string option
      Last: string option
      Company: string option }

type AddressDto =
    { Street: string option
      City: string option
      Zipcode: string option
      Country: string option }

type ContactDto =
    { Name: ContactNameDto
      Address: AddressDto
      Email: string option
      PhoneNumbers: string array }

// ============================================================
// Domain types - patch output
// ============================================================

type ContactNamePatch =
    { First: Undefinable<string>
      Middle: Undefinable<string>
      Last: Undefinable<string>
      Company: Undefinable<string> }

type AddressPatch =
    { Street: Undefinable<string>
      City: Undefinable<string>
      Zipcode: Undefinable<string>
      Country: Undefinable<string> }

type ContactPatch =
    { Name: ContactNamePatch option
      Address: AddressPatch option
      Email: Undefinable<string>
      PhoneNumbers: Undefinable<string array> }

// ============================================================
// Plugin result
// ============================================================

type PluginResult =
    { ContactPatch: ContactPatch option
      Log: string list
      Misc: Map<string, string> }
