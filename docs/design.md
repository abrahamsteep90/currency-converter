# Design notes

These notes record the decisions made before building, and why. The README covers how to run, test and deploy the app.

## 1. Goal

Build an app that converts an amount from one currency to another:

- an HTTP API written in C# (.NET 10) and hosted on Azure;
- a Blazor WebAssembly frontend where the user chooses a source currency, enters an amount, chooses a target currency and sees the result.

The brief suggests one or two evenings. So the aim is a small solution that is correct about money, clearly structured, tested and deployable, rather than a large one.

## 2. Assumptions

The brief leaves these questions open. The assumption made for each:

| Question | Assumption |
|---|---|
| Where do exchange rates come from? | The European Central Bank's euro foreign exchange reference rates: free, no API key, and the original source. |
| Which currencies? | Whatever the ECB publishes on the day (30, including the euro). The list is read from the feed, not hard-coded. |
| How are results rounded? | To the target currency's minor units (2 decimal places for GBP, 0 for JPY), with exact halves rounded away from zero. |
| How fresh must rates be? | The ECB publishes once per working day, at about 16:00 CET. Rates are cached for an hour. |
| Do users sign in? | No. It is a public converter. |
| Does anything need storing? | No. There is no database. |
| Is the rate a dealing rate? | No. It is indicative, and the UI says so. The ECB publishes its reference rates for information only. |

## 3. Decisions

### 3.1 Exchange rates come from the ECB, behind an interface

The ECB publishes one small XML file each working day with the euro rate of about 30 currencies (`https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml`). The API downloads that file and derives any pair from it. A cross rate goes through the euro: GBP→USD = (USD per EUR) ÷ (GBP per EUR). One download serves every pair.

The rest of the code only knows `IExchangeRateProvider`. A commercial market-data feed could replace the ECB with one new class and a configuration change.

The list of supported currencies comes from the feed, because it changes over time: the ECB suspended the rouble in March 2022, and it no longer publishes the Bulgarian lev now that Bulgaria uses the euro. Currency names and minor units come from a small ISO 4217 table in the code.

Alternatives considered:

- **Frankfurter**, a free JSON API over the same ECB data. It is convenient, but it has no service-level commitment, and it rounds cross rates to 5 significant figures (GBP→USD on 14 December 2026: 1.2873). Computing cross rates locally keeps the precision under our control. It would make a reasonable fallback source.
- **Paid FX APIs.** They need an API key, which then needs secret storage, and they cost money, with no benefit for an indicative converter.

### 3.2 Money is `decimal`, and every rounding step follows a written rule

- All amounts and rates are `decimal`, never `double`. Binary floating point cannot represent most decimal fractions exactly.
- **The quoted rate has 6 significant figures.** Significant figures, not decimal places, because some rates are very small: 1 IDR = 0.0000421777 GBP. At 6 decimal places that would become 0.000042, and 1,000,000 IDR would convert to 42.00 GBP instead of 42.18 GBP. The ECB publishes most rates to 5 or 6 significant figures, so 6 keeps all the real precision of a cross rate.
- **Converted amount = amount × quoted rate.** The rate shown is the rate used, so the numbers on screen multiply out exactly.
- **The result is rounded to the target currency's minor units** (ISO 4217): 2 for GBP and USD, 0 for JPY, KRW and ISK.
- **Exact halves round away from zero.** 0.045 becomes 0.05. This is the rule the EU set for euro conversions (Council Regulation (EC) No 1103/97, Article 5). .NET's default, banker's rounding, would give 0.04.
- **The amount may not have more decimal places than its currency allows.** 10.555 GBP and 100.5 JPY are rejected with a clear message rather than silently rounded.

### 3.3 Requests rarely wait for the ECB

A caching decorator implements the same `IExchangeRateProvider` interface and wraps the ECB provider:

- It keeps the latest rate table in memory and refreshes it when it is more than an hour old.
- **Single-flight refresh:** when the cache expires, only one request fetches from the ECB. Concurrent requests wait for that result instead of each calling the ECB.
- **Stale-if-error:** if a refresh fails, it keeps serving the last good table for up to 24 hours after the last successful fetch, and logs a warning. Every response carries the rate date, so stale data is never hidden.
- After 24 hours without a successful fetch, the API returns `503 Service Unavailable` rather than serve rates that are too old.
- The HTTP call itself has timeouts, retries with backoff and a circuit breaker (`Microsoft.Extensions.Http.Resilience`).
- Time comes from `TimeProvider`, so tests can move the clock forward without waiting.

`IMemoryCache` and `HybridCache` were considered. Neither serves stale data when a refresh fails, and the rules above are short and easy to test on their own.

### 3.4 The API is small and uses standard error responses

- Conversion is a `GET`, because it changes nothing on the server. It can be cached, and tried by opening a link. If conversions were ever stored, or turned into quotes a customer could act on, that would be a `POST` that creates a resource.
- Errors use Problem Details (RFC 9457), with a message per field for validation errors.
- Routes are versioned (`/api/v1/...`) so the contract can change later without breaking clients.

### 3.5 The solution has clear layers and no frameworks for show

```
src/
  CurrencyConverter.Core            currencies, rates, conversion and validation rules; IExchangeRateProvider. No package references.
  CurrencyConverter.Infrastructure  the ECB client and the caching decorator. Depends on Core.
  CurrencyConverter.Contracts       HTTP request and response types, shared by the API and the UI.
  CurrencyConverter.Api             endpoints, error handling, OpenAPI, health, CORS, telemetry. Wires everything together.
  CurrencyConverter.Web             the Blazor WebAssembly UI. Depends only on Contracts.
tests/
  one test project per project with logic, each added together with its first test
```

Core depends on nothing. Infrastructure and the API depend on Core. The UI talks to the API only over HTTP. Interfaces exist where something can really be swapped: the rate source, the conversion service, and the UI's API client.

Not used, because nothing here needs them: MediatR, AutoMapper, repositories, CQRS.

### 3.6 The frontend is Blazor WebAssembly

It runs entirely in the browser and is served as static files. The whole solution stays in one language. The UI and the API share the request and response types from `CurrencyConverter.Contracts`, so they cannot drift apart. Component tests use bUnit, in the same xUnit setup as everything else.

The UI does no money arithmetic. The API is the single source of truth for conversions.

### 3.7 Azure hosting is small, cheap and has no stored secrets

| Need | Azure resource | Why |
|---|---|---|
| Run the API | Container Apps (Consumption plan) | Containers without running a Kubernetes cluster; per-second billing; health probes; can scale to zero. |
| Store the image | Container Registry (Basic) | The app pulls the image with a user-assigned managed identity, so there are no registry passwords. |
| Serve the UI | Static Web Apps (Free) | Static files on a global network, with HTTPS. |
| Telemetry | Application Insights | Requests, dependencies and errors, through OpenTelemetry. |
| Describe it all | Bicep | Infrastructure as code, reviewed like any other code. |
| Deploy | GitHub Actions with OIDC | GitHub exchanges a short-lived token with Azure, so no Azure password is stored in GitHub. |

Considered and not chosen:

- **AKS:** a whole cluster to run and patch, for one stateless API.
- **Azure Functions:** cold starts, and the in-memory rate cache is lost whenever an instance is recycled.
- **App Service:** a good, simpler option. Container Apps was preferred for per-second billing and the container workflow.
- **Key Vault:** there are no secrets to store. A paid rate feed's API key would go there, read with a managed identity.

The container image is built by the .NET SDK (`dotnet publish -t:PublishContainer`), so there is no Dockerfile. It runs as a non-root user.

### 3.8 .NET 10

.NET 10 is the current long-term-support release. It is what most teams run, and every Azure service and library used here supports it.

## 4. Architecture

```
Browser ──► Azure Static Web Apps (Blazor WebAssembly UI)
   │  HTTPS /api/v1/...   (CORS allows only the UI's origin)
   ▼
Azure Container Apps ── ASP.NET Core API ──► ECB daily rates (XML)
   │                    in-memory cache: fresh for 1 h, stale-if-error for 24 h
   └──► Application Insights

GitHub Actions ──(OIDC)──► Container Registry · Container Apps · Static Web Apps   (infrastructure in Bicep)
```

## 5. API contract

```
GET /api/v1/currencies
200  [ { "code": "GBP", "name": "Pound sterling", "minorUnits": 2 }, ... ]

GET /api/v1/convert?from=GBP&to=USD&amount=100
200  {
       "from": "GBP",
       "to": "USD",
       "amount": 100.00,
       "convertedAmount": 128.73,
       "rate": 1.28732,
       "rateDate": "2026-12-14",
       "source": "European Central Bank reference rates"
     }
400  application/problem+json, with field errors
503  application/problem+json, when no usable rates are available

GET /health                    health probe for the platform
GET /openapi/v1.json           OpenAPI description
```

### Validation rules

- `from` and `to` are three letters (any case) and must be in the current rate table.
- `amount` is greater than 0 and at most 1,000,000,000,000.
- `amount` has no more decimal places than the source currency's minor units.
- Converting a currency to itself returns the same amount, at a rate of 1.
- All the errors in a request are reported together.

### Worked examples

These use the ECB rates of 14 December 2026 (EUR→USD 1.0754, EUR→GBP 0.83538, EUR→JPY 174.07, EUR→IDR 19806.18). They are also unit tests.

| Conversion | Quoted rate | Result | Shows |
|---|---|---|---|
| 100 GBP → USD | 1.28732 | 128.73 USD | a cross rate through the euro |
| 100 GBP → JPY | 208.372 | 20,837 JPY | a currency with no minor units |
| 1,000,000 IDR → GBP | 0.0000421777 | 42.18 GBP | why the rate uses significant figures |
| 0.03 at a rate of 1.5 | 1.5 | 0.05 | exact halves round away from zero |

## 6. Testing

| Project | Kind | Covers |
|---|---|---|
| Core.Tests | unit | the worked examples, same-currency conversion, every validation rule, significant-figure rounding edge cases |
| Infrastructure.Tests | unit, with fakes | parsing a saved ECB file, malformed responses and HTTP failures; the cache: fresh hits, hourly refresh, a single ECB call under concurrent requests, stale-if-error and its 24-hour limit (with `FakeTimeProvider`) |
| Api.Tests | integration | the real API in memory (`WebApplicationFactory`), with only the rate source replaced: response shapes, 400 and 503 Problem Details, CORS |
| Web.Tests | component | the UI with bUnit: currency lists, showing a result, showing errors, swapping currencies, clearing a result that no longer matches the inputs |

Tools: xUnit v3 on Microsoft.Testing.Platform, plain `Assert`, and hand-written fakes instead of a mocking library. CI fails if a test project runs zero tests.

## 7. Deployment, cost and limits

Everything lives in one resource group in UK South. (Static Web Apps serves its files from a global network, so its own region matters little.)

Approximate cost at list prices, for 10 days:

- Container Apps, one small replica kept running: £0.35–£2;
- Container Registry Basic: £1.27;
- Static Web Apps Free, and Application Insights within its free allowance: £0.

That is about £2–4 in total. Guard rails: a £10 budget alert on the resource group, at most one API replica, a daily log cap, and deleting the resource group afterwards.

## 8. Way of working

- Behaviour is built test-first, and the history shows it: a commit with the failing test (`[red]`), a commit that makes it pass (`[green]`), and a refactor commit when there is something worth tidying. Only green states are pushed, so every CI run on `main` builds a passing commit.
- Set-up, configuration, CI, infrastructure and documentation are ordinary commits.
- AI (Claude Code) is used throughout. Every AI-assisted commit has a `Co-Authored-By` trailer, and the README describes where and how AI was used.

## 9. Out of scope

- Sign-in and user accounts: not needed for a public, read-only converter.
- A database and conversion history: nothing needs storing.
- Historical rates and charts: the ECB publishes them, but the brief asks for a conversion.
- API Management, Front Door, Redis and multiple regions: valuable at scale, unnecessary here.

## 10. Next steps for production

- Separate fetching rates from serving them. A scheduled job would store each day's table, giving an audit trail of exactly which rates every conversion used, and one consistent snapshot across instances.
- Use a commercial rates feed with a service-level agreement, and keep the ECB as a fallback.
- Put Front Door with a web application firewall in front, and do per-client rate limiting there.
- Alert on errors, latency and stale rates.
