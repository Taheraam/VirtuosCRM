# crm-connector-lab

A compact, full-stack CRM mini-application and external REST-to-CRM connector built with **C# / .NET 8**, **ASP.NET Core Web API**, **Entity Framework Core (SQLite / SQL Server)**, **CoreWCF SOAP**, **jQuery + Ajax**, **SQL analytical queries**, and **xUnit** integration tests.

Designed to mirror real-world CRM integration workflows: ingesting records from external REST APIs, mapping Accounts and Contacts idempotently, exposing both REST JSON and legacy SOAP XML endpoints, and managing records without page reloads.

---

## JD Skills Coverage

| Area | Implemented In | What It Proves |
| --- | --- | --- |
| **C# / .NET 8** | [src/CrmApi](src/CrmApi), [src/Connector](src/Connector) | ASP.NET Core controllers, DTOs, DI lifetimes, `HttpClient`, `async/await`, LINQ |
| **EF Core + SQL** | [CrmDbContext.cs](src/CrmApi/Data/CrmDbContext.cs), [db/](db) | Code-first relationships, unique filtered indexes, SQLite/SQL Server toggle, 3NF DDL, window functions |
| **jQuery / Ajax** | [src/Web/js/app.js](src/Web/js/app.js) | `$.ajax` CRUD (`GET`/`POST`/`PUT`/`DELETE`), delegated event handlers, live search, zero page reloads, raw SOAP XML tester |
| **REST & SOAP** | [ContactsController.cs](src/CrmApi/Controllers/ContactsController.cs), [CrmSoapService.cs](src/CrmApi/Soap/CrmSoapService.cs) | Idempotent `/upsert` REST endpoints, `CoreWCF` SOAP 1.1 service + `?wsdl`, external API connector |
| **Testing & CI** | [tests/CrmConnector.Tests](tests/CrmConnector.Tests), [ci.yml](.github/workflows/ci.yml) | xUnit integration tests with `WebApplicationFactory<Program>` + mocked `HttpMessageHandler`, GitHub Actions CI |

---

## Data Model (ER Diagram)

```mermaid
erDiagram
    ACCOUNTS ||--o{ CONTACTS : "has"
    ACCOUNTS ||--o{ DEALS : "owns"
    CONTACTS ||--o{ DEALS : "primary contact"

    ACCOUNTS {
        int Id PK
        string Name
        string Industry
        string Website
        string City
        string ExternalId UK
        datetime CreatedAt
    }

    CONTACTS {
        int Id PK
        int AccountId FK
        string FirstName
        string LastName
        string Email UK
        string Phone
        string JobTitle
        string Source
        string ExternalId UK
        datetime CreatedAt
        datetime UpdatedAt
    }

    DEALS {
        int Id PK
        int AccountId FK
        int ContactId FK
        string Title
        decimal Amount
        string Stage
        datetime CloseDate
        datetime CreatedAt
    }

    SYNCLOGS {
        int Id PK
        string SourceSystem
        int RecordsFetched
        int RecordsUpserted
        string Status
        string Message
        datetime SyncedAt
    }
```

---

## Repository Structure

```text
.
├── README.md
├── crm-connector-lab.sln
├── .github/workflows/ci.yml      # dotnet restore + build + xUnit test
├── db/
│   ├── schema.sql                # 3NF DDL + constraints + indexes (SQLite / T-SQL notes)
│   └── queries.sql               # JOINs, GROUP BY/HAVING, CTEs, ROW_NUMBER, DENSE_RANK, SUM OVER, LAG
├── docs/
│   └── jd-fast-prep.md           # Fast-paced study & machine-test prep guide
├── src/
│   ├── CrmApi/                   # ASP.NET Core 8 Web API + CoreWCF SOAP + EF Core
│   │   ├── Controllers/          # AccountsController, ContactsController, DealsController, SyncLogsController
│   │   ├── Data/                 # CrmDbContext, DbSeeder
│   │   ├── Dtos/                 # Request & Response DTOs
│   │   ├── Models/               # Account, Contact, Deal, SyncLog
│   │   └── Soap/                 # ICrmSoapService, CrmSoapService (/soap/CrmService.svc)
│   ├── Connector/                # Console sync worker: JSONPlaceholder REST -> CrmApi REST + SOAP check
│   └── Web/                      # HTML + CSS + jQuery/Ajax SPA frontend (served at / or standalone)
└── tests/
    └── CrmConnector.Tests/       # xUnit REST, SOAP, and Connector integration tests
```

---

## How to Run Locally

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### 1. Run all automated tests
```bash
dotnet test crm-connector-lab.sln
```

### 2. Start the CRM API + Web UI
```bash
dotnet run --project src/CrmApi
```
Once running on `http://localhost:5080`:
- **jQuery CRM UI:** `http://localhost:5080/`
- **Swagger UI:** `http://localhost:5080/swagger`
- **SOAP WSDL:** `http://localhost:5080/soap/CrmService.svc?wsdl`

> **Note on SQL Server:** SQLite (`crm.db`) is enabled by default for zero-config execution. To target SQL Server / LocalDB, set `"DatabaseProvider": "SqlServer"` and update `"ConnectionStrings:SqlServer"` in `src/CrmApi/appsettings.json`.

### 3. Run the External REST -> CRM Connector (in a second terminal)
```bash
dotnet run --project src/Connector
```
The connector pulls users from `https://jsonplaceholder.typicode.com/users`, upserts their company as an `Account` (`POST /api/accounts/upsert`), upserts each person as a `Contact` (`POST /api/contacts/upsert`), verifies SOAP retrieval (`POST /soap/CrmService.svc`), and writes an entry to `SyncLogs`. Re-running it is idempotent via `ExternalId`.

---

## REST & SOAP Endpoints

| Protocol | Endpoint | Purpose |
| --- | --- | --- |
| REST | `GET /api/contacts?search=&accountId=` | List/filter contacts with account names |
| REST | `POST /api/contacts` | Create a contact (`409` on duplicate email) |
| REST | `PUT /api/contacts/{id}` | Update a contact |
| REST | `DELETE /api/contacts/{id}` | Delete a contact |
| REST | `POST /api/contacts/upsert` | Idempotent upsert by `ExternalId` or `Email` |
| REST | `GET/POST/PUT/DELETE /api/deals` | Deal pipeline CRUD + stage transitions |
| REST | `GET/POST /api/accounts` & `/api/accounts/upsert` | Account lookup & connector upsert |
| REST | `GET/POST /api/synclogs` | Connector sync audit trail |
| SOAP | `GET /soap/CrmService.svc?wsdl` | CoreWCF WSDL metadata |
| SOAP | `POST /soap/CrmService.svc` | `GetContactById`, `GetAccountPipelineSummary`, `UpsertContact` |

---

## Screenshots

- Contacts CRUD (`$.ajax`), Deals Pipeline, and the CoreWCF SOAP XML Inspector are available at `http://localhost:5080/` immediately after starting `src/CrmApi`.
