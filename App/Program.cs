using System.Globalization;
using System.Text;
using SafePOS.Data;
using SafePOS.Domain;

Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

var cataloguePath = FindCataloguePath();
var productRepository = new ProductRepository(cataloguePath);

IReadOnlyList<Product> products;
try
{
    products = productRepository.LoadAll();
}
catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
{
    Console.WriteLine($"Could not load the product catalogue: {exception.Message}");
    return;
}

Console.WriteLine("SafePOS - Group 6 Point of Sale");

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1. View products");
    Console.WriteLine("0. Exit");
    Console.Write("Choose an option: ");

    var choice = Console.ReadLine()?.Trim();
    switch (choice)
    {
        case "1":
            DisplayProducts(products);
            break;
        case "0":
            Console.WriteLine("Goodbye.");
            return;
        default:
            Console.WriteLine("Invalid choice. Enter 1 to view products or 0 to exit.");
            break;
    }
}

static string FindCataloguePath()
{
    var workingDirectoryPath = Path.Combine(Directory.GetCurrentDirectory(), "data", "products.json");
    if (File.Exists(workingDirectoryPath))
    {
        return workingDirectoryPath;
    }

    return Path.Combine(AppContext.BaseDirectory, "data", "products.json");
}

static void DisplayProducts(IEnumerable<Product> products)
{
    Console.WriteLine();
    Console.WriteLine("Available products");
    Console.WriteLine($"{"ID",-5} {"Product",-20} {"Price",15}   {"Stock",6}");
    Console.WriteLine(new string('-', 51));

    foreach (var product in products)
    {
        var name = product.Name.Length <= 20 ? product.Name : string.Concat(product.Name.AsSpan(0, 17), "...");
        var price = $"₦{product.UnitPrice.ToString("N2", CultureInfo.InvariantCulture)}";
        Console.WriteLine($"{product.ProductId,-5} {name,-20} {price,15}   {product.StockQuantity,6}");
    }
}
