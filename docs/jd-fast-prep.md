# Fast-Paced JD Test & Interview Prep Guide

Mapped directly to the files in this repo so you can revise quickly before your online test and machine test.

---

## 1. C# + .NET 8 Basics (Highest Priority for Tests)

### Concepts Frequently Tested
- **`async` / `await` & `CancellationToken`**: Always `await` I/O (`ToListAsync`, `SaveChangesAsync`, `SendAsync`) and never block with `.Result` or `.Wait()` inside ASP.NET Core requests. See [ContactsController.cs](../src/CrmApi/Controllers/ContactsController.cs).
- **DI Lifetimes (`AddSingleton`, `AddScoped`, `AddTransient`)**:
  - `CrmDbContext` is **Scoped** (one instance per HTTP request).
  - Never inject a Scoped service directly into a Singleton (captive dependency bug). Notice how [CrmSoapService.cs](../src/CrmApi/Soap/CrmSoapService.cs) injects `IServiceScopeFactory` and calls `_scopeFactory.CreateScope()` per SOAP operation.
- **LINQ Essentials**:
  - `Where()` / `Select()` build deferred queries (translated to SQL by EF Core).
  - `FirstOrDefaultAsync()` returns `null` if not found; `SingleOrDefaultAsync()` throws if >1 match.
  - `AsNoTracking()` skips change-tracker overhead on read-only `GET` endpoints.
  - `Include(c => c.Account)` performs an eager SQL `LEFT JOIN` to load navigation properties.
- **ASP.NET Core REST Status Codes**:
  - `200 OK` (`Ok(dto)`), `201 Created` (`CreatedAtAction(...)`), `204 NoContent` (`NoContent()` on DELETE), `400 BadRequest`, `404 NotFound`, `409 Conflict` (duplicate email).
- **Records vs Classes**: DTO responses use C# `record` types (`ContactDto`, `DealDto`) for concise immutable value semantics; request/entity models use classes with `[Required]`, `[MaxLength]`, `[EmailAddress]`, `[Range]` data annotations.

### Quick Machine-Test Drills (Practice Implementing From Memory)
1. **Group & Aggregate in LINQ**: Given `List<Deal>`, compute total `ClosedWon` amount per `AccountId` ordered descending (`deals.Where(d => d.Stage == "ClosedWon").GroupBy(d => d.AccountId).Select(...)`).
2. **Idempotent Upsert**: Match on `ExternalId` first, fall back to normalized `Email.ToLowerInvariant()`, create if missing, update fields + `UpdatedAt = DateTime.UtcNow` if present.
3. **xUnit**: Know `[Fact]` (single case), `[Theory]` + `[InlineData(...)]` (parameterized cases), `Assert.Equal`, `Assert.Contains`, `Assert.ThrowsAsync<T>`.

---

## 2. jQuery + Ajax

Inspect [src/Web/js/app.js](../src/Web/js/app.js) line by line — these 4 patterns appear in almost every jQuery machine test:

1. **DOM Ready**: `$(function () { ... });` (shorthand for `$(document).ready(...)`).
2. **Preventing Page Reload on Forms**:
   ```javascript
   $("#contact-form").on("submit", function (e) {
     e.preventDefault();
     // send $.ajax(...)
   });
   ```
3. **Event Delegation for Dynamic Table Rows** (classic test trap!):
   ```javascript
   // WRONG: buttons added later via .html() won't have click handlers!
   $(".btn-delete").on("click", ...);

   // RIGHT: attach listener to static parent #contacts-tbody
   $("#contacts-tbody").on("click", ".btn-delete", function () {
     const id = $(this).data("id");
   });
   ```
4. **JSON `$.ajax` vs SOAP XML `$.ajax`**:
   - JSON REST: `contentType: "application/json"`, `data: JSON.stringify(payload)`, `dataType: "json"`.
   - SOAP XML: `contentType: "text/xml; charset=utf-8"`, `headers: { SOAPAction: '"..."' }`, `data: xmlEnvelope`, `dataType: "text"`.

---

## 3. REST & SOAP Integration

| Dimension | REST (`Controllers/`) | SOAP (`Soap/CrmSoapService.cs`) |
| --- | --- | --- |
| Contract | Implicit / OpenAPI (`Swagger`) | Strict WSDL (`?wsdl`) + XSD types |
| Payload | Lightweight JSON | XML Envelope (`<soapenv:Envelope><soapenv:Body>`) |
| Verbs | HTTP methods (`GET`, `POST`, `PUT`, `DELETE`) | Always `POST` + `SOAPAction` header |
| Errors | HTTP status codes (`400`, `404`, `409`) | HTTP `500` + `<Fault>` (`FaultException`) |

**Connector Pattern** (see [CrmSyncService.cs](../src/Connector/Services/CrmSyncService.cs)):
- Fetch external source (`ExternalUsersClient` via typed `HttpClient`)
- Transform/split fields (`SplitFullName`)
- Upsert parent entity first (`Account`) to obtain foreign key `AccountId`, then upsert child (`Contact`)
- Record run outcome in `SyncLogs` for observability.

---

## 4. SQL Practice (Joins & Window Functions)

Review [db/schema.sql](../db/schema.sql) and [db/queries.sql](../db/queries.sql):

- **`INNER JOIN` vs `LEFT JOIN`**: Keep filter conditions on the nullable right-hand table inside the `ON` clause (`LEFT JOIN Deals d ON d.AccountId = a.Id AND d.Stage = 'ClosedWon'`), NOT in `WHERE` (which silently turns `LEFT JOIN` into `INNER JOIN`!).
- **`WHERE` vs `HAVING`**: `WHERE` filters rows *before* grouping; `HAVING` filters groups *after* `GROUP BY` aggregates.
- **Ranking Functions** (for amounts `100, 100, 80`):
  - `ROW_NUMBER()`: `1, 2, 3` (always unique)
  - `RANK()`: `1, 1, 3` (leaves gap after ties)
  - `DENSE_RANK()`: `1, 1, 2` (no gaps)
- **Window Aggregations**: `SUM(Amount) OVER (PARTITION BY AccountId)` computes the account total on every row *without* collapsing rows like `GROUP BY`.
- **Running Totals & `LAG()`**: `SUM(Amount) OVER (ORDER BY CloseDate)` accumulates revenue chronologically; `LAG(Amount, 1, Amount) OVER (ORDER BY CloseDate)` compares each deal to the previous deal.

---

## 5. CRM / Low-Code Awareness (2–3 Hour Salesforce Trailhead Checklist)

If you spend 2–3 hours on Trailhead before interviewing, focus only on:
1. **Standard Objects & Relationships**: `Account` (1) -> `Contact` (many) and `Account` (1) -> `Opportunity` (our `Deal`), plus `Lead` conversion -> `Account + Contact + Opportunity`.
2. **External IDs & Upsert**: Salesforce uses custom fields marked **External ID** so external connectors can call `UPSERT` without duplicate records — identical to `ExternalId` + `/api/contacts/upsert` in this repo.
3. **Platform Integration Options**: REST API (JSON), SOAP API (Enterprise/Partner WSDL), Platform Events / Outbound Messages, and low-code **Flow** triggers.
