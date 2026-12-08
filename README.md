# MediaVault — Physical Media Library Management System

**MediaVault** is a full-stack **ASP.NET Core MVC** web application built on **.NET 10** and **Microsoft SQL Server** for managing a physical media library across **Print** (Books, Graphic Novels, Manga, Comics, Artbooks), **Music** (Vinyl, CD, Cassette), and **Video** (4K UHD, Blu-ray, DVD) collections.

Developed as the individual final project for the **SoftUni ASP.NET Advanced (October 2026)** course.

---

## Core Features

### Public Catalog (Anonymous Access)
- **Home Showcase:** Live metrics by media format, available copy counts, and latest additions.
- **Filterable Catalog:** Search by title or creator, filter by TPH media category (`Print`, `Music`, `Video`), genre, and in-stock availability, sort by newest/title/release year, and paginate cleanly.
- **Polymorphic Details View:** Dynamically displays subtype-specific metadata (`ISBN`, `Publisher`, `PageCount`, `Edition` for Print; `RecordLabel`, `TrackCount`, `DurationMinutes`, `CatalogNumber` for Music; `Studio`, `RuntimeMinutes`, `IsSeries`, `SeasonNumber`, `RegionCode` for Video) alongside real-time physical copy availability and queue depth.

### Member Circulation & FIFO Waitlist (`User` & `Administrator`)
- **Direct Borrowing:** Members can reserve available copies with automatic selection of the lowest available inventory number, a **14-day** loan duration, and a cap of **5** concurrent active loans (one active loan per title).
- **My Loans:** View active, overdue, reserved, and returned loans; return borrowed items with one click.
- **Automatic FIFO Waitlist Promotion:** When a copy is returned for a title with pending waitlist entries, the earliest `Waiting` user is automatically promoted to `Notified` with a **48-hour hold window** while the returned copy switches to `Reserved`.
- **My Waitlist:** Track live queue position (`#1`, `#2`, ...), claim held copies when notified, or cancel entries (automatically forwarding holds to the next waiter or releasing the copy back to `Available`).

### Administrator Area (`/Admin`, `Administrator` Role Only)
- **Admin Dashboard:** Live overview of active/archived media titles, available/total physical copies, active loans, active waitlist entries, and registered users.
- **Media Management:** Full CRUD, soft-delete (`Archive`), and restore across `PrintMedia`, `MusicMedia`, and `VideoMedia` with dynamic subtype form panels, conditional `IValidatableObject` validation, circulation safety checks preventing archiving titles with loaned or reserved copies, and a local **drag-and-drop cover image upload** (`_CoverUploadPartial.cshtml` + vanilla JS) supporting instant `URL.createObjectURL` preview, selection clearing, cover replacement or removal on Edit, and automatic `/images/cover-placeholder.svg` fallback when no cover is set.
- **Physical Copy Management:** Full CRUD, soft-delete, and restore with case-insensitive unique `InventoryNumber` validation and active-loan status protection.
- **Users & Roles:** Inspect registered users, roles, and active loan counts; promote members to `Administrator` or demote secondary administrators with self-demotion and last-administrator safeguards.

### Error Handling & Security
- **Custom Error Pages:** Branded `404 Not Found` and `500 Server Error` views via `ErrorController` and `UseStatusCodePagesWithReExecute("/Error/{0}")` without exposing stack traces or internal details.
- **CSRF Protection:** Global `AutoValidateAntiforgeryTokenAttribute` combined with explicit `[ValidateAntiForgeryToken]` on POST endpoints.
- **XSS & Anti-Tampering Protection:** Razor HTML output encoding (zero `@Html.Raw`), URL scheme validation on `CoverImageUrl`, strict `ClaimsPrincipal` user identity lookup on loan/waitlist/role operations, and persisted TPH subtype enforcement on edits.
- **Cover Upload Security:** Server-side `CoverImageService` restricts uploads to `.jpg`, `.jpeg`, `.png`, and `.webp` with matching MIME types (`image/jpeg`, `image/png`, `image/webp`) and a **5 MB** limit, ignores client filenames in favor of `Guid.NewGuid()` names saved under `wwwroot/images/covers/` to prevent collisions and path traversal, and restricts file deletion strictly to GUID-named custom uploads so seeded covers and `cover-placeholder.svg` remain untouched.

---

## Screenshots

### Home Page
![MediaVault Home Page](docs/screenshots/home_page.png)

### Public Catalog
![MediaVault Public Catalog](docs/screenshots/catalog.png)

### Admin Dashboard
![MediaVault Admin Dashboard](docs/screenshots/admin_dashboard.png)

---

## Architecture (Layered Monolith)

MediaVault follows a strict **N-Tier Layered Monolith** architecture with clean dependency flow from Web down to Data and Common:

```mermaid
flowchart TB
    subgraph Presentation["Presentation Layer (Web)"]
        Web["MediaVault.Web (Controllers, Views, Admin Area, CoverImageService)"]
        ViewModels["MediaVault.Web.ViewModels (ViewModels & InputModels)"]
    end

    subgraph Business["Business Logic Layer (Services)"]
        Services["MediaVault.Services.Data (Media, Loan, Waitlist & Admin Services)"]
    end

    subgraph DataAccess["Data Access Layer (Data)"]
        Data["MediaVault.Data (ApplicationDbContext, EfRepository, Seeders)"]
        Models["MediaVault.Data.Models (TPH Entities & IDeletableEntity)"]
    end

    subgraph Shared["Shared Core"]
        Common["MediaVault.Common (Constants & Domain Enums)"]
    end

    subgraph Testing["Unit Testing"]
        Tests["MediaVault.Services.Tests (NUnit, Moq, EF Core InMemory)"]
    end

    Web --> Services
    Web --> ViewModels
    Web --> Common
    Web -. "DI & Startup Seeding" .-> Data

    Services --> Data
    Services --> Models
    Services --> ViewModels
    Services --> Common

    Data --> Models
    Data --> Common
    Models --> Common
    ViewModels --> Common

    Tests -. "Tests" .-> Services
    Tests -. "InMemory DB" .-> Data
```

| Project | Responsibility |
| :--- | :--- |
| **`MediaVault.Common`** | Shared constants (`EntityValidationConstants`, `GeneralApplicationConstants`) and domain enums (`CopyStatus`, `ItemCondition`, `LoanStatus`, `WaitlistStatus`, `PrintFormat`, `MusicFormat`, `VideoFormat`). |
| **`Data/MediaVault.Data.Models`** | EF Core entity models (`MediaItem` TPH base, `PrintMedia`, `MusicMedia`, `VideoMedia`, `PhysicalCopy`, `Loan`, `WaitlistEntry`, `ApplicationUser`) and `IDeletableEntity`. |
| **`Data/MediaVault.Data`** | `ApplicationDbContext`, Fluent API entity configurations (`ApplicationUserConfiguration`, `MediaItemConfiguration`, etc.), migrations, generic `IRepository<T>` / `EfRepository<T>`, and modular `ISeeder` pipeline. |
| **`Services/MediaVault.Services.Data`** | Business logic contracts and implementations (`MediaService`, `LoanService`, `WaitlistService`, `AdminMediaService`, `AdminCopyService`, `UserManagementService`) + `ServiceResult`. |
| **`Web/MediaVault.Web.ViewModels`** | Strongly typed ViewModels and InputModels with DataAnnotations and `IValidatableObject` rules (references `MediaVault.Common` only). |
| **`Web/MediaVault.Web`** | ASP.NET Core MVC composition root, Public & Admin Area controllers, Razor views, partials, Identity `Register` override, custom error pages, static assets, and the Web-layer `ICoverImageService` / `CoverImageService` helper for local cover upload handling (keeping `IFormFile` and `IWebHostEnvironment` out of `ViewModels` and `Services.Data`). |
| **`Tests/MediaVault.Services.Tests`** | NUnit + Moq + EF Core InMemory unit test suite with Coverlet coverage collection. |

---

## Database Schema & EF Core TPH

- **Table-Per-Hierarchy (TPH):** `MediaItem` maps to a single `MediaItems` table using a `MediaType` discriminator (`"Print"`, `"Music"`, `"Video"`) via `MediaItemConfiguration`.
- **Soft Delete:** `MediaItem` and `PhysicalCopy` implement `IDeletableEntity` (`IsDeleted`), preserving historical `Loan` and audit integrity while keeping archived records out of public circulation.
- **Automatic Startup Seeding:** On application startup, pending EF Core migrations run automatically followed by `ApplicationDbContextSeeder` (`RolesSeeder`, `UsersSeeder`, `MediaItemsSeeder`, `PhysicalCopiesSeeder`), populating 2 roles, 2 accounts, **10 media titles** across Print/Music/Video, and **18 physical copies**.

---

## Technology Stack

- **Runtime & Framework:** .NET 10, ASP.NET Core MVC (Razor Views, Partial Views, View Sections, Areas)
- **Data Access:** Entity Framework Core 10, Microsoft SQL Server
- **Authentication:** ASP.NET Core Identity with Role Management
- **Frontend:** Bootstrap 5, Bootstrap Icons, jQuery & jQuery Unobtrusive Validation
- **Testing & Coverage:** NUnit 4, Moq, EF Core InMemory, Coverlet (`coverlet.collector`)

---

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Microsoft SQL Server (local instance or Docker container)

### 1. Clone the Repository
```bash
git clone https://github.com/zoom-r/MediaVault.git
cd MediaVault
```

### 2. Configure the Connection String via User Secrets
Keep credentials out of source control by storing your SQL Server connection string in .NET User Secrets:

**SQL Server / Docker (`sa`):**
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=MediaVaultDb;User Id=sa;Password=YourStrongPassword!;TrustServerCertificate=True;" --project Web/MediaVault.Web
```

**Windows LocalDB:**
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\mssqllocaldb;Database=MediaVaultDb;Trusted_Connection=True;TrustServerCertificate=True;" --project Web/MediaVault.Web
```

### 3. Build & Run
EF Core applies migrations and seeds initial data automatically on first launch:
```bash
dotnet run --project Web/MediaVault.Web
```

---

## Seeded Demo Accounts

| Role | Email | Password |
| :--- | :--- | :--- |
| **Administrator** | `admin@mediavault.local` | `Admin123!` |
| **Member (`User`)** | `member@mediavault.local` | `Member123!` |

New accounts registered via `/Identity/Account/Register` collect `FirstName` and `LastName` and are automatically assigned to the `User` role.

---

## Running Unit Tests & Code Coverage

The service layer is tested using isolated per-test EF Core InMemory databases paired with `EfRepository<T>` and mocked `UserManager<ApplicationUser>`:

```bash
dotnet test MediaVault.sln --collect:"XPlat Code Coverage"
```

- **Test Suite Results:** `44` passing unit tests (`0` failed, `0` skipped) across `MediaServiceTests`, `LoanServiceTests`, `WaitlistServiceTests`, `AdminMediaServiceTests`, `AdminCopyServiceTests`, and `UserManagementServiceTests`.
- **Service Layer Coverage (`MediaVault.Services.Data`):** **97.62% Line Coverage** / **89.29% Branch Coverage** (exceeding the 65% course requirement).

---

## Future Improvements

- **External Catalog Auto-Import:** Add Admin metadata lookup and cover prefill via external APIs (TMDB for Video, Open Library for Print, and MusicBrainz for Music).
- **Automated Member Notifications:** Send email reminders for upcoming/overdue loan return dates and expiring 48-hour waitlist holds.
- **Barcode & QR Scanning:** Integrate webcam/scanner inventory lookup on loan checkout, return, and copy management screens.
