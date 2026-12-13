# lab-dotnet-testing

A discount rule, the unit tests that can prove it, and the HTTP host those tests never start.

.NET 10. HTTP on port **5044**. Swagger UI in Development: [http://localhost:5044/swagger](http://localhost:5044/swagger).

The host clock is fixed at 11:00. A valid order is 10 percent off. The unit tests pass their own clock, so noon does not depend on the machine.

## Run

```powershell
dotnet test
dotnet run --project src/LabDotnetTesting.Api
```

Open `LabDotnetTesting.slnx` and start the `http` profile. The OpenAPI document is `/openapi/v1.json`. Swagger is not registered outside Development.

`dotnet test --filter DiscountTests` does not listen on a port. The filter matches by name, so it runs `DiscountTests` and `TimeProviderDiscountTests`, and neither builds the host. `dotnet test --filter OrderEndpointTests` boots the API in memory.

## What each suite owns

```mermaid
flowchart TD
    unit[DiscountTests]
    fake[TimeProviderDiscountTests]
    rule[DiscountRule]
    clock[Moq clock double]
    provider[FakeTimeProvider]
    http[OrderEndpointTests]
    contract[OpenApiContractTests]
    host[WebApplicationFactory]
    unit --> clock --> rule
    fake --> provider --> rule
    http --> host --> rule
    contract --> host
```

| Suite | Host | Clock |
| --- | --- | --- |
| `DiscountTests` | None | Moq double of `IClock` |
| `TimeProviderDiscountTests` | None | `FakeTimeProvider` |
| `OrderEndpointTests` | In memory | The registered `FixedClock`, or a test override |
| `OpenApiContractTests` | In memory | Not used |

## Tests

| Test | What it proves | Command |
| --- | --- | --- |
| `DiscountTests.AppliesTenPercentBeforeNoon` | 100 at 11:00 becomes 90. The clock is a Moq double. The rule is real. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.DiscountTests.AppliesTenPercentBeforeNoon"` |
| `DiscountTests.NoDiscountAfterNoon` | 100 at 13:00 stays 100. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.DiscountTests.NoDiscountAfterNoon"` |
| `DiscountTests.NoonBoundary` | 11:59 is 90. 12:00 and 12:01 are 100. Noon itself has no discount. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.DiscountTests.NoonBoundary"` |
| `DiscountTests.HourIsReadInTheClockOffset` | The same instant, 14:30 UTC, is 90 at offset -03:00 (11:30) and 100 at UTC. The rule reads the hour in the offset the clock returns. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.DiscountTests.HourIsReadInTheClockOffset"` |
| `TimeProviderDiscountTests.AppliesTenPercentBeforeNoon` | 100 at 11:00 becomes 90 through the `TimeProvider` overload. No mock. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.TimeProviderDiscountTests.AppliesTenPercentBeforeNoon"` |
| `TimeProviderDiscountTests.AdvancePastNoonRemovesDiscount` | 90 at 11:59. `Advance` one minute. 100 at 12:00. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.TimeProviderDiscountTests.AdvancePastNoonRemovesDiscount"` |
| `TimeProviderDiscountTests.ClockAdapterReadsTheProviderOnEveryCall` | `TimeProviderClock` is an `IClock` that reads the provider on each call, so advancing the fake changes the next total. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.TimeProviderDiscountTests.ClockAdapterReadsTheProviderOnEveryCall"` |
| `OrderEndpointTests.MissingCustomerIs400` | `POST /orders` without a customer is 400. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.OrderEndpointTests.MissingCustomerIs400"` |
| `OrderEndpointTests.PricedOrder` | The same 90, through model binding and the registered clock. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.OrderEndpointTests.PricedOrder"` |
| `OrderEndpointTests.ClockReplacedAfterNoon` | `WithWebHostBuilder` and `ConfigureTestServices` swap the registered clock for one at 13:00. Over HTTP, 100 stays 100. The rule, binding and pipeline stay real. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.OrderEndpointTests.ClockReplacedAfterNoon"` |
| `OrderEndpointTests.MissingClock` | A host that does not register `IClock` returns 500. `DiscountTests` does not build that host. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.OrderEndpointTests.MissingClock"` |
| `OrderEndpointTests.MissingClockIsProblemDetails` | In Development, that 500 is `application/problem+json` with status 500, and the body has no exception type and no stack trace. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.OrderEndpointTests.MissingClockIsProblemDetails"` |
| `OrderEndpointTests.MissingClockIsProblemDetailsInProduction` | The same host in the Production environment also answers problem details with status 500 and no exception detail. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.OrderEndpointTests.MissingClockIsProblemDetailsInProduction"` |
| `OrderEndpointTests.Swagger_ui_is_available_in_development` | The test host runs in Development, so `/swagger/index.html` is 200. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.OrderEndpointTests.Swagger_ui_is_available_in_development"` |
| `OpenApiContractTests.PostOrdersDeclares200And400` | `/openapi/v1.json` declares 200 and 400 for `POST /orders`. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.OpenApiContractTests.PostOrdersDeclares200And400"` |
| `OpenApiContractTests.OrderRequestSchemaHasCustomerAndAmount` | The request schema has `customer` and `amount`, both required. | `dotnet test --filter "FullyQualifiedName=LabDotnetTesting.Tests.OpenApiContractTests.OrderRequestSchemaHasCustomerAndAmount"` |

`FullyQualifiedName=` runs one test, with every case of a theory. A bare `--filter Name` is a contains match on the full name: `--filter DiscountTests` also runs `TimeProviderDiscountTests`, and `--filter OrderEndpointTests.MissingClock` also runs `MissingClockIsProblemDetails` and `MissingClockIsProblemDetailsInProduction`.

The double answers one question: what time is it. It does not return the total. A mock of `DiscountRule` would stay green after the rule was deleted.

## Concepts

### Noon boundary

The rule is `clock.Now.Hour < 12`. At 12:00 the hour is 12, so **noon has no discount**. "Before noon" means up to 11:59:59.9999999. `NoonBoundary` pins that, so a change to `<= 12` fails a test instead of discounting the whole 12 o'clock hour.

`Hour` is the hour in the offset of the `DateTimeOffset`, not in UTC. A clock that returns local time with an offset decides the discount in that offset. The host clock returns UTC.

- **Production failure (Hypothetical):** a server clock moves from UTC to local time, or the reverse. The rule still compiles and the before/after-noon tests stay green at 11:00 and 13:00, but real customers lose or gain the discount for a few hours each day. `HourIsReadInTheClockOffset` makes the dependency on the offset visible.
- **Don't say:** "the test at 11:00 proves the noon rule". It proves 11:00. The edge is 12:00.

### Replacing one neighbor in the host

`ClockReplacedAfterNoon` calls `factory.WithWebHostBuilder(...)` and, inside `ConfigureTestServices`, removes the `IClock` registration and adds a `FixedClock` at 13:00. `ConfigureTestServices` runs after `Program.cs` registered its services, so the test registration wins. Only the clock is a double. Routing, binding, `DiscountRule` and serialization are the production ones.

- **Production failure (Hypothetical):** an override that only adds a second `IClock` without removing the first still works, because the last registration wins for a single resolve. Code that resolves `IEnumerable<IClock>` would see both. `RemoveAll` keeps the test host shaped like production.
- **Don't say:** "an integration test with a test double is a unit test". The host, the pipeline and the rule still run.

### OpenAPI contract test

`OpenApiContractTests` reads `/openapi/v1.json` from the in-memory host. It checks that `POST /orders` declares 200 and 400, and that the request schema has `customer` and `amount` as required. The request body is nullable, so .NET 10 writes the schema as `oneOf` with `null` and a `$ref`. The test follows the `$ref`.

What it catches: a removed `.ProducesValidationProblem`, a renamed `OrderRequest` property, or a field that leaves the request record. Any of those changes what a generated client expects.

What it does not catch: whether the endpoint really returns what the document says. The document is built from metadata, not from responses. `MissingCustomerIs400` checks the 400 over HTTP. It also ignores the response schema, the declared 500, new fields and changed descriptions. The document is only mapped in Development, so this test depends on the test host running in Development.

- **Production failure (Hypothetical):** a property rename in `OrderRequest` deploys, and a client generated from the old document keeps sending `customer` while the server reads another name. The contract test fails in the test run instead.
- **Don't say:** "the OpenAPI test proves the API returns 400". It proves the document says so.

### `TimeProvider` or a Moq double

**Lab practice.** This section shows `TimeProvider` in a small example. The host does not use it.

`DiscountRule.Total(decimal, TimeProvider)` wraps the provider in `TimeProviderClock`, an `IClock` that calls `GetUtcNow()` on every read. The rule itself does not change. `TimeProviderDiscountTests` uses `FakeTimeProvider` from `Microsoft.Extensions.TimeProvider.Testing` and moves time with `Advance`.

Prefer `TimeProvider` when the code is new or already uses .NET 8+ APIs that take one (timers, `Task.Delay`, `PeriodicTimer`, caches): it is the framework type, it needs no custom interface, and `FakeTimeProvider` also drives timers. Keep a Moq double when the code already depends on an interface like `IClock`, or when the test must verify the interaction itself (how many times the clock was read). Both examples stay in the lab.

- **Production failure (Hypothetical):** code calls `DateTimeOffset.UtcNow` directly next to a `TimeProvider`, so a test advances the fake clock and half the logic does not move. The test stays green at fixed times and fails only around a boundary.
- **Don't say:** "`FakeTimeProvider` is a mock". It is a fake with real behavior: it keeps time and runs timers when you advance it.

### The 500 when the clock is missing

When `IClock` is not registered, minimal APIs cannot infer the `clock` parameter. Endpoints are built on the first request, so every request fails, including `/health`. `Program.cs` calls `app.UseRouting()` after `app.UseExceptionHandler()` so that failure goes through the exception handler and becomes a problem details 500. A client whose `Accept` header does not allow JSON, such as `text/html` alone, still gets the 500 with an empty body.

- **Production failure (Observed, in this lab):** before that line, `WebApplication` added routing at the start of the pipeline, ahead of the exception handler. With `Lab:Clock` = `missing` on Kestrel, Production answered a 500 with an empty body and no content type. Development answered from the developer exception page: `application/problem+json` with the exception type and the full stack trace, or an HTML page for a client that accepts `text/html`. The declared `ProducesProblem(500)` was not true in Production, and Development exposed internals. `MissingClockIsProblemDetails` covers Development and `MissingClockIsProblemDetailsInProduction` covers Production. Both fail if the line is removed. In the in-memory host, the Production case fails with the exception itself, because `TestServer` rethrows what the pipeline does not handle instead of writing an empty 500.
- **Don't say:** "`UseExceptionHandler` catches everything". It catches what runs after it in the pipeline.

## Request

`POST /orders`

```json
{ "customer": "Ada", "amount": 100 }
```

| Body | Status | Total |
| --- | --- | --- |
| Customer and a positive amount | 200 | 90 while the host clock is 11:00 |
| Missing customer | 400 | |
| Host built with `Lab:Clock` = `missing` | 500 problem details | The rule does not run |

The running API does not use `missing`. That value exists so the integration test can build the broken host on purpose.

## Endpoints

| Method | Path | Result |
| --- | --- | --- |
| GET | `/health` | 200 liveness. 500 when the clock was not registered, because no endpoint can be built. |
| POST | `/orders` | Priced order, 400, or 500 when the clock was not registered. |

## Configuration

`Lab:Clock` defaults to `fixed`. Any value other than `missing` registers a clock at 11:00 UTC on 1 June 2026. The host does not register `TimeProvider`. The `TimeProvider` overload is shown by the unit tests only.

---

I hope the split between the rule and the host in this repository helps you notice what a green unit suite did not run.

Sevann Radhak
