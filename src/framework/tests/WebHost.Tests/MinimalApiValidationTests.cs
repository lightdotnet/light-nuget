using Light.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text;
using System.Text.Json;
using RangeAttribute = System.ComponentModel.DataAnnotations.RangeAttribute;

namespace WebHost.Tests;

public class OrderLine
{
    [Range(1, 5)]
    public int Quantity { get; set; }
}

public class OrderRequest
{
    [Required]
    public string Name { get; set; } = "";

    public List<OrderLine> Lines { get; set; } = [];
}

[ApiController]
[Route("api/validation")]
public class ValidationController : ControllerBase
{
    [HttpPost]
    public IActionResult Create(OrderRequest request) => NoContent();

    [HttpGet("problem")]
    public IActionResult ReturnsProblem()
    {
        ModelState.AddModelError("A", "bad");
        return ValidationProblem(ModelState);
    }
}

public class MinimalApiValidationTests
{
    private const string InvalidOrder = """{"name":"","lines":[{"quantity":9}]}""";

    private WebApplication _app = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task StartApp()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production,
        });
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        builder.Services
            .AddControllers()
            .AddApplicationPart(typeof(ValidationController).Assembly)
            .AddInvalidModelStateHandler();
        builder.Services.AddValidation();

        // the default writer is registered first, like an app calling AddGlobalExceptionHandler() earlier
        builder.Services.AddProblemDetails();
        builder.Services.AddMinimalApiValidationHandler();
        builder.Services.AddMinimalApiValidationHandler();

        _app = builder.Build();
        _app.MapControllers();

        var group = _app.MapGroup("minimal-validation");
        group.MapPost("", (OrderRequest request) => TypedResults.NoContent());
        group.MapGet("query", ([Range(1, 10)] int page) => TypedResults.NoContent());
        group.MapGet("manual", () => TypedResults.ValidationProblem(
            new Dictionary<string, string[]> { ["A"] = ["bad", "worse"], ["B"] = ["wrong"] }));
        group.MapGet("unprocessable", () => Results.Problem(new HttpValidationProblemDetails { Status = 422 }));
        group.MapGet("other-problem", () => Results.Problem(statusCode: 400, detail: "plain problem"));

        await _app.StartAsync();

        var address = _app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses.First();
        _client = new HttpClient { BaseAddress = new Uri(address) };
    }

    [OneTimeTearDown]
    public async Task StopApp()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> SendAsync(HttpMethod method, string path, string? json = null)
    {
        using var request = new HttpRequestMessage(method, path);

        if (json != null)
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await _client.SendAsync(request);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return (response.StatusCode, document.RootElement.Clone());
    }

    private static string[] Errors(JsonElement body) =>
        body.GetProperty("message").GetString()!.Split('|').Order().ToArray();

    [Test]
    public async Task InvalidBody_RespondsLikeInvalidModelStateHandler()
    {
        var controller = await SendAsync(HttpMethod.Post, "api/validation", InvalidOrder);
        var minimal = await SendAsync(HttpMethod.Post, "minimal-validation", InvalidOrder);

        Assert.Multiple(() =>
        {
            Assert.That(controller.Status, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(minimal.Status, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(minimal.Body.GetProperty("code").ToString(),
                Is.EqualTo(controller.Body.GetProperty("code").ToString()));
            Assert.That(Errors(minimal.Body), Is.EqualTo(Errors(controller.Body)));
            Assert.That(minimal.Body.GetProperty("requestId").GetString(), Is.Not.Null.And.Not.Empty);
        });
    }

    [Test]
    public async Task InvalidParameter_ReturnsResult()
    {
        var response = await SendAsync(HttpMethod.Get, "minimal-validation/query?page=99");

        Assert.Multiple(() =>
        {
            Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(response.Body.GetProperty("message").GetString(),
                Is.EqualTo("page: The field page must be between 1 and 10."));
        });
    }

    [Test]
    public async Task MalformedJson_ReturnsResult_OutsideDevelopment()
    {
        var response = await SendAsync(HttpMethod.Post, "minimal-validation", "{oops");

        Assert.Multiple(() =>
        {
            Assert.That(response.Status, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(response.Body.GetProperty("message").GetString(), Does.StartWith("$: "));
        });
    }

    [Test]
    public async Task ValidationProblemReturnedByHandler_IsConverted()
    {
        var response = await SendAsync(HttpMethod.Get, "minimal-validation/manual");

        Assert.That(response.Body.GetProperty("message").GetString(), Is.EqualTo("A: bad,worse|B: wrong"));
    }

    [TestCase("minimal-validation/unprocessable", 422)]
    [TestCase("minimal-validation/other-problem", 400)]
    [TestCase("api/validation/problem", 400)]
    public async Task OtherProblems_KeepProblemDetails(string path, int expectedStatus)
    {
        var response = await SendAsync(HttpMethod.Get, path);

        Assert.Multiple(() =>
        {
            Assert.That((int)response.Status, Is.EqualTo(expectedStatus));
            Assert.That(response.Body.TryGetProperty("title", out _), Is.True);
            Assert.That(response.Body.TryGetProperty("message", out _), Is.False);
        });
    }
}
