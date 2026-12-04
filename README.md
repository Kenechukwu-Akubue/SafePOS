# SafePOS

SafePOS is a .NET 9 command-line point-of-sale prototype for a small retail shop. It stores the product catalogue and completed sales in local JSON files.

## Features

- View and search active products
- Add products, edit product details, restock, and activate or deactivate products
- Add, update, view, remove, and clear cart items
- Complete simulated cash sales, calculate change, update stock, and display receipts
- View saved sales history and sale details

## Project status

The core POS workflow is implemented. The project report records 16 passing test cases and identifies behaviors that still need dedicated verification, including stock reduction, persistence after restarting, product activation and deactivation, checkout cancellation, and saved sale details.

## Requirements

- .NET 9 SDK

## Build

From the repository root:

```powershell
dotnet build App/SafePOS.csproj
```

## Run

From the repository root:

```powershell
dotnet run --project App/SafePOS.csproj
```

## Data

- `data/products.json` contains the sample product catalogue.
- `data/sales.json` is created after the first successful sale.
- Generated sales history is local runtime data and should not be committed.
