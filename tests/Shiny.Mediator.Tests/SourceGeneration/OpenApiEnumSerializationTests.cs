using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Shiny.Mediator.Tests.SourceGeneration;


/// <summary>
/// enums.json is compiled with UseEnumNames="true" and GenerateJsonConverters="true": numeric enums take their
/// names from x-enumNames, x-enumFlags adds [Flags], values outside int widen the enum to long, format: decimal
/// maps to decimal and format: byte / binary to byte[] (base64). Based on #58 by @Codelisk.
/// </summary>
public class OpenApiEnumSerializationTests
{
    const string Json = """
        {"orderId":"6f1f0b5e-6d4e-4c6b-9f2a-0d1f6f3c2a11","status":2,"rights":5,"priority":20,"code":5000000000,"totalGross":12.5,"discountRate":null,"ratio":0.25,"thumbnail":"AQID","attachment":"BAUG"}
        """;


    [Fact]
    public void Enum_Members_Use_Document_Names_And_Flags()
    {
        ((int)EnumsApi.OrderStatus.Closed).ShouldBe(2);
        Enum.GetNames<EnumsApi.OrderStatus>().ShouldBe(["Open", "Closed", "Voided"]);
        typeof(EnumsApi.StaffRight).IsDefined(typeof(FlagsAttribute), false).ShouldBeTrue();
        (EnumsApi.StaffRight.Sell | EnumsApi.StaffRight.Cashbook).ShouldBe((EnumsApi.StaffRight)5);

        // no extension, or one that doesn't line up with the values, keeps Value{n}
        Enum.GetNames<EnumsApi.Priority>().ShouldBe(["Value10", "Value20"]);
        Enum.GetNames<EnumsApi.Mismatched>().ShouldBe(["Value1", "Value2"]);
        typeof(EnumsApi.OrderStatus).IsDefined(typeof(FlagsAttribute), false).ShouldBeFalse();
    }


    [Fact]
    public void Enum_Outside_Int_Range_Is_Long()
    {
        Enum.GetUnderlyingType(typeof(EnumsApi.BigCode)).ShouldBe(typeof(long));
        ((long)EnumsApi.BigCode.Value5000000000).ShouldBe(5_000_000_000L);
        Enum.GetUnderlyingType(typeof(EnumsApi.OrderStatus)).ShouldBe(typeof(int));
    }


    [Fact]
    public void Decimal_And_Byte_Formats_Map_To_Decimal_And_ByteArray()
    {
        var order = typeof(EnumsApi.OrderData);
        order.GetProperty("TotalGross")!.PropertyType.ShouldBe(typeof(decimal));
        order.GetProperty("DiscountRate")!.PropertyType.ShouldBe(typeof(decimal?));
        order.GetProperty("Ratio")!.PropertyType.ShouldBe(typeof(double));
        order.GetProperty("Thumbnail")!.PropertyType.ShouldBe(typeof(byte[]));
        order.GetProperty("Attachment")!.PropertyType.ShouldBe(typeof(byte[]));
        typeof(EnumsApi.GetOrderHttpRequest).GetProperty("MinTotal")!.PropertyType.ShouldBe(typeof(decimal?));
    }


    [Fact]
    public void Roundtrips_With_Reflection() => Roundtrip(new JsonSerializerOptions { TypeInfoResolver = new DefaultJsonTypeInfoResolver() });


    [Fact]
    public void Roundtrips_Through_The_Generated_Resolver_Alone()
        => Roundtrip(new JsonSerializerOptions { TypeInfoResolver = EnumsApi.EnumsApiJsonResolver.Instance });


    static void Roundtrip(JsonSerializerOptions options)
    {
        var info = (JsonTypeInfo<EnumsApi.OrderData>)options.GetTypeInfo(typeof(EnumsApi.OrderData));
        var obj = JsonSerializer.Deserialize(Json, info)!;
        obj.Status.ShouldBe(EnumsApi.OrderStatus.Closed);
        obj.Rights.ShouldBe(EnumsApi.StaffRight.Sell | EnumsApi.StaffRight.Cashbook);
        obj.Priority.ShouldBe(EnumsApi.Priority.Value20);
        obj.Code.ShouldBe(EnumsApi.BigCode.Value5000000000);
        obj.TotalGross.ShouldBe(12.5m);
        obj.DiscountRate.ShouldBeNull();
        obj.Thumbnail.ShouldBe(new byte[] { 1, 2, 3 });
        obj.Attachment.ShouldBe(new byte[] { 4, 5, 6 });

        var json = JsonSerializer.Serialize(obj, info);
        json.ShouldContain("\"status\":2");
        json.ShouldContain("\"rights\":5");
        json.ShouldContain("\"priority\":20");
        json.ShouldContain("\"code\":5000000000");
        json.ShouldContain("\"totalGross\":12.5");
        json.ShouldContain("\"thumbnail\":\"AQID\"");
    }
}
