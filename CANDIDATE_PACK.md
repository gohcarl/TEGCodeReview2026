# Senior .NET Developer: Code Review Exercise

All companies, venues, artists, people and contact details in this exercise are fictional.

---

## 1. Scenario brief

You've joined the platform team of a ticketing company that sells concert, theatre and comedy tickets across Australia. Prices are in Australian dollars (AUD) and include GST.

When a customer chooses tickets, the system picks the best available seats for the ticket type they want and places a temporary hold on them, so nobody else can buy those seats while the customer pays. A hold lasts 10 minutes. If the customer doesn't pay in time, the seats should go back on sale. Payment is handled by a separate service and isn't part of this exercise.

Most of the time, traffic is modest. During a hot on-sale, such as a popular tour opening at 10am on a weekday, tens of thousands of customers arrive at once and thousands of tickets for a single event can sell within one minute. Customers on mobile networks retry requests, tap buttons twice, or abandon their basket part-way through. Event details and prices are maintained in a separate back-office system and can change during an on-sale.

A teammate has raised a pull request that adds the first version of the basket hold API, and has asked you to review it before it merges. Their PR description is below, and the full code is in this repository.

Some context to save you time:

- Authentication and authorisation are handled by the platform's edge gateway and are out of scope for this PR.
- SQLite is a local stand-in. In production, several instances of this service run behind a load balancer against a shared relational database.
- The code targets .NET 10.

---

## 2. The pull request

### PR description (written by the author)

> **Basket holds (v1)**
>
> This adds `POST /api/v1/baskets/{basketId}/holds`, which picks the best available seats for a ticket type, holds them for 10 minutes and returns the price.
>
> - Customers can enter a promo code. The discount is shown with the hold, and the quoted total is stored on the hold so that checkout charges exactly what the customer saw.
> - Event details and prices are cached in memory to keep load off the database during on-sales.
> - A background worker releases expired holds every 30 seconds.
> - Request validation uses data annotations on the request DTO.
> - The customer's email is stored on the basket so the notifications service can send a reminder before the hold expires.
> - In Development, the OpenAPI document is published at `/openapi/v1.json`, with a Scalar API reference at `/scalar`.
> - Unit tests cover hold placement (including concurrent demand) and pricing.
>
> I tested it locally with Scalar and the `.http` file, and all tests pass.

### Repository layout

| Path | What it contains |
|---|---|
| `TEGCodeReview/Program.cs` | Service registration, middleware, OpenAPI and Scalar, and the hold endpoint |
| `TEGCodeReview/Models/` | EF Core entities: `Event`, `TicketType`, `Seat`, `Hold`, `HoldSeat`, `Basket`, `DiscountRule` |
| `TEGCodeReview/Contracts/HoldContracts.cs` | Request and response DTOs |
| `TEGCodeReview/Services/HoldService.cs` | Places holds on seats |
| `TEGCodeReview/Services/PricingService.cs` | Promo code lookup and the price summary for a hold (discount, booking fee and GST) |
| `TEGCodeReview/Services/HoldExpiryWorker.cs` | Background worker that expires holds |
| `TEGCodeReview/Caching/` | Singleton event catalogue cache |
| `TEGCodeReview/Data/` | `DbContext` and the seed data loader |
| `TEGCodeReview/SeedData/` | Mock data: `events.json`, `inventory.json` and `promotions.json` |
| `TEGCodeReview/TEGCodeReview.http` | A sample request |
| `TEGCodeReview.Tests/` | xUnit tests |

### Running it (optional)

You need the .NET 10 SDK.

```bash
dotnet test TEGCodeReview.Tests/TEGCodeReview.Tests.csproj
```

```bash
dotnet run --project TEGCodeReview
```

The API listens on `http://localhost:5246`. Open `http://localhost:5246/scalar` to browse the API and send requests. When it starts in Development, it recreates a local SQLite database (`ticketing.db`) from `SeedData/`.

Seeded events (IDs are assigned in this order):

| Event ID | Event | Ticket type IDs (price in AUD, seats) |
|---|---|---|
| 1 | The Velvet Wombats - Burrow Tour 2027 (Sydney) | 1 Platinum ($289.90, 80), 2 A Reserve ($169.90, 400), 3 B Reserve ($119.90, 300) |
| 2 | Coral Sea Symphony - Summer Proms (Brisbane) | 4 Stalls ($95.00, 288), 5 Balcony ($69.00, 120) |
| 3 | Neon Galah - Live at the Pavilion (Melbourne) | 6 Floor ($139.90, 300), 7 Tier 1 ($109.90, 168) |
| 4 | Late Night Comedy Showcase (Perth) | 8 General ($45.00, 24) |

Promo codes are in `SeedData/promotions.json`. Use only the fake test values in the `.http` file.

---

## 3. Your task

Review this pull request as you would a real one from a teammate, before it merges. You can run the code and tests, but you don't have to.

Please provide:

1. **Findings**, ranked by severity (Critical, High, Medium, Low). Give the file and line for each, plus a short justification of its impact.
2. **A proposed fix for your top three issues**, with code where it helps.
3. **How you'd verify each of those fixes** with a test.
4. **Anything you'd want to discuss with the author** before approving.

There's no single correct list, and we don't expect you to find everything. Clear reasoning and sensible prioritisation matter more than the number of findings. Plain text or Markdown is fine. Please spend no more than 60 minutes.
