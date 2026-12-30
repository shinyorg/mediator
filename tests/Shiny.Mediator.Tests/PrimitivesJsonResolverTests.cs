using System.Text.Json;
using Shiny.Mediator.Infrastructure;

namespace Shiny.Mediator.Tests;


// The test assembly registers a reflection resolver on Shiny.Json (AssemblyInit), which hides a
// missing primitive. These tests use PrimitivesJsonResolver alone so the strict, AOT-shaped path
// a real app gets is what's exercised.
public class PrimitivesJsonResolverTests
{
    static readonly JsonSerializerOptions Options = new() { TypeInfoResolver = PrimitivesJsonResolver.Instance };

    static T RoundTrip<T>(T value)
    {
        var json = JsonSerializer.Serialize(value, Options.GetTypeInfo(typeof(T)));
        return (T)JsonSerializer.Deserialize(json, Options.GetTypeInfo(typeof(T)))!;
    }


    [Fact]
    public void Int_RoundTrips() => RoundTrip(42).ShouldBe(42);

    [Fact]
    public void NullableInt_RoundTrips()
    {
        RoundTrip<int?>(7).ShouldBe(7);
        JsonSerializer.Serialize<int?>(null, Options).ShouldBe("null");
    }

    [Fact]
    public void String_RoundTrips() => RoundTrip("hello").ShouldBe("hello");

    [Fact]
    public void Decimal_RoundTrips() => RoundTrip(12.5m).ShouldBe(12.5m);

    [Fact]
    public void Guid_RoundTrips()
    {
        var id = Guid.NewGuid();
        RoundTrip(id).ShouldBe(id);
    }

    [Fact]
    public void DateTimeOffset_RoundTrips()
    {
        var now = new DateTimeOffset(2026, 12, 30, 10, 0, 0, TimeSpan.FromHours(-5));
        RoundTrip(now).ShouldBe(now);
    }

    [Fact]
    public void UnknownType_ReturnsNull()
        => PrimitivesJsonResolver.Instance.GetTypeInfo(typeof(PrimitivesJsonResolverTests), Options).ShouldBeNull();
}
