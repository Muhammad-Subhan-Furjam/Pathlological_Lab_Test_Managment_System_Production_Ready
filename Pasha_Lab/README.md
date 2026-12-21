# PathoLab Pro (Pasha Lab & Faseeh Lab) — Developer Guide

A production Windows desktop application built with **C# (.NET 10)**, **WPF**, **Entity Framework Core**, **SQLite / PostgreSQL**, and **QuestPDF** for end-to-end clinical laboratory registration, multi-parameter test entry, offline edition-locked cryptographic licensing, Excel reporting, and high-precision clinical PDF generation.

---

## Supported Software Editions (4 Isolated Builds)

The codebase builds **four independent Windows editions** that can be installed side-by-side on the same machine, each with its own executable, installation directory, shortcuts, database, and offline license:

| Build Choice | Software Name | App `.exe` | Setup `.exe` | Default Install Path | Tests Included |
| :---: | :--- | :--- | :--- | :--- | :--- |
| `[1]` | **Pasha Lab Pro** | `PashaLabPro.exe` | `PashaLabPro_Setup.exe` | `C:\PashaLabPro` | All tests |
| `[2]` | **Pasha Lab Health** | `PashaLabHealth.exe` | `PashaLabHealth_Setup.exe` | `C:\PashaLabHealth` | 29 selected health tests |
| `[3]` | **Faseeh Lab Pro** | `FaseehLabPro.exe` | `FaseehLabPro_Setup.exe` | `C:\FaseehLabPro` | All tests |
| `[4]` | **Faseeh Lab Health** | `FaseehLabHealth.exe` | `FaseehLabHealth_Setup.exe` | `C:\FaseehLabHealth` | 29 selected health tests |

- **Brand & Profile Resolution (`DbInitializer.ResolveBrand()`, `DbInitializer.ResolveProfile()`):**
  - Reads `brand.txt` (`pasha` / `faseeh`) and `profile.txt` (`full` / `health`) written beside the executable (or `PATHOLAB_BRAND` / `PATHOLAB_PROFILE` env vars).
  - **Pasha Lab** uses `letterhead_bg.jpg` and Pasha Lab Chiniot `LabSettings`/QR data.
  - **Faseeh Lab** uses `letterhead_bg_faseeh.jpg` (centered Faseeh Lab Diagnostic Centre header/footer) and Faseeh Lab Chiniot `LabSettings`/QR data.
  - **Health** profile prunes `TestTemplates` via `DbInitializer.ApplyProfileFilter()` to the 29 allowed tests.

---

## Project Directory Structure

```text
Pasha_Lab/
├── PathoLabProCSharp/          # Core WPF desktop application source code (.NET 10)
│   ├── Data/                   # EF Core DbContext (SQLite + Npgsql fallback) & DbInitializer
│   ├── Models/                 # Domain entities (Patient, TestOrder, TestTemplate, User, LabSettings)
│   ├── Services/               # Business logic, PDF engine, licensing, Excel export, print prefs
│   ├── Views/                  # XAML views, dialogs, settings, and custom test builders
│   ├── letterhead_bg.jpg       # Pasha Lab full-page letterhead artwork
│   ├── letterhead_bg_faseeh.jpg# Faseeh Lab full-page letterhead artwork
│   ├── hba1c_chart.png         # Embedded HbA1c clinical reference diagram
│   └── pasha_logo.png          # Application & installer branding logo
│
├── Key_Generator_Tool/         # Developer master license key generator (WPF)
│   ├── Compiled/               # Published PashaLab_KeyGen.exe
│   ├── MainWindow.xaml(.cs)    # Edition-aware HMAC-SHA256 key generation UI
│   └── PashaLab_KeyGen.csproj
│
├── Activation_Tool/            # Standalone workstation activation utility (WPF)
│   ├── Compiled/               # Published PashaLab_Activator.exe
│   ├── MainWindow.xaml(.cs)    # Edition-aware Hardware ID reader & offline license.lic writer
│   └── PashaLab_Activator.csproj
│
├── Installer_Builder/          # Self-contained single-file WPF installer source
│   ├── MainWindow.xaml(.cs)    # Detects brand.txt & profile.txt from payload.zip, preserves patholab.db
│   ├── PashaLabInstaller.csproj
│   └── payload.zip             # Auto-generated archive bundled during build (gitignored)
│
├── Setup_Package/              # Client-ready distributable packages (per-edition subfolders)
│   ├── PashaLabPro/            # PashaLabPro_Setup.exe
│   ├── PashaLabHealth/         # PashaLabHealth_Setup.exe
│   ├── FaseehLabPro/           # FaseehLabPro_Setup.exe
│   ├── FaseehLabHealth/        # FaseehLabHealth_Setup.exe
│   └── README_CLIENT.md        # Non-technical end-user setup & operating guide
│
├── Published_Application/      # Built standalone runtime binaries (per-edition subfolders)
├── PathoLabPro.sln             # Visual Studio solution (all 4 C# projects)
├── PathoLabPro.slnx            # Modern XML solution file
├── build_exe.bat               # Interactive 4-option Windows batch build & installer packager
├── build_standalone_installer.ps1  # End-to-end PowerShell release builder
└── README.md                   # This developer technical reference
```

---

## Technology Stack

- **Runtime & UI:** `.NET 10` (`net10.0-windows`), `WPF`, C# (`LangVersion: latest`)
- **ORM & Storage:** `Microsoft.EntityFrameworkCore` 9.0.2, `Microsoft.EntityFrameworkCore.Sqlite` 9.0.2, `Npgsql.EntityFrameworkCore.PostgreSQL` 9.0.4
- **PDF & Reporting:** `QuestPDF` 2024.12.1 (Community License), `QRCoder` 1.8.0
- **Data Export:** `ClosedXML` 0.104.2 (`.xlsx` workbook generation)
- **Hardware Telemetry:** `System.Management` 10.0.12 (WMI queries for node-locked activation)
- **Build Hardening:** `Obfuscar` 2.2.50 (referenced in `PathoLabProCSharp.csproj`)

---

## Prerequisites

- **Windows 10 / 11 (x64)**
- **.NET 10 SDK** (`net10.0-windows` targeting pack)
  - Verify installation via:
    ```powershell
    dotnet --version
    ```
  - If `dotnet` is installed in user scope (`%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe`), both `build_exe.bat` and `build_standalone_installer.ps1` auto-detect it.

---

## Building, Running & Packaging

### 1. Build the Complete Solution
```powershell
dotnet restore PathoLabPro.sln
dotnet build PathoLabPro.sln -c Release
```

### 2. Run Core Application from Source
```powershell
dotnet run --project PathoLabProCSharp\PathoLabProCSharp.csproj
```

### 3. Build Any of the 4 Installers (`build_exe.bat`)
Run `.\build_exe.bat` from the repository root and choose `[1]`, `[2]`, `[3]`, or `[4]`:
1. Publishes the standalone single-file executable (`win-x64`) with `-p:AssemblyName=<EditionKey>` into `Published_Application\<EditionKey>\`.
2. Writes `profile.txt` (`full` / `health`) and `brand.txt` (`pasha` / `faseeh`).
3. For `health` builds, removes any stale `patholab.db` so the first launch creates a fresh pruned 29-test DB.
4. Packages the edition binaries and assets (excluding `license.lic` so every fresh install requires activation) into `Installer_Builder\payload.zip`.
5. Publishes `Installer_Builder\PashaLabInstaller.csproj` into `Setup_Package\<EditionKey>\<EditionKey>_Setup.exe`.

### 4. Republish Activation & Key Generator Tools
```powershell
dotnet publish Activation_Tool\PashaLab_Activator.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o Activation_Tool\Compiled
dotnet publish Key_Generator_Tool\PashaLab_KeyGen.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o Key_Generator_Tool\Compiled
```

---

## Key Architecture Details

### 1. Offline Edition-Locked Licensing (`LicenseService`, `Key_Generator_Tool`, `Activation_Tool`)
All three projects share deterministic WMI + HMAC-SHA256 cryptography:
- **Machine Fingerprint (`PLAB-XXXX-XXXX-XXXX`):** Computed from `SHA256` over `Win32_BaseBoard.SerialNumber`, `Win32_ComputerSystemProduct.UUID`, `Win32_Processor.ProcessorId`, and `Win32_LogicalDisk(C:).VolumeSerialNumber`.
- **Activation Key (`ACT-XXXX-XXXX-XXXX-XXXX`):** Computed via `HMACSHA256(MasterSalt, "{MachineId}|LIFETIME|{EditionKey}")` where `EditionKey` is `PashaLabPro`, `PashaLabHealth`, `FaseehLabPro`, or `FaseehLabHealth`.
- **Persistence:** Validated licenses are stored per edition as JSON in:
  - `C:\ProgramData\<EditionKey>\license.lic` (persists across reinstalls, isolated per edition)
  - `<AppBaseDirectory>\license.lic` (portable local fallback)
- **Developer Activation Workflow:**
  1. Client installs and opens the software (or `PashaLab_Activator.exe`), copies their **Machine ID**, and notes their **Software Edition**.
  2. Developer opens `Key_Generator_Tool\Compiled\PashaLab_KeyGen.exe`, selects the matching **Target Software Edition**, pastes the **Machine ID**, and generates the key.
  3. Client pastes the key into the in-app **Workstation Activation** window (or `PashaLab_Activator.exe` with the matching edition selected).

### 2. Database Resolution, Memory & Parameter Ordering (`PathoLabDbContext`, `DbInitializer`, `TestService`)
- Supports optional PostgreSQL (`AppConfig`), falling back to embedded SQLite (`patholab.db`).
- `DbInitializer.Initialize()` runs additive migrations (`ALTER TABLE` / `CREATE TABLE IF NOT EXISTS`), seeds default admin (`admin` / `admin123`) and operator (`employee` / `employee123`) accounts, and applies `ApplyProfileFilter()` for `health` builds.
- `TestService` maintains a 10-value dropdown memory for result entries, units, normal ranges, parameters, and flags (including 5 random reference-range suggestions for numeric inputs) and preserves `ParamOrder` when custom parameters are added or reordered.
- `Installer_Builder` preserves any pre-existing `patholab.db` at the destination folder during upgrades.

### 3. PDF Engine & Print Automation (`PdfReportService`, `DirectPrinterService`, `PrintPreferencesService`)
- **Pagination & Page Rules:**
  - Dedicated single-page tests (`Stool C/E`, `Semen Analysis`, `Blood Group & Cross Match`) print isolated on their own page with no other tests above or below.
  - `CBC (Complete Blood Count)`, `Urine Examination`, and `HbA1C` always start at the top of a page and allow subsequent tests below them if space remains.
  - General tests pack up to 33 tests per page while reserving 2 lines for clinical advice and respecting footer clearance.
- **Letterhead Modes:** Supports **With Letterhead** (`letterhead_bg.jpg` for Pasha Lab, `letterhead_bg_faseeh.jpg` for Faseeh Lab) and **Without Letterhead** (transparent margins for pre-printed pads), with a separation line above the patient bar.
- **Direct Printing (`DirectPrinterService`):** Auto-detects **HP LaserJet 1320 PCL 5** (or Windows default printer), validates `PrintTicket` (`ISOA4`, `600 DPI`, `OutputColor.Monochrome`, `PageBorderless.Borderless`), and prints via `print_preferences.json`.
