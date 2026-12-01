# SafePOS


## Status

The application is being built incrementally.

### Available now

- Viewing and searching active products
- Adding products, editing product details, restocking, and activating/deactivating products

### Planned

- Managing a shopping cart
- Calculating totals
- Processing simulated cash payments and calculating change
- Generating receipts
- Saving completed sales and viewing sales history

## Requirements

- .NET 9 SDK

## Run

From the repository root:

```powershell
dotnet run --project App/SafePOS.csproj
```

## Data

The application will use local JSON files for the product catalogue and sales history. Sample product data will be committed to the repository. Generated sales history is local runtime data and should not be committed.
