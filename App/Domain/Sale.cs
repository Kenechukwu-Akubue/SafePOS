namespace SafePOS.Domain;

public sealed class Sale
{
    public Sale(string saleId, DateTime createdAt, IEnumerable<SaleLine> lines, decimal amountPaid)
    {
        if (string.IsNullOrWhiteSpace(saleId))
        {
            throw new ArgumentException("Sale ID cannot be empty.", nameof(saleId));
        }

        ArgumentNullException.ThrowIfNull(lines);

        var saleLines = lines.ToArray();
        if (saleLines.Length == 0)
        {
            throw new ArgumentException("A sale must contain at least one item.", nameof(lines));
        }

        if (saleLines.Any(line => line is null))
        {
            throw new ArgumentException("Sale items cannot contain null values.", nameof(lines));
        }

        SaleId = saleId.Trim();
        CreatedAt = createdAt;
        Lines = Array.AsReadOnly(saleLines);
        AmountPaid = amountPaid;

        if (AmountPaid < Total)
        {
            throw new ArgumentOutOfRangeException(nameof(amountPaid), "Amount paid cannot be less than the sale total.");
        }
    }

    public string SaleId { get; }

    public DateTime CreatedAt { get; }

    public IReadOnlyList<SaleLine> Lines { get; }

    public decimal Total => Lines.Sum(line => line.LineTotal);

    public decimal AmountPaid { get; }

    public decimal Change => AmountPaid - Total;

    public string Currency => "NGN";
}
