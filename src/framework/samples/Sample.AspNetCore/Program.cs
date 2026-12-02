global using Light.AspNetCore.Mvc;
using FluentValidation;
using Light.AspNetCore.Builder;
using Light.AspNetCore.Middlewares;
using Light.AspNetCore.Swagger;
using Light.Extensions.DependencyInjection;
using Light.Infrastructure;
using Light.Serilog;
using Sample.AspNetCore;
using Sample.AspNetCore.HealthChecks;
using Sample.AspNetCore.SoapCore;
using Sample.AspNetCore.TestOption;
using Serilog;
using System.Reflection;
using System.Security.Claims;

Serilogger.EnsureInitialized();
Log.Information("Application start...");

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.LoadConfigurationFrom(["configurations"]);
    //builder.AddConfigurations(["D:", "configurations"]);
    //builder.AddJsonFiles();
    builder.Host.ConfigureSerilog();

    // Add services to the container.

    var executingAssembly = Assembly.GetExecutingAssembly();

    var settings = builder.Configuration.GetSection("Caching").Get<CacheOptions>();
    builder.Services.AddCache(opt =>
    {
        opt.Provider = settings!.Provider;
        opt.RedisHost = settings.RedisHost;
        opt.RedisPassword = settings.RedisPassword;
    });

    builder.Services.AddTestOptions(builder.Configuration);

    // Overide by BindConfiguration
    var issuer = builder.Configuration.GetValue<string>("JWT:Issuer");
    var key = builder.Configuration.GetValue<string>("JWT:SecretKey");
    builder.Services.AddJwtAuth(issuer!, key!, ClaimTypes.Role);

    //builder.Services.AddTelegram();

    builder.Services.AddOptions<RequestLoggingOptions>().BindConfiguration("RequestLogging");

    builder.Services
        .AddControllers()
        .AddInvalidModelStateHandler()
        .AddDefaultJsonOptions();

    // Minimal APIs: same JSON settings and validation response as controllers
    builder.Services.AddDefaultHttpJsonOptions();
    builder.Services.AddValidation();
    builder.Services.AddMinimalApiValidationHandler();

    builder.Services.AddApiVersion(1, 0, true);
    builder.Services.AddSwagger(builder.Configuration);

    //builder.Services.AddGlobalExceptionHandler();

    builder.Services.AutoAddDependencies();

    builder.Services.AddModules(builder.Configuration, [executingAssembly]);

    builder.Services.AddAppSoapCore();

    builder.Services.AddValidatorsFromAssemblies([executingAssembly]);

    builder.Services.AddHealthChecksService();

    builder.Services.AddHostedService<Worker>();

    var app = builder.Build();

    // Configure the HTTP request pipeline.
    app.UseSwagger();

    app.UseGuidV7TraceId();
    //app.UseMiddlewares(builder.Configuration);
    app.UseLightRequestLogging();
    app.UseLightExceptionHandler(); // must inject after Inbound Logging

    //app.UseExceptionHandler();

    app.UseHttpsRedirection();

    app.UseAuthentication();
    app.UseAuthorization();

    app.UseAppSoapCore();

    app.UseModules([executingAssembly]);

    app.MapControllers();

    app.MapModuleEndpoints([executingAssembly]);

    app.MapHealthChecksEndpoint();

    app.Run();
}
catch (Exception ex) when (!ex.GetType().Name.Equals("StopTheHostException", StringComparison.Ordinal))
{
    Serilogger.EnsureInitialized();
    Log.Fatal(ex, "Unhandled exception");
}
finally
{
    Log.Information("Shut down complete.");
    Log.CloseAndFlush();
}