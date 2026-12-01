using System.Globalization;
using System.Text;
using SafePOS.Data;
using SafePOS.Domain;

Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

var productRepository = new ProductRepository(FindCataloguePath());
List<Product> products;
try
{
    products = productRepository.LoadAll().ToList();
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
    Console.WriteLine("2. Search products");
    Console.WriteLine("3. Manage products");
    Console.WriteLine("0. Exit");
    Console.Write("Choose an option: ");

    switch (Console.ReadLine()?.Trim())
    {
        case "1":
            DisplayProducts(products.Where(product => product.IsActive));
            break;
        case "2":
            SearchProducts(products);
            break;
        case "3":
            ManageProducts(products, productRepository);
            break;
        case "0":
            Console.WriteLine("Goodbye.");
            return;
        case null:
            return;
        default:
            Console.WriteLine("Invalid choice. Enter 1, 2, 3, or 0.");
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

static void DisplayProducts(IEnumerable<Product> productList, bool includeInactive = false)
{
    var visibleProducts = productList
        .Where(product => includeInactive || product.IsActive)
        .OrderBy(product => product.ProductId)
        .ToList();

    Console.WriteLine();
    Console.WriteLine("Products");
    Console.WriteLine($"{"ID",-5} {"Product",-20} {"Price",15}   {"Stock",6}  Status");
    Console.WriteLine(new string('-', 60));

    if (visibleProducts.Count == 0)
    {
        Console.WriteLine("No products found.");
        return;
    }

    foreach (var product in visibleProducts)
    {
        var name = product.Name.Length <= 20 ? product.Name : string.Concat(product.Name.AsSpan(0, 17), "...");
        var price = $"₦{product.UnitPrice.ToString("N2", CultureInfo.InvariantCulture)}";
        var status = product.IsActive ? "Active" : "Inactive";
        Console.WriteLine($"{product.ProductId,-5} {name,-20} {price,15}   {product.StockQuantity,6}  {status}");
    }
}

static void SearchProducts(IEnumerable<Product> products)
{
    Console.Write("Enter a product ID or name: ");
    var query = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(query))
    {
        Console.WriteLine("Enter an ID or name to search.");
        return;
    }

    var matches = products.Where(product =>
        product.IsActive &&
        (product.ProductId.ToString(CultureInfo.InvariantCulture).Equals(query, StringComparison.OrdinalIgnoreCase) ||
         product.Name.Contains(query, StringComparison.OrdinalIgnoreCase)));

    DisplayProducts(matches);
}

static void ManageProducts(List<Product> products, ProductRepository repository)
{
    while (true)
    {
        Console.WriteLine();
        Console.WriteLine("Manage products");
        Console.WriteLine("1. Add product");
        Console.WriteLine("2. Edit product details");
        Console.WriteLine("3. Restock product");
        Console.WriteLine("4. Activate/deactivate product");
        Console.WriteLine("5. View all products");
        Console.WriteLine("0. Return to main menu");
        Console.Write("Choose an option: ");

        switch (Console.ReadLine()?.Trim())
        {
            case "1":
                AddProduct(products, repository);
                break;
            case "2":
                EditProduct(products, repository);
                break;
            case "3":
                RestockProduct(products, repository);
                break;
            case "4":
                ToggleProductStatus(products, repository);
                break;
            case "5":
                DisplayProducts(products, includeInactive: true);
                break;
            case "0":
            case null:
                return;
            default:
                Console.WriteLine("Invalid choice. Enter a number from 0 to 5.");
                break;
        }
    }
}

static void AddProduct(List<Product> products, ProductRepository repository)
{
    try
    {
        Console.Write("Product name: ");
        var name = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(name))
        {
            Console.WriteLine("Product name cannot be empty.");
            return;
        }

        var price = ReadDecimal("Unit price (NGN): ", allowZero: true);
        if (price is null) return;
        var stock = ReadInt("Opening stock quantity: ", minimum: 0);
        if (stock is null) return;

        var nextId = products.Count == 0 ? 1 : checked(products.Max(product => product.ProductId) + 1);
        var product = new Product(nextId, name, price.Value, stock.Value);
        products.Add(product);
        if (!SaveProducts(products, repository))
        {
            products.Remove(product);
            return;
        }

        Console.WriteLine($"Product added with ID {nextId}.");
    }
    catch (OverflowException)
    {
        Console.WriteLine("Could not assign a new product ID because the ID range is full.");
    }
}

static void EditProduct(List<Product> products, ProductRepository repository)
{
    var product = FindProductById(products);
    if (product is null) return;

    Console.Write($"New name [{product.Name}]: ");
    var name = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(name))
    {
        Console.WriteLine("Product name cannot be empty; no changes were made.");
        return;
    }

    var price = ReadDecimal($"New unit price [{product.UnitPrice:N2}]: ", allowZero: true);
    if (price is null) return;

    var oldName = product.Name;
    var oldPrice = product.UnitPrice;
    product.UpdateDetails(name, price.Value);
    if (!SaveProducts(products, repository))
    {
        product.UpdateDetails(oldName, oldPrice);
        return;
    }

    Console.WriteLine("Product details updated.");
}

static void RestockProduct(List<Product> products, ProductRepository repository)
{
    var product = FindProductById(products);
    if (product is null) return;

    var quantity = ReadInt("Quantity to add to stock: ", minimum: 1);
    if (quantity is null) return;

    try
    {
        var oldStock = product.StockQuantity;
        product.Restock(quantity.Value);
        if (!SaveProducts(products, repository))
        {
            product.SetStock(oldStock);
            return;
        }

        Console.WriteLine($"Stock updated. New quantity: {product.StockQuantity}.");
    }
    catch (OverflowException)
    {
        Console.WriteLine("Stock quantity is too large to store.");
    }
}

static void ToggleProductStatus(List<Product> products, ProductRepository repository)
{
    var product = FindProductById(products);
    if (product is null) return;

    var wasActive = product.IsActive;
    product.SetActive(!wasActive);
    if (!SaveProducts(products, repository))
    {
        product.SetActive(wasActive);
        return;
    }

    Console.WriteLine($"Product is now {(product.IsActive ? "active" : "inactive")}.");
}

static Product? FindProductById(IEnumerable<Product> products)
{
    var id = ReadInt("Product ID: ", minimum: 1);
    if (id is null) return null;

    var product = products.FirstOrDefault(item => item.ProductId == id.Value);
    if (product is null)
    {
        Console.WriteLine("Product not found.");
    }

    return product;
}

static decimal? ReadDecimal(string prompt, bool allowZero)
{
    Console.Write(prompt);
    var input = Console.ReadLine();
    if (!decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ||
        value < 0 || (!allowZero && value == 0))
    {
        Console.WriteLine(allowZero ? "Enter a valid non-negative amount." : "Enter an amount greater than zero.");
        return null;
    }

    return value;
}

static int? ReadInt(string prompt, int minimum)
{
    Console.Write(prompt);
    if (!int.TryParse(Console.ReadLine(), out var value) || value < minimum)
    {
        Console.WriteLine($"Enter a whole number of at least {minimum}.");
        return null;
    }

    return value;
}

static bool SaveProducts(IEnumerable<Product> products, ProductRepository repository)
{
    try
    {
        repository.SaveAll(products);
        return true;
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
        Console.WriteLine($"Could not save the product catalogue: {exception.Message}");
        return false;
    }
}
