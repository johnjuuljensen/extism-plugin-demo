namespace FSharpPlugin

// ============================================================
// This is what the plugin author writes.
// ============================================================

module ContactHandler =

    let processContact (contact: ContactDto) : PluginResult =
        // Example: if company name exists, clear the personal name fields
        let namePatch =
            match contact.Name.Company with
            | Some _ ->
                Some
                    { First = Null
                      Middle = Null
                      Last = Null
                      Company = Undefined }
            | None -> None

        // Example: normalize Danish country code
        let addressPatch =
            match contact.Address.Country with
            | Some "DK" ->
                Some
                    { Street = Undefined
                      City = Undefined
                      Zipcode = Undefined
                      Country = Value "DNK" }
            | _ -> None

        { ContactPatch =
            Some
                { Name = namePatch
                  Address = addressPatch
                  Email = Undefined
                  PhoneNumbers = Undefined }
          Log =
            [ "Processed contact"
              sprintf "Company: %s" (defaultArg contact.Name.Company "N/A") ]
          Misc = Map.ofList [ "pluginVersion", "1.0"; "language", "F#" ] }
