# OTMS Blazor

A Blazor Server recreation of the legacy **OTMS (Organ Transplant Management System)** ASP.NET WebForms
application, running against the OTMS_Blazor SQL Server database.

- **Framework:** .NET 8 (LTS), Blazor Web App with interactive server rendering
- **Data access:** Dapper 2.1.35 + Microsoft.Data.SqlClient 5.1.6
- **UI:** Bootstrap 5 with a custom modern theme (`wwwroot/app.css`)
- **Auth:** Cookie authentication, legacy password formats supported

## Run

```powershell
cd C:\PROJECTS\OTMS_Blazor
dotnet run
```

Default URL: <http://localhost:5199> (see `Properties/launchSettings.json`).

The primary connection string lives in `appsettings.json` under `ConnectionStrings:OTMS_Blazor`.

## Accounts

| User | Password | Role | Notes |
| --- | --- | --- | --- |
| `rs` | `rsbpl@123321` | `TP` | Legacy super user, sees every menu |
| `admin` | `Admin@123` | `ADMIN` | |

Other users come from `Users_Master`; passwords are stored as legacy base64 or
`$OTMS1$100000$<salt>$<hash>` PBKDF2-SHA256 and both formats are verified.

## What is wired

The left navigation is generated from `MenuMaster` + `PrivilegeMaster` for the signed-in
role, preserving the legacy menu codes, sequence and legacy URLs. `TP` bypasses privilege
filtering, matching the legacy behaviour.

### Modules

| Module | Routes |
| --- | --- |
| Dashboard | `/` |
| Admin | `/account/privileges`, `/account/units`, `/account/users`, `/account/change-password`, `/account/menus`, `/account/roles`, `/admin/devices`, `/admin/device-mapping` |
| Operation | `/operation/pre-registration`, `/operation/pre-registration-verification`, `/operation/registration`, `/operation/authorisation`, `/operation/ot-verification`, `/operation/checklist-verification`, `/operation/counselling`, `/operation/upload-documents`, `/operation/authorised-members` |
| Clinical queues | `/operation/blood-verification`, `/operation/lab-testing`, `/operation/admission`, `/operation/appointments` |
| Masters | `/masters/document-types`, `/masters/other`, `/masters/doctors`, `/masters/upload-forms` |
| Reports | `/reports/search`, `/reports/mrd`, `/reports/list` |

All list screens read live data. The Admin, Master and Pre-registration screens support
create/update/delete; approval screens update status; upload documents and authorised
members insert records. Large queues are paged (50 rows per page).

### Legacy URL mapping

`Services/MenuService.cs` contains the legacy-URL → route map used to turn `MenuMaster.URL`
values such as `~/Admin/PreRegistration.aspx` into Blazor routes. Add an entry there when a
new legacy menu page is ported.

## Structure

```
Components/
  App.razor, Routes.razor
  Layout/        MainLayout, NavMenu, LoginLayout
  Shared/        PageHeader, StatCard, StatusBadge, TablePager, RedirectToLogin
  Pages/
    Home.razor, Login.razor, Error.razor
    Account/     Users, Units, Roles, Menus, Privileges, ChangePassword
    Masters/     DocumentTypes, Doctors, Other, UploadForms
    Operation/   PreRegistration, PreRegistrationVerification, Registration,
                 Authorisation, Counselling, OtVerification, ChecklistVerification,
                 UploadDocuments, AuthorisedMembers, BloodVerification, LabTesting,
                 Admission, Appointments
    Admin/       Devices, DeviceMapping
    Reports/     Search, Mrd, List
Data/
  Db.cs          Dapper wrapper + Row accessor
  Models.cs      Typed records
Services/
  AuthService.cs     Login, legacy password verification, change password
  MenuService.cs     Role menu tree + legacy URL mapping
  OtmsRepository.cs  All module queries and writes
Program.cs       DI, cookie auth, /auth/login and /auth/logout endpoints
```

## Notes

- `tblBloodLabVerification` and `tblverifieddocuments` are empty in the current database, so
  those screens render empty states gracefully.
- Registration is presented as a live case list with a detail panel (recipient, donor,
  organs, next of kin). Creating a case still uses the legacy registration workflow/DB
  procedures; the Blazor screen focuses on search, review and downstream queues.
- Reports catalogue items that used the legacy DevExpress/ReportViewer engine are listed
  with a link back to their ported screen where one exists (`/reports/list`).
