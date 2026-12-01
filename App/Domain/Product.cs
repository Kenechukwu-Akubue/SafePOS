namespace SafePOS.Domain;

public sealed class Product
{
    public Product(int productId, string name, decimal unitPrice, int stockQuantity, bool isActive = true)
    {
        if (productId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(productId), "Product ID must be positive.");
        }

        ProductId = productId;
        UpdateDetails(name, unitPrice);
        SetStock(stockQuantity);
        IsActive = isActive;
    }

    public int ProductId { get; }

    public string Name { get; private set; } = string.Empty;

    public decimal UnitPrice { get; private set; }

    public int StockQuantity { get; private set; }

    public bool IsActive { get; private set; }

    public void UpdateDetails(string name, decimal unitPrice)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Product name cannot be empty.", nameof(name));
        }

        if (unitPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price cannot be negative.");
        }

        Name = name.Trim();
        UnitPrice = unitPrice;
    }

    public void Restock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Restock quantity must be positive.");
        }

        StockQuantity = checked(StockQuantity + quantity);
    }

    public void Sell(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Sale quantity must be positive.");
        }

        if (quantity > StockQuantity)
        {
            throw new InvalidOperationException("There is not enough stock for this sale.");
        }

        StockQuantity -= quantity;
    }

    public void SetStock(int quantity)
    {
        if (quantity < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Stock quantity cannot be negative.");
        }

        StockQuantity = quantity;
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
    }
}
