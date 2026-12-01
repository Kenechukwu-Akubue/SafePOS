using System.Globalization;
using System.Text;
using SafePOS.Data;
using SafePOS.Domain;
using SafePOS.Services;

Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
const int menuWidth = 48;

var productRepository = new ProductRepository(FindCataloguePath());
var salesRepository = new SalesRepository(FindDataPath("sales.json"));
var posService = new PosService(productRepository, salesRepository);
var cart = new ShoppingCart();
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

while (true)
{
    Console.WriteLine();
    PrintFramedHeading("SafePOS", '=', menuWidth);
    Console.WriteLine("1. View products");
    Console.WriteLine("2. Search products");
    Console.WriteLine("3. Manage products");
    Console.WriteLine("4. Add product to cart");
    Console.WriteLine("5. View cart");
    Console.WriteLine("6. Change cart quantity");
    Console.WriteLine("7. Remove cart item");
    Console.WriteLine("8. Clear cart");
    Console.WriteLine("9. Checkout");
    Console.WriteLine("10. View sales history");
    Console.WriteLine("0. Exit");
    PrintMenuPrompt(menuWidth);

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
        case "4":
            AddToCart(products, cart);
            break;
        case "5":
            DisplayCart(cart);
            break;
        case "6":
            ChangeCartQuantity(cart);
            break;
        case "7":
            RemoveCartItem(cart);
            break;
        case "8":
            cart.Clear();
            Console.WriteLine("Cart cleared.");
            break;
        case "9":
            Checkout(cart, products, posService);
            break;
        case "10":
            ViewSalesHistory(salesRepository);
            break;
        case "0":
            Console.WriteLine("Goodbye.");
            return;
        case null:
            return;
        default:
            Console.WriteLine("Invalid choice. Enter a number from 0 to 10.");
            break;
    }
}

static string FindCataloguePath()
{
    return FindDataPath("products.json");
}

static string FindDataPath(string fileName)
{
    var workingDirectoryPath = Path.Combine(Directory.GetCurrentDirectory(), "data", fileName);
    if (File.Exists(workingDirectoryPath) || fileName == "sales.json")
    {
        return workingDirectoryPath;
    }

    return Path.Combine(AppContext.BaseDirectory, "data", fileName);
}

static void PrintFramedHeading(string title, char topBorder, int width, char? bottomBorder = null)
{
    var leftPadding = Math.Max(0, (width - title.Length) / 2);
    var rightPadding = Math.Max(0, width - title.Length - leftPadding);
    Console.WriteLine(new string(topBorder, width));
    Console.WriteLine($"{new string(' ', leftPadding)}{title}{new string(' ', rightPadding)}");
    Console.WriteLine(new string(bottomBorder ?? topBorder, width));
}

static void PrintMenuPrompt(int width)
{
    Console.WriteLine(new string('-', width));
    Console.Write("Choose Option: ");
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

static void AddToCart(IEnumerable<Product> products, ShoppingCart cart)
{
    DisplayProducts(products.Where(product => product.IsActive));
    var productId = ReadInt("Product ID to add: ", minimum: 1);
    if (productId is null) return;

    var product = products.FirstOrDefault(item => item.ProductId == productId.Value && item.IsActive);
    if (product is null)
    {
        Console.WriteLine("Active product not found.");
        return;
    }

    var quantity = ReadInt("Quantity: ", minimum: 1);
    if (quantity is null) return;

    try
    {
        cart.Add(product, quantity.Value);
        Console.WriteLine($"Added {quantity.Value} x {product.Name} to the cart.");
    }
    catch (Exception exception) when (exception is InvalidOperationException or OverflowException)
    {
        Console.WriteLine(exception.Message);
    }
}

static void DisplayCart(ShoppingCart cart)
{
    Console.WriteLine();
    Console.WriteLine("Shopping cart");
    if (cart.IsEmpty)
    {
        Console.WriteLine("The cart is empty.");
        return;
    }

    Console.WriteLine($"{"ID",-5} {"Product",-20} {"Unit price",15} {"Qty",5} {"Line total",15}");
    Console.WriteLine(new string('-', 65));
    foreach (var item in cart.Items)
    {
        var name = item.Product.Name.Length <= 20
            ? item.Product.Name
            : string.Concat(item.Product.Name.AsSpan(0, 17), "...");
        var unitPrice = $"₦{item.Product.UnitPrice.ToString("N2", CultureInfo.InvariantCulture)}";
        var lineTotal = $"₦{item.LineTotal.ToString("N2", CultureInfo.InvariantCulture)}";
        Console.WriteLine($"{item.Product.ProductId,-5} {name,-20} {unitPrice,15} {item.Quantity,5} {lineTotal,15}");
    }

    Console.WriteLine(new string('-', 65));
    Console.WriteLine($"Total: ₦{cart.Total.ToString("N2", CultureInfo.InvariantCulture)}");
}

static void Checkout(ShoppingCart cart, List<Product> products, PosService posService)
{
    if (cart.IsEmpty)
    {
        Console.WriteLine("The cart is empty.");
        return;
    }

    DisplayCart(cart);
    while (true)
    {
        Console.Write("Cash received (or C to cancel): ");
        var input = Console.ReadLine()?.Trim();
        if (input is null || input.Equals("C", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Checkout cancelled. The cart and stock are unchanged.");
            return;
        }

        if (!decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out var amountPaid) || amountPaid < 0)
        {
            Console.WriteLine("Enter a valid non-negative amount, or C to cancel.");
            continue;
        }

        if (amountPaid < cart.Total)
        {
            Console.WriteLine($"Insufficient payment. Amount due: ₦{cart.Total.ToString("N2", CultureInfo.InvariantCulture)}");
            continue;
        }

        try
        {
            var sale = posService.Checkout(cart, products, amountPaid);
            DisplayReceipt(sale);
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or InvalidOperationException or AggregateException)
        {
            Console.WriteLine($"Checkout could not be completed: {exception.Message}");
        }

        return;
    }
}

static void DisplayReceipt(Sale sale)
{
    Console.WriteLine();
    Console.WriteLine("Sale completed");
    Console.WriteLine($"Receipt: {sale.SaleId}");
    Console.WriteLine($"Date: {sale.CreatedAt:yyyy-MM-dd HH:mm:ss}");
    foreach (var line in sale.Lines)
    {
        Console.WriteLine($"{line.ProductName} x {line.Quantity}  ₦{line.LineTotal.ToString("N2", CultureInfo.InvariantCulture)}");
    }

    Console.WriteLine($"Total: ₦{sale.Total.ToString("N2", CultureInfo.InvariantCulture)}");
    Console.WriteLine($"Paid:  ₦{sale.AmountPaid.ToString("N2", CultureInfo.InvariantCulture)}");
    Console.WriteLine($"Change: ₦{sale.Change.ToString("N2", CultureInfo.InvariantCulture)}");
}

static void ViewSalesHistory(SalesRepository repository)
{
    IReadOnlyList<Sale> sales;
    try
    {
        sales = repository.LoadAll()
            .OrderByDescending(sale => sale.CreatedAt)
            .ToArray();
    }
    catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
    {
        Console.WriteLine($"Could not load sales history: {exception.Message}");
        return;
    }

    Console.WriteLine();
    Console.WriteLine("Sales history");
    if (sales.Count == 0)
    {
        Console.WriteLine("No completed sales have been recorded.");
        return;
    }

    Console.WriteLine($"{"Sale ID",-52} {"Date and time",-19} {"Total",15}");
    Console.WriteLine(new string('-', 89));
    foreach (var sale in sales)
    {
        var total = $"₦{sale.Total.ToString("N2", CultureInfo.InvariantCulture)}";
        var date = sale.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        Console.WriteLine($"{sale.SaleId,-52} {date,-19} {total,15}");
    }

    Console.Write("Enter a sale ID to view details, or B to go back: ");
    var selectedId = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(selectedId) || selectedId.Equals("B", StringComparison.OrdinalIgnoreCase))
    {
        return;
    }

    var selectedSale = sales.FirstOrDefault(sale => sale.SaleId.Equals(selectedId, StringComparison.OrdinalIgnoreCase));
    if (selectedSale is null)
    {
        Console.WriteLine("Sale ID not found.");
        return;
    }

    DisplayReceipt(selectedSale);
}

static void ChangeCartQuantity(ShoppingCart cart)
{
    if (cart.IsEmpty)
    {
        Console.WriteLine("The cart is empty.");
        return;
    }

    DisplayCart(cart);
    var productId = ReadInt("Product ID to update: ", minimum: 1);
    if (productId is null) return;
    var quantity = ReadInt("New quantity: ", minimum: 1);
    if (quantity is null) return;

    try
    {
        cart.SetQuantity(productId.Value, quantity.Value);
        Console.WriteLine("Cart quantity updated.");
        DisplayCart(cart);
    }
    catch (Exception exception) when (exception is InvalidOperationException or KeyNotFoundException)
    {
        Console.WriteLine(exception.Message);
    }
}

static void RemoveCartItem(ShoppingCart cart)
{
    if (cart.IsEmpty)
    {
        Console.WriteLine("The cart is empty.");
        return;
    }

    DisplayCart(cart);
    var productId = ReadInt("Product ID to remove: ", minimum: 1);
    if (productId is null) return;

    Console.WriteLine(cart.Remove(productId.Value)
        ? "Cart item removed."
        : "That product is not in the cart.");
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
        PrintFramedHeading("Manage Products", '=', 48, '-');
        Console.WriteLine("1. Add product");
        Console.WriteLine("2. Edit product details");
        Console.WriteLine("3. Restock product");
        Console.WriteLine("4. Activate/deactivate product");
        Console.WriteLine("5. View all products");
        Console.WriteLine("0. Return to main menu");
        PrintMenuPrompt(48);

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
