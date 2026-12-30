\# Appointment Booking System



A backend system for booking appointments with service providers. It prevents overlapping bookings, respects each provider's working hours and time zone, enforces valid status changes, and keeps a full audit history of every appointment.



Built with ASP.NET Core and Clean Architecture, and covered by 44 automated tests (unit and integration).



\## Features



\- Book, confirm, reschedule and cancel appointments

\- \*\*Overlap detection\*\*: a new appointment may start exactly when another one ends, but never inside it

\- \*\*Working hours\*\* per provider, with day-off and special-date exceptions, checked in the provider's own time zone

\- \*\*Status state machine\*\*: only legal changes are allowed (for example a cancelled appointment cannot be confirmed)

\- \*\*Audit history\*\*: every status change and reschedule is recorded

\- \*\*No double booking\*\*: simultaneous requests for the same slot are serialized with a per-provider lock

\- Read endpoints backed by a SQL View, with filtering and paging

\- Background job that completes expired appointments automatically

\- Consistent error responses (ProblemDetails) with correct HTTP status codes



\## Tech Stack



\- ASP.NET Core Web API (.NET 9)

\- Entity Framework Core 9 + SQL Server

\- xUnit + Moq (unit tests), real SQL Server LocalDB (integration tests)

\- Scalar (interactive API documentation)

\- Git Flow (main / develop / feature branches, Pull Requests)



\## Architecture



```

Booking.Domain           Entities, enums, domain exceptions (no dependencies)

Booking.Application      Interfaces, DTOs, AppointmentService (depends on Domain)

Booking.Infrastructure   DbContext, EF configurations, migrations, repositories (depends on Application)

Booking.API              Controllers, exception handler, background worker (depends on Application, Infrastructure)

Booking.UnitTests        xUnit + Moq, no database

Booking.IntegrationTests Tests against a real SQL Server (LocalDB) database

```



Dependencies point inward. The Application layer defines interfaces such as `IUnitOfWork`, and Infrastructure implements them. This keeps the business rules independent from the database and easy to unit test.



\## Key Design Decisions



| Topic | Decision |

|---|---|

| Overlap rule | `NewStart < ExistingEnd \&\& NewEnd > ExistingStart` (strict, so back-to-back appointments are allowed) |

| Time zones | Appointments are stored in UTC. Provider schedules are local time, so the provider's `TimeZoneId` is used to compare |

| Concurrency | Booking and rescheduling take an exclusive `sp\_getapplock` lock per provider inside a transaction. `RowVersion` protects confirm and cancel |

| Index | Composite filtered index on `(ProviderId, StartAt, EndAt)` that excludes cancelled appointments |

| Database objects | The SQL View and the stored procedure are created inside EF migrations, so they exist in every environment |

| Testability | The clock is injected (`IDateTimeProvider`), so time-based rules are tested with a fixed date |



\## API Endpoints



| Method | Route | Description | Success |

|---|---|---|---|

| POST | `/api/appointments` | Book an appointment | 201 |

| GET | `/api/appointments/{id}` | Get one appointment with customer and provider details | 200 |

| GET | `/api/appointments` | Search (providerId, customerId, from, to, status, page, pageSize) | 200 |

| POST | `/api/appointments/{id}/confirm` | Confirm a pending appointment | 204 |

| POST | `/api/appointments/{id}/reschedule` | Move to a new time | 204 |

| POST | `/api/appointments/{id}/cancel` | Cancel | 204 |



| Error | Status |

|---|---|

| Appointment or provider not found | 404 |

| Time slot taken, invalid status change, provider unavailable, concurrent edit | 409 |

| Outside working hours, invalid time range, date without a time zone | 400 |



Dates must include a time zone, for example `2030-01-07T08:00:00Z`.



\## Getting Started



\### Prerequisites



\- \[.NET 9 SDK](https://dotnet.microsoft.com/download)

\- SQL Server LocalDB (installed with Visual Studio) or any SQL Server instance



\### Run



```bash

git clone https://github.com/haidyaGabal/AppointmentBookingSystem.git

cd AppointmentBookingSystem

dotnet run --project Booking.API

```



If you do not use LocalDB, change `ConnectionStrings:DefaultConnection` in `Booking.API/appsettings.json`.



In the Development environment the API applies the migrations and adds demo data automatically. Open the address shown in the console followed by `/scalar` (for example `http://localhost:5279/scalar`).


### Run with Docker

```bash
copy .env.example .env      # then edit .env and set your own SA_PASSWORD
docker compose up --build
```

Open `http://localhost:8080/scalar`. The compose file starts SQL Server and the API; migrations and demo data are applied automatically.


\### Try it



Demo data: one customer, one provider (Africa/Cairo time zone, Sunday to Thursday, 09:00 to 17:00).



```json

POST /api/appointments



{

&#x20; "providerId": "cccccccc-cccc-cccc-cccc-cccccccccccc",

&#x20; "customerId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",

&#x20; "startAt": "2030-01-07T08:00:00Z",

&#x20; "endAt": "2030-01-07T09:00:00Z",

&#x20; "serviceTitle": "Checkup"

}

```



This books 10:00 to 11:00 Cairo time. Sending it twice returns `409`.



\## Tests



```bash

dotnet test

```



\- \*\*26 unit tests\*\* (xUnit + Moq): booking rules, working hours, state machine

\- \*\*18 integration tests\*\*: overlap query and boundaries, history rows, concurrency (5 parallel requests, exactly 1 succeeds), SQL View, stored procedure



Integration tests create a temporary database with the real migrations and delete it afterwards. They need SQL Server LocalDB.



\## Roadmap



\- \[x] Clean Architecture solution and Domain model

\- \[x] EF Core, constraints, composite filtered index, migrations

\- \[x] Booking engine with unit tests (xUnit + Moq)

\- \[x] Confirm, reschedule and cancel with a status state machine

\- \[x] Integration tests on a real database

\- \[x] Double-booking protection

\- \[x] REST API with global error handling

\- \[x] SQL View, stored procedure and background worker

\- \[ ] Docker and Docker Compose

\- \[ ] CI with GitHub Actions

\- \[ ] Deployment to Azure

\- \[ ] Authentication, structured logging, notifications



\## Author



Haidy Gabal - \[LinkedIn](https://www.linkedin.com/in/haidy-gabal) | \[GitHub](https://github.com/haidyaGabal)

