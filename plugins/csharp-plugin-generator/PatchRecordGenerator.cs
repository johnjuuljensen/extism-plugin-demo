using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CsharpPluginGenerator;

[Generator]
public class PatchRecordGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Emit the marker attribute + Undefinable + converter
        context.RegisterPostInitializationOutput(ctx =>
        {
            ctx.AddSource("PatchAttribute.g.cs", SourceText.From(@"
namespace CsharpPlugin;

[System.AttributeUsage(System.AttributeTargets.Class, Inherited = false)]
public sealed class PatchAttribute : System.Attribute { }
", Encoding.UTF8));

            ctx.AddSource("Undefinable.g.cs", SourceText.From(@"
#nullable enable
namespace CsharpPlugin;

public struct Undefinable
{
    public struct ExplicitNull { }
    public struct ExplicitUndefined { }
    public static ExplicitNull Null => default;
    public static ExplicitUndefined Undefined => default;
}

public struct Undefinable<T>
{
    public Undefinable(T value) => Value = value;
    public T Value { get; }
    public static Undefinable<T>? Of(T value) => new Undefinable<T>(value);

    public static implicit operator Undefinable<T>?(T value) => Of(value);
    public static implicit operator Undefinable<T>?(Undefinable.ExplicitNull _) => new Undefinable<T>(default!);
    public static implicit operator Undefinable<T>?(Undefinable.ExplicitUndefined _) => null;
}
", Encoding.UTF8));

            ctx.AddSource("UndefinableConverterFactory.g.cs", SourceText.From(@"
#nullable enable
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CsharpPlugin;

public class UndefinableConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) =>
        Nullable.GetUnderlyingType(typeToConvert) is { IsGenericType: true } inner
        && inner.GetGenericTypeDefinition() == typeof(Undefinable<>);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var innerType = Nullable.GetUnderlyingType(typeToConvert)!.GetGenericArguments()[0];
        return (JsonConverter)Activator.CreateInstance(
            typeof(NullableUndefinableConverter<>).MakeGenericType(innerType))!;
    }

    class NullableUndefinableConverter<T> : JsonConverter<Undefinable<T>?>
    {
        public override bool HandleNull => true;

        public override Undefinable<T>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
                return new Undefinable<T>(default!);
            var value = JsonSerializer.Deserialize<T>(ref reader, options);
            return new Undefinable<T>(value!);
        }

        public override void Write(Utf8JsonWriter writer, Undefinable<T>? value, JsonSerializerOptions options)
        {
            if (!value.HasValue) { writer.WriteNullValue(); return; }
            if (value.Value.Value is null) { writer.WriteNullValue(); return; }
            JsonSerializer.Serialize(writer, value.Value.Value, options);
        }
    }
}
", Encoding.UTF8));
        });

        // Find all records with [Patch]
        var targets = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                "CsharpPlugin.PatchAttribute",
                predicate: (node, _) => node is RecordDeclarationSyntax,
                transform: (ctx, _) => GetPatchInfo(ctx))
            .Where(info => info is not null);

        context.RegisterSourceOutput(targets, (spc, info) => Generate(spc, info!.Value));
    }

    struct PatchInfo
    {
        public string Namespace;
        public string SourceName;
        public List<PatchProperty> Properties;
    }

    struct PatchProperty
    {
        public string PropName;
        public string TypeName;
        public bool IsHeapObject; // reference type (class/record/interface) → use FooPatch?
    }

    // These types are "POCO" - wrapped in Undefinable<T>
    static bool IsPoco(ITypeSymbol type)
    {
        // Unwrap nullable annotation
        if (type.NullableAnnotation == NullableAnnotation.Annotated && type is INamedTypeSymbol named
            && named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            type = named.TypeArguments[0];

        // Value types are always POCO
        if (type.IsValueType) return true;

        // string, string[], T[] are POCO
        if (type.SpecialType == SpecialType.System_String) return true;
        if (type is IArrayTypeSymbol) return true;

        return false;
    }

    static PatchInfo? GetPatchInfo(GeneratorAttributeSyntaxContext ctx)
    {
        var symbol = (INamedTypeSymbol)ctx.TargetSymbol;
        var props = new List<PatchProperty>();

        foreach (var member in symbol.GetMembers().OfType<IPropertySymbol>())
        {
            // Skip non-public
            if (member.DeclaredAccessibility != Accessibility.Public) continue;
            // Skip read-only (no setter/init)
            if (member.SetMethod is null) continue;
            // Skip non-public setters
            if (member.SetMethod.DeclaredAccessibility != Accessibility.Public
                && member.SetMethod.DeclaredAccessibility != Accessibility.Internal)
                continue;

            var propType = member.Type;
            var isPoco = IsPoco(propType);

            // Get the base type name (unwrap nullable annotation for display)
            string baseTypeName;
            if (propType is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
                baseTypeName = nullable.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            else if (propType.NullableAnnotation == NullableAnnotation.Annotated)
                baseTypeName = propType.WithNullableAnnotation(NullableAnnotation.NotAnnotated)
                    .ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            else
                baseTypeName = propType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

            props.Add(new PatchProperty
            {
                PropName = member.Name,
                TypeName = baseTypeName,
                IsHeapObject = !isPoco,
            });
        }

        return new PatchInfo
        {
            Namespace = symbol.ContainingNamespace.ToDisplayString(),
            SourceName = symbol.Name,
            Properties = props,
        };
    }

    static void Generate(SourceProductionContext ctx, PatchInfo info)
    {
        var patchName = info.SourceName + "Patch";
        var sb = new StringBuilder();
        sb.AppendLine("#nullable enable");
        sb.AppendLine($"namespace {info.Namespace};");
        sb.AppendLine();
        sb.AppendLine($"partial record {patchName}");
        sb.AppendLine("{");

        foreach (var prop in info.Properties)
        {
            if (prop.IsHeapObject)
            {
                // Reference type → declared in forward declaration, skip here
            }
            else
            {
                // POCO → partial property implementation with init interceptor
                sb.AppendLine($"    public partial Undefinable<{prop.TypeName}>? {prop.PropName} {{ get; init {{ field = value ?? Undefinable.Null; }} }}");
            }
        }

        sb.AppendLine("}");

        ctx.AddSource($"{patchName}.g.cs", SourceText.From(sb.ToString(), Encoding.UTF8));
    }
}
