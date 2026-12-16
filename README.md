# Currency converter

Converts an amount from one currency to another, using the European Central Bank's daily reference rates.

- **API:** ASP.NET Core on .NET 10, hosted on Azure Container Apps
- **UI:** Blazor WebAssembly, hosted on Azure Static Web Apps

Work in progress. The design and the reasons behind it are in [docs/design.md](docs/design.md). This README will cover running, testing and deploying the app.

## Build

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
dotnet build
```
