# Delivery Management System

A Windows desktop application for managing delivery orders and courier assignments. Managers track orders, manage couriers, and monitor delivery deadlines. Couriers can choose open orders, report delivery outcomes, and review their delivery history.

Built with **C#, .NET 8, and WPF** by **Michael and Hillel** as a team project at the Jerusalem College of Technology (JCT).

## What you can do

- **Manage orders and couriers.** Create and update orders, filter order lists by status, and manage courier records from the manager dashboard.
- **Work through a delivery.** Sign in as a courier, select an available order, report the outcome, and review completed deliveries.
- **Inspect timing and routes.** Advance the system clock to see how time affects delivery status. The order details view can display an interactive map through WebView2, using Leaflet and OpenStreetMap.
- **Try workflows with sample data.** The repository includes XML records for orders, couriers, and deliveries. The manager dashboard also provides controls for initializing and resetting the data.

## Architecture

`WPF or BlTest → BL → DalFacade → DalXml or DalList`

| Project | Responsibility |
| --- | --- |
| [PL](PL/) | WPF presentation layer with separate manager and courier workflows, XAML data binding, and observer-driven updates. |
| [BL](BL/) | Business rules for order assignment and completion, delivery status, courier operations, and the system clock. |
| [DalFacade](DalFacade/) | Shared data models and interfaces. A factory selects the backend configured in [dal-config.xml](xml/dal-config.xml). |
| [DalXml](DalXml/) and [DalList](DalList/) | XML persistence (the default) and an in-memory list implementation. |
| [BlTest](BlTest/) and [DalTest](DalTest/) | Interactive console applications for manually exercising business logic and data access. |

## Run on Windows

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). The interactive map also uses the [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) and an internet connection.

From the repository root in PowerShell:

```powershell
dotnet build .\dotNet5786_4990_0199.sln
Set-Location .\bin
dotnet .\PL.dll
```

Launch from `bin` so the application can find the sibling `xml` directory. To explore the project, sign in with a configured demo account, inspect the order list and an order's details, then try the courier flow from order selection to delivery history.

The XML backend writes changes back to the data files. Use a fresh checkout or a copy of `xml` when trying initialization, reset, or other data-changing workflows.

### Console tools

After building, run either command from `bin`:

```powershell
dotnet .\BlTest.dll
dotnet .\DalTest.dll
```

Use `BlTest` to exercise order, courier, and admin workflows. Use `DalTest` to inspect data and exercise storage operations directly. Both tools are menu-driven manual test applications.

### Build on Linux

The .NET 8 SDK can compile the full solution on Linux with Windows targeting enabled. Running the WPF desktop application requires Windows.

```bash
dotnet build dotNet5786_4990_0199.sln -p:EnableWindowsTargeting=true
```
