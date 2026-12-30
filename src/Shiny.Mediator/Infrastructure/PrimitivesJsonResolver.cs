using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Shiny.Mediator.Infrastructure;


/// <summary>
/// Built-in resolver shipped with Shiny.Mediator. Supplies JsonTypeInfo for primitive and common BCL
/// value types (<c>int</c>, <c>string</c>, <c>bool</c>, <c>Guid</c>, <c>DateTimeOffset</c>, ... and their
/// nullable forms) so a handler that returns one of them works through the strict <see cref="Shiny.Json"/>
/// chain - offline storage, caching, HTTP and scheduled commands - without the consumer declaring
/// these types in a JsonSerializerContext. The contracts JSON generator skips these types on purpose,
/// so this resolver is the only place they come from.
/// </summary>
public sealed class PrimitivesJsonResolver : IJsonTypeInfoResolver
{
    /// <summary>Process-wide singleton; registered with <c>Shiny.Json</c> via module init.</summary>
    public static readonly PrimitivesJsonResolver Instance = new();

    PrimitivesJsonResolver() { }

    static readonly Dictionary<Type, Func<JsonSerializerOptions, JsonTypeInfo>> Factories = new()
    {
        [typeof(string)] = o => JsonMetadataServices.CreateValueInfo<string>(o, JsonMetadataServices.StringConverter),
        [typeof(bool)] = o => JsonMetadataServices.CreateValueInfo<bool>(o, JsonMetadataServices.BooleanConverter),
        [typeof(byte)] = o => JsonMetadataServices.CreateValueInfo<byte>(o, JsonMetadataServices.ByteConverter),
        [typeof(sbyte)] = o => JsonMetadataServices.CreateValueInfo<sbyte>(o, JsonMetadataServices.SByteConverter),
        [typeof(short)] = o => JsonMetadataServices.CreateValueInfo<short>(o, JsonMetadataServices.Int16Converter),
        [typeof(ushort)] = o => JsonMetadataServices.CreateValueInfo<ushort>(o, JsonMetadataServices.UInt16Converter),
        [typeof(int)] = o => JsonMetadataServices.CreateValueInfo<int>(o, JsonMetadataServices.Int32Converter),
        [typeof(uint)] = o => JsonMetadataServices.CreateValueInfo<uint>(o, JsonMetadataServices.UInt32Converter),
        [typeof(long)] = o => JsonMetadataServices.CreateValueInfo<long>(o, JsonMetadataServices.Int64Converter),
        [typeof(ulong)] = o => JsonMetadataServices.CreateValueInfo<ulong>(o, JsonMetadataServices.UInt64Converter),
        [typeof(float)] = o => JsonMetadataServices.CreateValueInfo<float>(o, JsonMetadataServices.SingleConverter),
        [typeof(double)] = o => JsonMetadataServices.CreateValueInfo<double>(o, JsonMetadataServices.DoubleConverter),
        [typeof(decimal)] = o => JsonMetadataServices.CreateValueInfo<decimal>(o, JsonMetadataServices.DecimalConverter),
        [typeof(char)] = o => JsonMetadataServices.CreateValueInfo<char>(o, JsonMetadataServices.CharConverter),
        [typeof(Guid)] = o => JsonMetadataServices.CreateValueInfo<Guid>(o, JsonMetadataServices.GuidConverter),
        [typeof(DateTime)] = o => JsonMetadataServices.CreateValueInfo<DateTime>(o, JsonMetadataServices.DateTimeConverter),
        [typeof(DateTimeOffset)] = o => JsonMetadataServices.CreateValueInfo<DateTimeOffset>(o, JsonMetadataServices.DateTimeOffsetConverter),
        [typeof(DateOnly)] = o => JsonMetadataServices.CreateValueInfo<DateOnly>(o, JsonMetadataServices.DateOnlyConverter),
        [typeof(TimeOnly)] = o => JsonMetadataServices.CreateValueInfo<TimeOnly>(o, JsonMetadataServices.TimeOnlyConverter),
        [typeof(TimeSpan)] = o => JsonMetadataServices.CreateValueInfo<TimeSpan>(o, JsonMetadataServices.TimeSpanConverter),
        [typeof(Uri)] = o => JsonMetadataServices.CreateValueInfo<Uri>(o, JsonMetadataServices.UriConverter),
        [typeof(Version)] = o => JsonMetadataServices.CreateValueInfo<Version>(o, JsonMetadataServices.VersionConverter),

        [typeof(bool?)] = Nullable<bool>,
        [typeof(byte?)] = Nullable<byte>,
        [typeof(sbyte?)] = Nullable<sbyte>,
        [typeof(short?)] = Nullable<short>,
        [typeof(ushort?)] = Nullable<ushort>,
        [typeof(int?)] = Nullable<int>,
        [typeof(uint?)] = Nullable<uint>,
        [typeof(long?)] = Nullable<long>,
        [typeof(ulong?)] = Nullable<ulong>,
        [typeof(float?)] = Nullable<float>,
        [typeof(double?)] = Nullable<double>,
        [typeof(decimal?)] = Nullable<decimal>,
        [typeof(char?)] = Nullable<char>,
        [typeof(Guid?)] = Nullable<Guid>,
        [typeof(DateTime?)] = Nullable<DateTime>,
        [typeof(DateTimeOffset?)] = Nullable<DateTimeOffset>,
        [typeof(DateOnly?)] = Nullable<DateOnly>,
        [typeof(TimeOnly?)] = Nullable<TimeOnly>,
        [typeof(TimeSpan?)] = Nullable<TimeSpan>,
    };


    static JsonTypeInfo Nullable<T>(JsonSerializerOptions options) where T : struct
        => JsonMetadataServices.CreateValueInfo<T?>(options, JsonMetadataServices.GetNullableConverter<T>(options));


    /// <inheritdoc/>
    public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options)
        => Factories.TryGetValue(type, out var factory) ? factory(options) : null;
}


/// <summary>
/// Module-init shim that registers <see cref="PrimitivesJsonResolver"/> with
/// <see cref="Shiny.Json"/> before <c>Main</c> runs.
/// </summary>
internal static class PrimitivesJsonResolverInit
{
#pragma warning disable CA2255 // ModuleInitializer is the intended hook for chain auto-registration; same pattern used by Shiny.Extensions.Serialization
    [ModuleInitializer]
    internal static void Init() => Shiny.Json.AddResolver(PrimitivesJsonResolver.Instance);
#pragma warning restore CA2255
}
