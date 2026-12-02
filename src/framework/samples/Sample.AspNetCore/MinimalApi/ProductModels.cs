using System.ComponentModel.DataAnnotations;

namespace Sample.AspNetCore.MinimalApi;

public enum ProductStatus
{
    Draft,
    Active,
}

public class ProductDto
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public ProductStatus Status { get; set; }
}

/// <summary>
/// Validated by <c>AddValidation()</c> before the endpoint runs
/// </summary>
public class CreateProductRequest
{
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Name { get; set; } = "";

    public ProductStatus Status { get; set; }

    public List<ProductTagRequest> Tags { get; set; } = [];
}

public class ProductTagRequest
{
    [Required]
    public string Value { get; set; } = "";
}
