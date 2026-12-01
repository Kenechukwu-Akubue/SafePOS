namespace SafePOS.Domain;

public sealed class CartItem
{
    public CartItem(Product product, int quantity)
    {
        Product = product ?? throw new ArgumentNullException(nameof(product));
        SetQuantity(quantity);
    }

    public Product Product { get; }

    public int Quantity { get; private set; }

    public decimal LineTotal => Product.UnitPrice * Quantity;

    public void SetQuantity(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Cart quantity must be positive.");
        }

        if (quantity > Product.StockQuantity)
        {
            throw new InvalidOperationException("Cart quantity cannot exceed available stock.");
        }

        Quantity = quantity;
    }
}
