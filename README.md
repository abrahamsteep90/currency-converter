# Currency converter

Converts an amount from one currency to another at the European Central Bank's daily reference rates.

[![CI](https://github.com/abrahamsteep90/currency-converter/actions/workflows/ci.yml/badge.svg)](https://github.com/abrahamsteep90/currency-converter/actions/workflows/ci.yml)

**Live:** https://currency-converter-e6ykm6nuakrk6.azurewebsites.net (Azure App Service, free tier: the first request after about 20 idle minutes takes up to 30 seconds while the app starts)

- **API:** ASP.NET Core minimal API on .NET 10, hosted on Azure App Service
- **UI:** Blazor WebAssembly, served by the API
- **Rates:** the ECB's daily euro reference rates; every other pair is derived through the euro

The design, the decisions and the alternatives considered are in [docs/design.md](docs/design.md).

## Run it locally

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
dotnet run --project src/CurrencyConverter.Api --launch-profile http
```

Then open http://localhost:5207. The API fetches the ECB rates on the first request, so it needs internet access.

## Test it

```bash
dotnet test
```

186 tests, run on every push by GitHub Actions:

| Project | Tests | What they cover |
|---|---|---|
| Core.Tests | 125 | currency codes, the ISO 4217 table, cross rates, the rounding rules, every validation rule, and the worked examples below |
| Infrastructure.Tests | 23 | reading a saved real ECB file, broken or unreachable responses, and the cache (with a fake clock) |
| Api.Tests | 12 | the real API in memory with only the rate source replaced: JSON shapes, 400/503 Problem Details, OpenAPI, health, serving the UI and its caching |
| Web.Tests | 26 | the page with bUnit, and the UI's API client against a fake HTTP handler |

## The API

```
GET /api/v1/currencies
GET /api/v1/convert?from=GBP&to=USD&amount=100
GET /health
GET /openapi/v1.json
```

```json
{ "from": "GBP", "to": "USD", "amount": 100.00, "convertedAmount": 128.26,
  "rate": 1.28255, "rateDate": "2026-12-15", "source": "European Central Bank reference rates" }
```

Invalid input is a `400` Problem Details response with a message per field, all problems at once. If no rates can be obtained it is a `503`.

## Money rules

- `decimal` throughout, never `double`.
- The rate is quoted to **6 significant figures** (not decimal places: 1 IDR = 0.0000421777 GBP), and the converted amount is exactly *amount × quoted rate*, so the numbers on screen multiply out.
- The result is rounded to the target currency's **ISO 4217 minor units** (2 for GBP, 0 for JPY), with **exact halves rounded away from zero**, the EU rule for euro conversions. .NET's default, banker's rounding, would turn 0.045 into 0.04.
- The amount is read **strictly**: digits, an optional sign and a decimal point. `1,5` is rejected rather than read as 15.

| Conversion | Quoted rate | Result |
|---|---|---|
| 100 GBP → USD | 1.28732 | 128.73 USD |
| 100 GBP → JPY | 208.372 | 20,837 JPY |
| 1,000,000 IDR → GBP | 0.0000421777 | 42.18 GBP |
| 0.03 at a rate of 1.5 | 1.5 | 0.05 |

(ECB rates of 14 December 2026; these are unit tests.)

## Structure

```
src/
  CurrencyConverter.Core            the domain: currencies, rates, rounding, validation. No package references.
  CurrencyConverter.Infrastructure  the ECB client and the in-memory cache
  CurrencyConverter.Contracts       the JSON request and response types, shared by the API and the UI
  CurrencyConverter.Api             endpoints, error handling, OpenAPI, health; serves the UI
  CurrencyConverter.Web             the Blazor WebAssembly UI
tests/                              one test project per project with logic
infra/main.bicep                    everything in Azure
```

Interfaces sit only where something can really be swapped: the rate source (`IExchangeRateProvider`), the conversion service, and the UI's API client.

## Deployment

`infra/main.bicep` creates a free Linux App Service plan, the web app (HTTPS only, password-based deployment turned off) and a managed identity for GitHub Actions.

- **No secrets.** GitHub signs in to Azure with a short-lived OIDC token. Azure trusts it only for this repository (matched by owner and repository IDs, not only names) in its `production` environment.
- **Least privilege.** The identity can deploy this one web app and nothing else.
- **A human gate.** The `production` environment allows only `main` and waits for my approval. Each green push to `main` builds, tests, waits for approval, deploys, and then checks `/health`.

To create it from scratch:

```bash
az group create --name rg-currency-converter --location uksouth
az deployment group create --resource-group rg-currency-converter \
  --template-file infra/main.bicep --parameters location=ukwest
```

Then create the GitHub environment `production` with a required reviewer, and set the repository variables `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` and `AZURE_WEBAPP_NAME` from the deployment's outputs. A £10 budget alert watches the resource group.

## Problems found by running it, not by the tests

Unit tests passed throughout; these were found by publishing the app and using it in a browser, and each was fixed test-first:

- **`amount=1,5` converted 15.** ASP.NET's query binding reads `,` as a thousands separator. The amount now reaches Core as text and is parsed strictly there.
- **Typing `1e3` silently converted the previous amount.** A `type="number"` field cannot be read as a `decimal`, so Blazor restored the last value. The field is now `type="text" inputmode="decimal"`.
- **The first click on Convert was lost** after an error, because removing the error moved the button. Field errors now stay until the next conversion.
- **The published UI was a blank page.** The .NET 10 template's fingerprinted script name is only filled in when the UI is published on its own; the API publishes it.
- **On Azure:** the free plan was refused in UK South by a capacity limit the quota page did not show, GitHub's token now includes numeric IDs in its subject, and App Service could not choose between two `runtimeconfig.json` files. The deploy job's `/health` check caught the last one.

## How I used AI

I used **Claude Code** (Anthropic's coding agent, model Claude Opus 5.5) throughout, in the terminal, with its JetBrains Rider and Chrome integrations.

**Roles: I decided, the AI drafted.**

- **Design.** The AI drafted the analysis and the design ([docs/design.md](docs/design.md)) from the brief. I reviewed it, made the decisions and approved it before any code was written.
- **Code.** I wrote implementation, one step at a time, test-first. After each step it ran the build and the tests, showed me the diff and the results.
- **Tests.** The AI drafted the tests. Nothing was committed until I approved it.
- **Commits.** The AI committed the failing-test (`[red]`) commits after my approval; those carry a `Co-Authored-By: Claude` trailer. I committed the implementation commits (`[green]`, refactor, fix and infrastructure) myself.
- **Testing in the browser.** The AI drove Chrome to test the running app's edge cases.
- **This README** was drafted by the AI and edited by me.

**Decisions I made**, among others:

- Blazor; my own Azure subscription with a budget; a public repository;
- test-first, with separate red and green commits;
- cutting scope when I asked whether we were over-engineering: a simpler cache, App Service instead of Container Apps, removing code for cases ECB data cannot produce;
- serving the UI from the API;
- a required reviewer before every deployment;
- testing every edge case in a real browser, which found the bugs listed above.


## With more time

The production steps are listed in [docs/design.md](docs/design.md#10-next-steps-for-production): a scheduled job storing each day's rates as an audit trail, a commercial rate feed with the ECB as fallback, Application Insights with alerts on stale rates, and a paid plan with Always On.
