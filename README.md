# SafePOS


## Status

The project scaffold is in place. The application will be built incrementally, with planned features including:

- Viewing and searching products
- Managing products and stock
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
