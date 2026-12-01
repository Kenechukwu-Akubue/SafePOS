using SafePOS.Data;
using SafePOS.Domain;

namespace SafePOS.Services;

public sealed class PosService
{
    private readonly ProductRepository _products;
    private readonly SalesRepository _sales;

    public PosService(ProductRepository products, SalesRepository sales)
    {
        _products = products ?? throw new ArgumentNullException(nameof(products));
        _sales = sales ?? throw new ArgumentNullException(nameof(sales));
    }

    public Sale Checkout(ShoppingCart cart, IList<Product> productCatalogue, decimal amountPaid)
    {
        ArgumentNullException.ThrowIfNull(cart);
        ArgumentNullException.ThrowIfNull(productCatalogue);
        if (cart.IsEmpty)
        {
            throw new InvalidOperationException("Cannot check out an empty cart.");
        }

        if (amountPaid < cart.Total)
        {
            throw new ArgumentOutOfRangeException(nameof(amountPaid), "Payment is less than the cart total.");
        }

        foreach (var item in cart.Items)
        {
            if (!item.Product.IsActive || item.Quantity > item.Product.StockQuantity)
            {
                throw new InvalidOperationException($"Stock or availability changed for {item.Product.Name}. Review the cart.");
            }
        }

        var createdAt = DateTime.Now;
        var sale = new Sale(
            $"SALE-{createdAt:yyyyMMddHHmmss}-{Guid.NewGuid():N}".ToUpperInvariant(),
            createdAt,
            cart.Items.Select(item => new SaleLine(
                item.Product.ProductId,
                item.Product.Name,
                item.Product.UnitPrice,
                item.Quantity)),
            amountPaid);

        var originalStock = cart.Items.ToDictionary(item => item.Product, item => item.Product.StockQuantity);
        foreach (var item in cart.Items)
        {
            item.Product.Sell(item.Quantity);
        }

        try
        {
            _products.SaveAll(productCatalogue);
        }
        catch
        {
            RestoreStock(originalStock);
            throw;
        }

        try
        {
            _sales.Save(sale);
        }
        catch (Exception saveException)
        {
            RestoreStock(originalStock);
            try
            {
                _products.SaveAll(productCatalogue);
            }
            catch (Exception rollbackException)
            {
                throw new AggregateException(
                    "Saving the sale failed, and the product stock rollback could not be saved.",
                    saveException,
                    rollbackException);
            }

            throw;
        }

        cart.Clear();
        return sale;
    }

    private static void RestoreStock(IReadOnlyDictionary<Product, int> originalStock)
    {
        foreach (var (product, quantity) in originalStock)
        {
            product.SetStock(quantity);
        }
    }
}
