using System.Globalization;
using System.Net;
using System.Text.Json.Serialization;
using Shiny.Mediator.Http;
using Shiny.Mediator.Tests.Mocks;

namespace Shiny.Mediator.Tests;


public class HttpParameterFormatterTests
{
    [Fact]
    public void Format_UsesInvariantCulture_OnAGermanDevice() => WithCulture("de-DE", () =>
    {
        HttpParameterFormatter.Format(1234.5m).ShouldBe("1234.5");
        HttpParameterFormatter.Format(0.25d).ShouldBe("0.25");
        HttpParameterFormatter.Format(1_000_000).ShouldBe("1000000");
        HttpParameterFormatter.Format(new DateTimeOffset(2026, 9, 4, 21, 46, 57, TimeSpan.Zero)).ShouldBe("2026-09-04T21:46:57.0000000+00:00");
        HttpParameterFormatter.Format(new DateTime(2026, 9, 4, 21, 46, 57, DateTimeKind.Utc)).ShouldBe("2026-09-04T21:46:57.0000000Z");
        HttpParameterFormatter.Format(new DateOnly(2026, 9, 4)).ShouldBe("2026-09-04");
        HttpParameterFormatter.Format(new TimeOnly(21, 46, 57)).ShouldBe("21:46:57");
        HttpParameterFormatter.Format(new TimeOnly(21, 46, 57, 250)).ShouldBe("21:46:57.25");
        HttpParameterFormatter.Format(TimeSpan.FromMinutes(90)).ShouldBe("01:30:00");
    });


    [Fact]
    public void Format_Scalars()
    {
        HttpParameterFormatter.Format(null).ShouldBeNull();
        HttpParameterFormatter.Format("text").ShouldBe("text");
        HttpParameterFormatter.Format(true).ShouldBe("true");
        HttpParameterFormatter.Format(false).ShouldBe("false");
        HttpParameterFormatter.Format(Guid.Empty).ShouldBe("00000000-0000-0000-0000-000000000000");
        HttpParameterFormatter.Format(new byte[] { 1, 2, 3 }).ShouldBe("AQID");
    }


    [Fact]
    public void Format_Enums()
    {
        HttpParameterFormatter.Format(FormatColour.Green).ShouldBe("Green");
        HttpParameterFormatter.Format(FormatPriority.High, enumAsNumber: true).ShouldBe("2");
        HttpParameterFormatter.Format(FormatWide.Big, enumAsNumber: true).ShouldBe("18446744073709551615");
    }


    [Fact]
    public void FormatPath_EncodesReservedCharacters()
    {
        HttpParameterFormatter.FormatPath("a/b c?").ShouldBe("a%2Fb%20c%3F");
        HttpParameterFormatter.FormatPath(new DateTimeOffset(2026, 9, 4, 21, 46, 57, TimeSpan.FromHours(2))).ShouldBe("2026-09-04T21%3A46%3A57.0000000%2B02%3A00");
        HttpParameterFormatter.FormatPath(null).ShouldBe("");
    }


    [Fact]
    public void AppendQuery_StartsAndContinuesTheQueryString()
    {
        var route = HttpParameterFormatter.AppendQuery("/api", "a", 1);
        route.ShouldBe("/api?a=1");

        route = HttpParameterFormatter.AppendQuery(route, "b", "x&y=z");
        route.ShouldBe("/api?a=1&b=x%26y%3Dz");
    }


    [Fact]
    public void AppendQuery_SkipsNull() => HttpParameterFormatter.AppendQuery("/api", "a", null).ShouldBe("/api");


    [Fact]
    public void AppendQuery_RepeatsCollections()
    {
        HttpParameterFormatter.AppendQuery("/api", "tag", new List<string?> { "a", null, "b" }).ShouldBe("/api?tag=a&tag=b");
        HttpParameterFormatter.AppendQuery("/api", "p", new[] { FormatPriority.Low, FormatPriority.High }, true).ShouldBe("/api?p=1&p=2");
    }


    [Fact]
    public void FormatHeader_JoinsCollections()
    {
        HttpParameterFormatter.FormatHeader(new[] { 1.5, 2.5 }).ShouldBe("1.5,2.5");
        HttpParameterFormatter.FormatHeader(null).ShouldBeNull();
    }


    [Fact]
    public async Task GeneratedHandler_FormatsRouteQueryAndHeaderValues()
    {
        var http = new CapturingHttpClientFactory();
        var handler = new GetFormattedThingHandler(new HttpHandlerServices(TestHelpers.CreateTestSerializer(), http, []));
        var request = new GetFormattedThing
        {
            Category = "a/b c",
            When = new DateOnly(2026, 9, 4),
            At = new DateTimeOffset(2026, 9, 4, 21, 46, 57, TimeSpan.Zero),
            Price = 1234.5m,
            Active = true,
            Tag = ["a", "b"],
            Colour = FormatColour.Green,
            Priority = FormatPriority.High,
            Amount = 0.5,
            HeaderPriority = FormatPriority.Low
        };

        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            await handler.Handle(request, new MockMediatorContext(), CancellationToken.None);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }

        var sent = http.Requests.ShouldHaveSingleItem();
        sent.RequestUri!.OriginalString.ShouldBe(
            "https://api.test/things/a%2Fb%20c/2026-09-04" +
            "?at=2026-09-04T21%3A46%3A57.0000000%2B00%3A00&Price=1234.5&Active=true&Tag=a&Tag=b&Colour=Green&Priority=2"
        );
        sent.Headers.GetValues("X-Amount").ShouldBe(["0.5"]);
        sent.Headers.GetValues("X-Priority").ShouldBe(["1"]);
        sent.Headers.Contains("X-Skip").ShouldBeFalse();
    }


    static void WithCulture(string culture, Action action)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(culture);
        try
        {
            action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}


public enum FormatColour { Red, Green }

[JsonConverter(typeof(JsonNumberEnumConverter<FormatPriority>))]
public enum FormatPriority { Low = 1, High = 2 }

public enum FormatWide : ulong { Big = UInt64.MaxValue }


// the HTTP source generator writes GetFormattedThingHandler for this contract; the absolute route skips base URI configuration
[Get("https://api.test/things/{Category}/{When}")]
public class GetFormattedThing : IRequest<HttpResponseMessage>
{
    public string Category { get; set; } = null!;
    public DateOnly When { get; set; }

    [Query("at")] public DateTimeOffset At { get; set; }
    [Query] public decimal Price { get; set; }
    [Query] public bool Active { get; set; }
    [Query] public List<string>? Tag { get; set; }
    [Query] public FormatColour Colour { get; set; }
    [Query] public FormatPriority Priority { get; set; }
    [Query] public string? Missing { get; set; }

    [Header("X-Amount")] public double Amount { get; set; }
    [Header("X-Priority")] public FormatPriority? HeaderPriority { get; set; }
    [Header("X-Skip")] public string? Skip { get; set; }
}


file class CapturingHttpClientFactory : IHttpClientFactory
{
    public List<HttpRequestMessage> Requests { get; } = [];
    public HttpClient CreateClient(string name) => new(new CapturingHandler(this.Requests));
}


file class CapturingHandler(List<HttpRequestMessage> requests) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        requests.Add(request);
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
    }
}
