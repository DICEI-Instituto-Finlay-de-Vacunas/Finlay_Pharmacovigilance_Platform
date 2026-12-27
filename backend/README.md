# Finlay Pharma Platform - Backend

[![GitHub license](https://img.shields.io/badge/license-Proprietary-red)](LICENSE)
[![.NET Version](https://img.shields.io/badge/.NET-8.0-blue)](https://dotnet.microsoft.com/)
[![React](https://img.shields.io/badge/React-18.2.0-61DAFB)](https://reactjs.org/)
[![MySQL](https://img.shields.io/badge/MySQL-8.0-orange)](https://www.mysql.com/)

## 📋 Overview

**Finlay Pharma Platform** is a comprehensive pharmacovigilance system designed for the **Finlay Institute**, enabling efficient adverse event reporting, case management, and regulatory compliance. The platform streamlines the entire pharmacovigilance workflow, from initial report submission to medical review and follow-up.


---

## 🎯 Key Features

- **Adverse Event Reporting**: Intuitive forms for healthcare professionals and patients to submit reports.
- **Case Management**: Complete lifecycle management of pharmacovigilance cases (triage, validation, medical review, follow-up).
- **Real-time Notifications**: Email (SMTP/EmailJS) and WhatsApp alerts for critical events.
- **Role-Based Access Control**: Fine-grained permissions for administrators, medical reviewers, and reporters.
- **Audit Trail**: Full logging of all actions for regulatory compliance.
- **Secure Authentication**: JWT-based authentication with refresh tokens.
- **Bot Protection**: reCAPTCHA and FriendlyCaptcha integration.

---

## 🧰 Technology Stack

### Backend
| Technology | Purpose |
|------------|---------|
| **.NET 8** | Core framework |
| **ASP.NET Core Web API** | RESTful API endpoints |
| **Entity Framework Core** | ORM for MySQL database |
| **JWT Bearer Authentication** | Secure token-based auth |
| **Serilog** | Structured logging |
| **FluentValidation** | Input validation |
| **AutoMapper** | Object-to-object mapping |
| **xUnit** | Unit testing |
| **Moq** | Mocking framework |

### Infrastructure
| Technology | Purpose |
|------------|---------|
| **MySQL 8.0** | Relational database |
| **Docker & Docker Compose** | Containerization |
| **GitHub Actions** | CI/CD pipeline |
| **Prometheus + Grafana** | Monitoring (optional) |

---

## 🚀 Getting Started

Everything starts with one command from the root of the repository; see [Run it locally](../README.md#run-it-locally).

To change the database schema:

```bash
dotnet tool install --global dotnet-ef --version 8.0.11
```

```bash
dotnet ef migrations add NameOfTheChange --project Finlay.PharmaVigilance.Infrastructure --startup-project Finlay.PharmaVigilance.API
```

Settings are read from environment variables (`ConnectionStrings__AppDbConnectionString`, `JwtSettings__Secret`...). The complete
list is in [`deploy/compose.yml`](../deploy/compose.yml).
