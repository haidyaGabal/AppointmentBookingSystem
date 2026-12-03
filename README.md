\# Appointment Booking System



A backend system for booking appointments with service providers. It prevents overlapping bookings, respects provider working hours, and enforces valid booking status transitions.



\## Tech Stack



\- ASP.NET Core Web API (.NET 9)

\- Entity Framework Core 9 + SQL Server

\- Clean Architecture

\- xUnit + Moq

\- Git Flow (main / develop / feature branches)



\## Architecture



```

Booking.Domain          -> Entities, Enums, Domain Exceptions (no dependencies)

Booking.Application     -> Interfaces, DTOs, Services (depends on Domain)

Booking.Infrastructure  -> DbContext, EF Configurations, Migrations (depends on Application)

Booking.API             -> Controllers, Dependency Injection (depends on Application, Infrastructure)

Booking.UnitTests       -> xUnit + Moq tests

```



\## Core Features



\- Book, confirm, reschedule, and cancel appointments

\- Time overlap detection: `NewStart < ExistingEnd \&\& NewEnd > ExistingStart`

\- Provider working schedules, including days off and time zones

\- Status state machine (Pending, Confirmed, Cancelled, Completed, NoShow)

\- Appointment history (audit log) and notification log

\- Composite and filtered index for fast conflict checks



\## Getting Started



Requirements: .NET 9 SDK and SQL Server LocalDB.



```bash

git clone https://github.com/haidyaGabal/AppointmentBookingSystem.git

cd AppointmentBookingSystem

dotnet build



dotnet ef database update --project Booking.Infrastructure --startup-project Booking.API

dotnet test

```



The connection string is in `Booking.API/appsettings.json` and uses `(localdb)\\MSSQLLocalDB`.



\## Roadmap



\- \[x] Solution structure and Domain layer

\- \[x] Database, indexes, and migrations

\- \[ ] AppointmentService and conflict prevention

\- \[ ] Unit tests (xUnit + Moq)

\- \[ ] Docker and Docker Compose

\- \[ ] CI/CD with GitHub Actions

\- \[ ] Deployment to Azure



\## Author



Haidy Gabal - \[LinkedIn](https://www.linkedin.com/in/haidy-gabal) | \[GitHub](https://github.com/haidyaGabal)

