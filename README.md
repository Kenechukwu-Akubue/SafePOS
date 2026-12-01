# SafePOS


## Status

The application is being built incrementally.

### Available now

- Viewing and searching active products
- Adding products, editing product details, restocking, and activating/deactivating products
- Adding, updating, viewing, removing, and clearing cart items
- Completing simulated cash sales, calculating change, updating stock, and saving receipts
- Viewing saved sales history and receipt details

The core POS workflow is implemented. Final verification and project documentation remain.

## Requirements

- .NET 9 SDK

## Build

From the repository root, compile the application with:

```powershell
dotnet build App/SafePOS.csproj
```

## Run

From the repository root:

```powershell
dotnet run --project App/SafePOS.csproj
```

## Data

The application will use local JSON files for the product catalogue and sales history. Sample product data will be committed to the repository. Generated sales history is local runtime data and should not be committed.
