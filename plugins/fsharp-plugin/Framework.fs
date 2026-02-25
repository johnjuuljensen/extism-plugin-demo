namespace FSharpPlugin

open System.Text.Json

// ============================================================
// JSON parsing (input) - uses JsonDocument, AOT-safe
// ============================================================

module JsonParsing =

    let tryGetString (elem: JsonElement) (prop: string) : string option =
        match elem.TryGetProperty(prop) with
        | true, v when v.ValueKind = JsonValueKind.String -> Some(v.GetString())
        | _ -> None

    let getStringArray (elem: JsonElement) (prop: string) : string array =
        match elem.TryGetProperty(prop) with
        | true, v when v.ValueKind = JsonValueKind.Array ->
            [| for i in 0 .. v.GetArrayLength() - 1 -> v[i].GetString() |]
        | _ -> [||]

    let parseContactName (elem: JsonElement) : ContactNameDto =
        { First = tryGetString elem "first"
          Middle = tryGetString elem "middle"
          Last = tryGetString elem "last"
          Company = tryGetString elem "company" }

    let parseAddress (elem: JsonElement) : AddressDto =
        { Street = tryGetString elem "street"
          City = tryGetString elem "city"
          Zipcode = tryGetString elem "zipcode"
          Country = tryGetString elem "country" }

    let parseContact (json: string) : ContactDto =
        let doc = JsonDocument.Parse(json)
        let root = doc.RootElement

        { Name =
            match root.TryGetProperty("name") with
            | true, v -> parseContactName v
            | _ -> { First = None; Middle = None; Last = None; Company = None }
          Address =
            match root.TryGetProperty("address") with
            | true, v -> parseAddress v
            | _ -> { Street = None; City = None; Zipcode = None; Country = None }
          Email = tryGetString root "email"
          PhoneNumbers = getStringArray root "phoneNumbers" }

// ============================================================
// JSON serialization (output) - uses Utf8JsonWriter, AOT-safe
// Skips Undefined fields, writes null for Null, value for Value
// ============================================================

module JsonWriting =

    let writeUndefinableString (w: Utf8JsonWriter) (name: string) (u: Undefinable<string>) =
        match u with
        | Undefined -> ()
        | Null -> w.WriteNull(name)
        | Value v -> w.WriteString(name, v)

    let writeUndefinableStringArray (w: Utf8JsonWriter) (name: string) (u: Undefinable<string array>) =
        match u with
        | Undefined -> ()
        | Null -> w.WriteNull(name)
        | Value arr ->
            w.WriteStartArray(name)
            for s in arr do w.WriteStringValue(s)
            w.WriteEndArray()

    let writeNamePatch (w: Utf8JsonWriter) (patch: ContactNamePatch) =
        w.WriteStartObject()
        writeUndefinableString w "first" patch.First
        writeUndefinableString w "middle" patch.Middle
        writeUndefinableString w "last" patch.Last
        writeUndefinableString w "company" patch.Company
        w.WriteEndObject()

    let writeAddressPatch (w: Utf8JsonWriter) (patch: AddressPatch) =
        w.WriteStartObject()
        writeUndefinableString w "street" patch.Street
        writeUndefinableString w "city" patch.City
        writeUndefinableString w "zipcode" patch.Zipcode
        writeUndefinableString w "country" patch.Country
        w.WriteEndObject()

    let writeContactPatch (w: Utf8JsonWriter) (name: string) (patchOpt: ContactPatch option) =
        match patchOpt with
        | None -> ()
        | Some patch ->
            w.WriteStartObject(name)

            match patch.Name with
            | Some np ->
                w.WritePropertyName("name")
                writeNamePatch w np
            | None -> ()

            match patch.Address with
            | Some ap ->
                w.WritePropertyName("address")
                writeAddressPatch w ap
            | None -> ()

            writeUndefinableString w "email" patch.Email
            writeUndefinableStringArray w "phoneNumbers" patch.PhoneNumbers
            w.WriteEndObject()

    let writePluginResult (result: PluginResult) : string =
        use stream = new System.IO.MemoryStream()
        use w = new Utf8JsonWriter(stream)

        w.WriteStartObject()

        writeContactPatch w "contactPatch" result.ContactPatch

        w.WriteStartArray("log")
        for entry in result.Log do w.WriteStringValue(entry)
        w.WriteEndArray()

        w.WriteStartObject("misc")
        for kv in result.Misc do w.WriteString(kv.Key, kv.Value)
        w.WriteEndObject()

        w.WriteEndObject()
        w.Flush()

        System.Text.Encoding.UTF8.GetString(stream.ToArray())

// ============================================================
// Framework - reads input, calls user handler, writes output
// ============================================================

module Framework =

    let runContactHandler (handler: ContactDto -> PluginResult) : int =
        let json = Extism.Pdk.GetInputString()
        try
            let contact = JsonParsing.parseContact json
            let result = handler contact
            let output = JsonWriting.writePluginResult result
            Extism.Pdk.SetOutput output
            0
        with ex ->
            Extism.Pdk.SetError(sprintf "Failed to process contact: %s" ex.Message)
            1
