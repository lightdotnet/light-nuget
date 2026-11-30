using Light.AspNetCore.Http;
using Light.AspNetCore.Mvc;
using Light.Contracts;
using Light.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace WebHost.Tests;

public enum ProductStatus
{
    Draft,
    Active,
}

public class ProductBase
{
    public int Id { get; set; }
}

public class ProductDto : ProductBase
{
    public ProductStatus Status { get; set; }
}

public class ParityController : ApiControllerBase
{
    [HttpGet("empty")]
    public IActionResult NoData() => Ok();

    [HttpGet("data")]
    public IActionResult Data() => Ok(new ProductDto { Id = 1, Status = ProductStatus.Active });

    [HttpGet("failed")]
    public IActionResult Failed() => Ok(new Result { Code = ResultCode.BadRequest, Message = "invalid" });
}

public class MinimalApiResultTests
{
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task StartApp()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        builder.Services
            .AddControllers()
            .AddApplicationPart(typeof(ParityController).Assembly)
            .AddDefaultJsonOptions();
        builder.Services.AddDefaultHttpJsonOptions();

        _app = builder.Build();
        _app.MapControllers();

        var group = _app.MapGroup("minimal");
        group.MapGet("empty", () => ApiResults.Ok());
        group.MapGet("data", () => ApiResults.Ok(new ProductDto { Id = 1, Status = ProductStatus.Active }));
        group.MapGet("failed", () => ApiResults.Ok(new Result { Code = ResultCode.BadRequest, Message = "invalid" }));
        group.MapGet("converted", () => new Result { Code = ResultCode.NotFound }.ToApiResult());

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

    private async Task<(HttpStatusCode Status, string Body)> GetAsync(string path)
    {
        using var response = await _client.GetAsync(path);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private static string WithoutRequestId(string json) =>
        Regex.Replace(json, "\"requestId\":\"[^\"]*\"", "\"requestId\":\"*\"");

    [TestCase("empty", HttpStatusCode.OK)]
    [TestCase("data", HttpStatusCode.OK)]
    [TestCase("failed", HttpStatusCode.BadRequest)]
    public async Task MinimalApi_RespondsLikeApiControllerBase(string action, HttpStatusCode expected)
    {
        var controller = await GetAsync($"api/parity/{action}");
        var minimal = await GetAsync($"minimal/{action}");

        Assert.Multiple(() =>
        {
            Assert.That(controller.Status, Is.EqualTo(expected));
            Assert.That(minimal.Status, Is.EqualTo(expected));
            Assert.That(WithoutRequestId(minimal.Body), Is.EqualTo(WithoutRequestId(controller.Body)));
        });
    }

    [Test]
    public async Task Ok_SetsRequestId_AndAppliesDefaultJsonOptions()
    {
        var response = await GetAsync("minimal/data");

        using var json = JsonDocument.Parse(response.Body);
        var data = json.RootElement.GetProperty("data");

        Assert.Multiple(() =>
        {
            Assert.That(json.RootElement.GetProperty("requestId").GetString(), Is.Not.Null.And.Not.Empty);
            Assert.That(data.GetProperty("status").GetString(), Is.EqualTo("Active"));
            // base-class properties first
            Assert.That(data.EnumerateObject().Select(p => p.Name), Is.EqualTo(new[] { "id", "status" }));
        });
    }

    [Test]
    public async Task ToApiResult_UsesStatusCodeOfResultCode()
    {
        var response = await GetAsync("minimal/converted");

        Assert.That(response.Status, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public void ApiResult_RejectsNullValue()
    {
        Assert.Throws<ArgumentNullException>(() => _ = new ApiResult(null!));
    }
}
