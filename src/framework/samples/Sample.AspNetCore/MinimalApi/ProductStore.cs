using Light.Contracts;
using System.Collections.Concurrent;

namespace Sample.AspNetCore.MinimalApi;

/// <summary>
/// In-memory data for the Minimal API sample
/// </summary>
public class ProductStore
{
    private readonly ConcurrentDictionary<int, ProductDto> _products = new(
        [new(1, new ProductDto { Id = 1, Name = "Keyboard", Status = ProductStatus.Active })]);

    private int _lastId = 1;

    public List<ProductDto> GetAll() => [.. _products.Values.OrderBy(x => x.Id)];

    public ProductDto? Find(int id) => _products.GetValueOrDefault(id);

    public ProductDto Add(CreateProductRequest request)
    {
        var product = new ProductDto
        {
            Id = Interlocked.Increment(ref _lastId),
            Name = request.Name,
            Status = request.Status,
        };

        _products[product.Id] = product;

        return product;
    }

    /// <summary>
    /// Returns a Result, like a service of the application layer
    /// </summary>
    public Result Delete(int id) =>
        _products.TryRemove(id, out _)
            ? Result.Success()
            : new Result { Code = ResultCode.NotFound, Message = $"Product {id} not found." };
}
