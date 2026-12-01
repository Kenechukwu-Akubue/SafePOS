using System.Text.Json;
using SafePOS.Domain;

namespace SafePOS.Data;

public sealed class ProductRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly string _filePath;

    public ProductRepository(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A product catalogue path is required.", nameof(filePath));
        }

        _filePath = filePath;
    }

    public IReadOnlyList<Product> LoadAll()
    {
        var json = File.ReadAllText(_filePath);

        List<Product>? products;
        try
        {
            products = JsonSerializer.Deserialize<List<Product>>(json, JsonOptions);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The product catalogue is not valid JSON.", exception);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException("The product catalogue contains invalid product data.", exception);
        }

        if (products is null)
        {
            throw new InvalidDataException("The product catalogue is empty or has an invalid format.");
        }

        if (products.Any(product => product is null))
        {
            throw new InvalidDataException("The product catalogue contains an empty product entry.");
        }

        if (products.Select(product => product.ProductId).Distinct().Count() != products.Count)
        {
            throw new InvalidDataException("The product catalogue contains duplicate product IDs.");
        }

        return products.OrderBy(product => product.ProductId).ToArray();
    }

    public void SaveAll(IEnumerable<Product> products)
    {
        ArgumentNullException.ThrowIfNull(products);

        var productList = products.OrderBy(product => product.ProductId).ToList();
        if (productList.Select(product => product.ProductId).Distinct().Count() != productList.Count)
        {
            throw new InvalidDataException("The product catalogue contains duplicate product IDs.");
        }

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporaryPath = $"{_filePath}.tmp";
        var json = JsonSerializer.Serialize(productList, JsonOptions);
        File.WriteAllText(temporaryPath, json);
        File.Move(temporaryPath, _filePath, overwrite: true);
    }
}
