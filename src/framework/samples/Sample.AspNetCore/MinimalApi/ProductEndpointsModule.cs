using Light.AspNetCore.Http;
using Light.AspNetCore.Modularity;
using Light.Contracts;
using Light.Exceptions;
using System.ComponentModel.DataAnnotations;

namespace Sample.AspNetCore.MinimalApi;

/// <summary>
/// Minimal API counterpart of a controller deriving from <c>ApiControllerBase</c>.
/// Registered by <c>AddModules</c>, mapped by <c>MapModuleEndpoints</c>.
/// </summary>
public class ProductEndpointsModule : AppModule
{
    public override void Add(IServiceCollection services)
    {
        services.AddSingleton<ProductStore>();
    }

    public override void Map(IEndpointRouteBuilder endpoints)
    {
        var products = endpoints.MapGroup("api/minimal/products").WithTags("Minimal API products");

        // data is wrapped in Result<T>
        products.MapGet("", (ProductStore store) => ApiResults.Ok(store.GetAll()))
            .Produces<Result<List<ProductDto>>>();

        // exceptions are turned into a Result by the exception handler
        products.MapGet("{id:int}", (int id, ProductStore store) =>
            {
                var product = store.Find(id)
                    ?? throw new NotFoundException($"Product {id} not found.");

                return ApiResults.Ok(product);
            })
            .Produces<Result<ProductDto>>()
            .Produces<Result>(StatusCodes.Status404NotFound);

        // validation of query parameters
        products.MapGet("page", ([Range(1, 100)] int size, ProductStore store) =>
                ApiResults.Ok(store.GetAll().Take(size).ToList()))
            .Produces<Result<List<ProductDto>>>()
            .Produces<Result>(StatusCodes.Status400BadRequest);

        // validation of the request body
        products.MapPost("", (CreateProductRequest request, ProductStore store) =>
                ApiResults.Ok(store.Add(request)))
            .Produces<Result<ProductDto>>()
            .Produces<Result>(StatusCodes.Status400BadRequest);

        // an existing Result keeps its own status code
        products.MapDelete("{id:int}", (int id, ProductStore store) => store.Delete(id).ToApiResult())
            .Produces<Result>()
            .Produces<Result>(StatusCodes.Status404NotFound);
    }
}
