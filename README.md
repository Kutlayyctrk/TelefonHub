# 🔧 TamirTown — Multi-Tenant Repair Shop Management System

<div align="center">

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
![Redis](https://img.shields.io/badge/Redis-Cache-DC382D?style=for-the-badge&logo=redis&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?style=for-the-badge&logo=docker&logoColor=white)
![SignalR](https://img.shields.io/badge/SignalR-Real--time-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)

**A full-featured, production-grade SaaS platform for mobile phone repair shops.**  
Multi-tenancy, barcode-driven inventory, POS, financial analytics, and subscription billing — all in one system.

[Features](#-features) • [Architecture](#-architecture) • [Tech Stack](#-tech-stack) • [Setup](#-getting-started) • [Project Structure](#-project-structure)

</div>

---

## 📖 About

TamirTown is a **multi-tenant B2B SaaS application** designed for mobile phone repair shops. It digitizes every aspect of shop management — from repair tracking and barcode-based sales to second-hand device procurement and detailed financial reporting.

Each registered business (tenant) gets an isolated data environment with role-based access control, enabling shop owners, technicians, and cashiers to collaborate securely.

### Key Highlights
- 🏢 **Multi-Tenant Architecture** — Tenant-level data isolation with shared infrastructure
- 🔐 **ASP.NET Core Identity** — Role-based auth with custom claims (SuperAdmin → Admin → Technician → Cashier)
- 📊 **8+ Financial Reports** — Real-time revenue, profit margins, expense tracking, and staff KPI dashboards
- 🏷️ **Barcode & Label Printing** — TSPL command generation for thermal printers (Xprinter XP-429B) via WebUSB
- 💳 **Iyzico Payment Integration** — Subscription billing with plan management
- 📱 **Progressive Web App** — Installable, push notifications via Web Push API
- 🐳 **Docker-Ready** — One-command deployment with Docker Compose

---

## ✨ Features

### Repair Management
- Customer device intake with fault description (preset + custom)
- Barcode-based repair tracking numbers
- Status workflow: Received → Diagnosing → Repairing → Ready → Delivered
- Repair cost tracking with parts/labor breakdown
- Photo attachment for device condition documentation
- Customer SMS notifications on status changes

### Point of Sale (POS)
- Barcode scanner integration (hardware + camera)
- Quick sale for accessories with real-time stock deduction
- Second-hand device sales with IMEI tracking
- Sale drafts, cancellations, and receipt generation
- Staff-assigned sales for performance tracking

### Inventory & Procurement
- Accessory, spare parts, and second-hand device inventory
- Barcode label generation (40x30mm thermal labels)
- Purchase records with supplier management
- Device procurement with ID document capture
- Automatic stock alerts for low inventory

### Financial Analytics
- Daily/weekly/monthly revenue dashboards
- Profit & loss analysis per category
- Expense management with categorization
- Staff performance metrics and monthly targets
- Cash flow tracking and VAT reporting

### Platform Features
- 🔔 Real-time push notifications (Web Push API + VAPID)
- 💬 In-app live support chat (SignalR)
- 📄 PDF catalog generation (QuestPDF)
- 🌐 Multi-language ready (tr-TR, en-US)
- 📧 Transactional email service (SMTP)
- 📱 SMS integration for customer notifications
- 🔄 Redis distributed caching
- ⚡ Rate limiting on authentication endpoints

---

## 🏗 Architecture

The project follows **Clean Architecture (Onion Architecture)** principles with strict dependency rules:

`
┌─────────────────────────────────────────────────────┐
│                   Presentation                       │
│  ┌──────────────┐          ┌──────────────┐         │
│  │   TT.UI      │          │   TT.API     │         │
│  │  (MVC Web)   │          │  (REST API)  │         │
│  └──────┬───────┘          └──────┬───────┘         │
├─────────┼──────────────────────────┼─────────────────┤
│         │        Infrastructure    │                 │
│  ┌──────┴───────────────────┐ ┌───┴──────────────┐  │
│  │  TT.Persistence         │ │ TT.Inner/Outer   │  │
│  │  (EF Core, Repos, DB)   │ │ Infrastructure   │  │
│  └──────────┬───────────────┘ │ (Email,SMS,Pay)  │  │
│             │                 └──────────────────┘  │
├─────────────┼────────────────────────────────────────┤
│             │           Core                         │
│  ┌──────────┴──────┐  ┌────────────┐  ┌───────────┐ │
│  │  TT.Application │  │ TT.Domain  │  │TT.Contract│ │
│  │  (Services,DTOs)│  │ (Entities) │  │  (Shared) │ │
│  └─────────────────┘  └────────────┘  └───────────┘ │
└─────────────────────────────────────────────────────┘
`

### Design Patterns Used
- **Repository Pattern** — Abstracted data access layer
- **Unit of Work** — Transaction management
- **CQRS-lite** — Separated read/write service methods
- **Dependency Injection** — Modular service registration per layer
- **Strategy Pattern** — Configurable barcode label layouts
- **Observer Pattern** — SignalR-based real-time notifications
- **Factory Pattern** — DbContext factory for migrations
- **Tenant Filter** — Global EF Core query filters for data isolation

---

## 🛠 Tech Stack

| Layer | Technology |
|-------|-----------|
| **Runtime** | .NET 8, ASP.NET Core 8 |
| **Frontend** | Razor Views (MVC), Bootstrap 5, Vanilla JS |
| **Database** | SQL Server 2022, Entity Framework Core 8 |
| **Caching** | Redis (StackExchange.Redis) / In-Memory fallback |
| **Auth** | ASP.NET Core Identity, JWT Bearer (API), Cookie Auth (UI) |
| **Real-time** | SignalR (WebSocket) |
| **PDF** | QuestPDF |
| **Payments** | Iyzico (iyzipay-dotnet) |
| **Email** | SMTP (MailKit) |
| **SMS** | Ileti Merkezi API |
| **Push** | Web Push (WebPush-dotnet, VAPID) |
| **Validation** | FluentValidation |
| **Mapping** | AutoMapper |
| **Logging** | Serilog (Console + File sinks) |
| **Containerization** | Docker, Docker Compose |
| **Printer** | WebUSB API + TSPL command protocol |

---

## 📁 Project Structure

`
TamirTown/
├── Core/
│   ├── TT.Application/        # Business logic, service interfaces, DTOs
│   ├── TT.Contract/           # Shared contracts and constants
│   └── TT.Domain/             # Entity models, enums, domain constants
│
├── Infrastructure/
│   ├── TT.Persistence/        # EF Core DbContext, migrations, repositories
│   ├── TT.InnerInfrastructure/ # Email service, internal utilities
│   ├── TT.OuterInfrastructure/ # Iyzico payment, external API integrations
│   ├── TT.Configuration/      # Shared configuration
│   └── TT.Validator/          # FluentValidation rule sets
│
├── Presentation/
│   ├── TT.UI/                 # ASP.NET Core MVC Web Application
│   │   ├── Controllers/       # 15+ controllers
│   │   ├── Views/             # Razor views with responsive layouts
│   │   ├── Hubs/              # SignalR hubs (live support chat)
│   │   ├── Services/          # UI-specific services
│   │   ├── Filters/           # Action filters (subscription check, etc.)
│   │   └── wwwroot/           # Static assets (CSS, JS, icons)
│   └── TT.API/                # REST API with JWT authentication
│       ├── Controllers/       # API endpoints
│       └── Middlewares/       # Custom middleware
│
├── docker-compose.yml         # Multi-container orchestration
├── .env.example               # Environment variables template
└── TamirTown.sln              # Solution file
`

---

## 🚀 Getting Started

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server 2022](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) (or Docker)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (optional, for containerized deployment)

### Option 1: Docker Compose (Recommended)

`ash
# 1. Clone the repository
git clone https://github.com/YOUR_USERNAME/TamirTown.git
cd TamirTown

# 2. Create your environment file
cp .env.example .env
# Edit .env with your own credentials

# 3. Run with Docker Compose
docker compose up -d

# 4. Access the application
# UI:  http://localhost:8080
# API: http://localhost:5000
`

### Option 2: Local Development

`ash
# 1. Clone and navigate
git clone https://github.com/YOUR_USERNAME/TamirTown.git
cd TamirTown

# 2. Configure user secrets for TT.UI
cd Presentation/TT.UI
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=TamirTown;User Id=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True;"
dotnet user-secrets set "SuperAdmin:Password" "YourSecurePassword123!"

# 3. Apply migrations and run
dotnet ef database update --project ../../Infrastructure/TT.Persistence
dotnet run
`

### Default Roles
| Role | Description |
|------|------------|
| **SuperAdmin** | Platform-level administration |
| **Admin** | Tenant owner — full shop management |
| **Technician** | Repair operations and inventory |
| **Cashier** | POS and sales operations |

---

## 🔒 Security Features

- **Tenant Data Isolation** — Global query filters ensure tenants never see each other's data
- **Rate Limiting** — Fixed-window rate limiting on login (5/min) and global (100/min per IP)
- **Security Headers** — X-Frame-Options, X-Content-Type-Options, CSP, Referrer-Policy
- **HTTPS Enforcement** — HSTS and HTTPS redirection
- **Cookie Security** — HttpOnly, Secure, SameSite=Lax
- **Input Validation** — FluentValidation on all user inputs
- **CSRF Protection** — Anti-forgery tokens on all forms
- **Data Protection** — ASP.NET Core Data Protection API for encryption at rest

---

## 📄 License

This project is shared for **portfolio and educational purposes**. Please see [LICENSE](LICENSE) for details.

---

<div align="center">

**Built with ❤️ using .NET 8 and Clean Architecture**

</div>
