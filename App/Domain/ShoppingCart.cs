namespace SafePOS.Domain;

public sealed class ShoppingCart
{
    private readonly List<CartItem> _items = [];

    public IReadOnlyList<CartItem> Items => _items.AsReadOnly();

    public decimal Total => _items.Sum(item => item.LineTotal);

    public bool IsEmpty => _items.Count == 0;

    public void Add(Product product, int quantity)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (!product.IsActive)
        {
            throw new InvalidOperationException("Inactive products cannot be added to the cart.");
        }

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Cart quantity must be positive.");
        }

        var existingItem = _items.FirstOrDefault(item => item.Product.ProductId == product.ProductId);
        var newQuantity = checked((existingItem?.Quantity ?? 0) + quantity);

        if (newQuantity > product.StockQuantity)
        {
            throw new InvalidOperationException("Requested quantity exceeds available stock.");
        }

        if (existingItem is null)
        {
            _items.Add(new CartItem(product, newQuantity));
        }
        else
        {
            existingItem.SetQuantity(newQuantity);
        }
    }

    public void SetQuantity(int productId, int quantity)
    {
        var item = FindItem(productId);
        item.SetQuantity(quantity);
    }

    public bool Remove(int productId)
    {
        var item = _items.FirstOrDefault(cartItem => cartItem.Product.ProductId == productId);
        return item is not null && _items.Remove(item);
    }

    public void Clear()
    {
        _items.Clear();
    }

    private CartItem FindItem(int productId)
    {
        return _items.FirstOrDefault(item => item.Product.ProductId == productId)
            ?? throw new KeyNotFoundException($"Product ID {productId} is not in the cart.");
    }
}
