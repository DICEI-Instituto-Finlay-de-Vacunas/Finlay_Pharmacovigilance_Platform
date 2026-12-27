# Finlay Pharmacovigilance Platform

<div align="center">
  <img src="frontend/src/assets/images/logo.webp" alt="IFV logo" width="220" />
</div>

A digital platform designed for the capture, review, validation, and tracking of adverse events following vaccination, with a strong focus on public health safety, operational traceability, and institutional reporting workflows.

This project was conceived as a practical tool for the management of pharmacovigilance processes, inspired by real-world systems such as VAERS and the Yellow Card Scheme, adapted to the context of the Instituto Finlay de Vacunas (IFV) and institutional health surveillance environments.

---

## Project overview

The system allows citizens, health professionals, and internal reviewers to report potential adverse reactions associated with vaccines, while also enabling specialists to assess, classify, and follow up on cases. The platform supports both public submission and controlled internal review, improving early detection and response to vaccine safety signals.

Main objectives:

- Register suspected adverse events after vaccination
- Support different report sources: citizens, relatives, healthcare professionals
- Enable internal review by medical and administrative staff
- Detect possible duplicates and avoid fragmented records
- Send alerts to responsible health areas when necessary
- Maintain traceability through unique reference numbers
- Facilitate reporting and monitoring in a secure institutional context

---

## Why this project matters

Vaccination is one of the most effective public health interventions, but like any medical intervention, it may be associated with adverse events. Monitoring these events is essential to:

- detect rare or unexpected reactions
- validate vaccine safety signals
- support clinical investigation and data quality
- improve institutional decision-making
- maintain confidence in immunization programs

The platform provides a structured method to collect information consistently and to transform raw reports into actionable evidence for medical and regulatory review.

---

## Promoter and institutional context

This project is associated with the Instituto Finlay de Vacunas (IFV), a Cuban institution with a strong role in vaccine research, development, and public health support.

The platform is conceived as a tool for IFV-related public health and pharmacovigilance workflows, designed to strengthen:

- reporting of post-vaccination adverse events
- interaction with health areas and medical reviewers
- local and institutional monitoring of safety events
- traceability, escalation, and case follow-up

The IFV context is important because the solution is not only a data-entry application; it is meant to support the operational and clinical responsibilities of an institutional surveillance system.

---

## Key capabilities

### Public reporting and intake
- citizens can submit a suspected adverse event without a mandatory pre-registration process
- health professionals can provide more detailed technical clinical information
- reports include vaccine, patient, reporter, and event details

### Role-based review workflows
- medical reviewers validate data and enrich technical information
- section or area responsible users supervise regional workflow
- administrators manage the system and institutional users

### Duplicate detection
- automatic validation of required fields and date consistency
- comparison of key variables such as age, sex, vaccination date, vaccine type, and symptom onset
- specialist review to decide whether reports are duplicate, related, or independent

### Alert and notification mechanisms
- notifications can be sent to the corresponding health area based on the subject location
- priority escalation for severe cases that require urgent follow-up
- email-based communications can be integrated for operational alerts

### PDF support
- the project supports editable PDF forms for offline completion and later upload
- useful for public accessibility and standardized capture

### Security and integrity
- rate limiting and validation controls
- controlled internal user management
- unique reference tracking for each report

---

## 🏗️ Architecture at a glance

- **Pattern:** Clean Architecture with CQRS and Repository/Unit of Work.
- **Security:** JWT + refresh tokens, PBKDF2 hashing, row-level optimistic locking.
- **Notices:** stored in the database with the change that causes them and emailed from there, with retries.
- **Offline:** installable web app with local drafts and an outbox; every submission carries an idempotency key.
- **Database:** MySQL 8 with EF Core, Guid primary keys for security.
- **Concurrency:** Optimistic locking; idempotency keys for reports and reviews.
- **Observability:** Audit logs + Serilog structured logging.

For a complete breakdown, see [`ARCHITECTURE.md`](ARCHITECTURE.md).

---

## Typical user flows

### 1. Citizen or reporter flow

```text
Citizen or healthcare professional
        ↓
Fills in the report form
        ↓
Report is saved in the system
        ↓
Unique reference is generated
        ↓
The case is reviewed by the internal team
```

### 2. Internal medical review flow

```text
Report received
        ↓
Automatic validation
        ↓
Possible duplicate analysis
        ↓
Medical specialist review
        ↓
Case classification and follow-up
```

---



## Deployment

- **One server** (web, API and database under one domain, with encrypted backups): [`deploy/README.md`](deploy/README.md).
- **Security**: what was checked and what is left, in [`docs/seguridad/`](docs/seguridad/informe-2027-01.md).
- **Online pilot**, for invented data only: [`docs/DEPLOYMENT.md`](docs/DEPLOYMENT.md).
- What a push to `main` publishes and how to go back:
  [`publicar-y-volver-atras.md`](docs/infraestructura/publicar-y-volver-atras.md).

---

## Testing

The automated tests in this repository are the ones described in [Run it locally](#run-it-locally).
[`docs/test-results.md`](docs/test-results.md) describes load, usability and coverage measurements from an earlier
version; the projects that produced them are not in this repository, so they cannot be reproduced from here.

---

## Repository structure

```text
├── compose.dev.yml   local copy with invented data
├── backend/          API (.NET 10, clean architecture) and its tests
├── frontend/         web app (React, Vite); works offline
├── compose.practica.yml  practice copy for the workshop
├── deploy/           installation on one server, backups and the power cut test
├── finlay_client/    console client used to load sample data
└── docs/             deployment, decisions, manuals
```

---

## Technology stack

- .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- MySQL
- JWT authentication
- Swagger / OpenAPI
- Docker / Docker Compose
- Background services for notifications and operational tasks

---

## Use cases

This platform is intended for:

- public reporting of suspected adverse events after vaccination
- epidemiological monitoring in institutional health programs
- structured review of reports by medical teams
- duplicate case management and case consolidation
- alerting health areas when a serious event is detected
- operational data collection for vaccine safety and signal analysis

---

## Main application flow

1. A user reports a suspected adverse event.
2. The system validates the information and saves the report.
3. A unique report reference is assigned.
4. The case is evaluated for duplicate risk and completeness.
5. A health professional or reviewer enriches the record with clinical context.
6. The event is classified for clinical follow-up, investigation, or closure.
7. Reporting metrics and health alerts can be generated from the data.

---

## Run it locally

The only requirement is Docker. One command starts the database, the API and the web app with invented data:

```bash
docker compose -f compose.dev.yml up --build
```

Open <http://localhost:8080>. Every account uses the password `Ficticia-2027!`:

| Role | Email |
| --- | --- |
| Administrator | `admin.ficticio@ejemplo.test` |
| Municipal head (Playa) | `jefe.playa@ejemplo.test` |
| Municipal head (Matanzas) | `jefe.matanzas@ejemplo.test` |
| Medical reviewer | `medico1.playa@ejemplo.test`, `medico2.playa@ejemplo.test`, `medico1.matanzas@ejemplo.test` |

To start again from an empty database: `docker compose -f compose.dev.yml down -v`.

For a workshop there is another copy, with its own database, a notice on every page and invented cases ready to review:
`docker compose -f compose.practica.yml up --build -d --wait`. See
[`docs/talleres/farmacovigilancia/`](docs/talleres/farmacovigilancia/README.md).

### Work on the code

With the .NET 10 SDK and Node 22, keep only the database in Docker:

```bash
docker compose -f compose.dev.yml up -d mysql api
cd frontend && npm ci && VITE_API_BASE_URL=http://localhost:5137/api npm run dev
```

### Tests

```bash
cd backend && dotnet test
```

```bash
cd frontend && npm run typecheck && npm test
```

```bash
cd frontend && npm run e2e
```

The last one needs the whole platform running (the first command of this section) and, once, `npx playwright install chromium`.

The tests start a throwaway MySQL in Docker. To use one that is already running, set
`TEST_MYSQL="server=127.0.0.1;port=3307;uid=root;pwd=ficticia;"`; each run creates and deletes its own database.

---

## Future directions

The platform can continue evolving with:

- better duplicate-matching algorithms
- more advanced dashboards for public health monitoring
- producer and area-level alerts
- integration with notification services and email workers
- PDF processing improvements and validation logic
- more complete traceability and medical case review workflows

---

## License

This project is distributed under the terms defined in the repository license. Please review the license file before reuse or distribution.

---

## 📬 Contact and project ownership

This project was developed in the context of the **Instituto Finlay de Vacunas (IFV)** to support public health surveillance and pharmacovigilance workflows.

For inquiries, please contact the project maintainer:

- **Maintainer:** Jabel Resendiz Aguirre
- **Email:** jabelresendiz03@gmail.com 
- **Institution:** Instituto Finlay de Vacunas (IFV)

---

**© 2026 Finlay Pharmacovigilance Platform – All rights reserved.**

