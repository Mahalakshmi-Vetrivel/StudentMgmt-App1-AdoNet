# App 1 – Student Management (ADO.NET + AngularJS)

A Student–Teacher management web app built for the Phase 6 assignment
(*Windows Web App – ADO.NET Full-Stack Implementation*).

- Anyone can **register** (Name, DOB, Designation, Email, Password) and **log in**. Login returns a JWT.
- **Students** can only **read** the student list.
- **Teachers** can **create, read, update and delete** student records.
- Every create/update/delete also writes a row to an **audit log** in the same SQL transaction.

## Tech stack

| Layer | Technology |
|---|---|
| Database | SQL Server 2025 (`StudentMgmt_AdoNet`), stored procedures (`usp_` prefix) |
| Data access | **ADO.NET** (`Microsoft.Data.SqlClient`): `SqlConnection`, `SqlCommand`, `SqlDataReader`, `SqlDataAdapter` + `DataSet`, `SqlTransaction`, parameters. **No ORM.** |
| Backend | ASP.NET Core Web API (.NET 9, controllers), JWT Bearer auth, BCrypt password hashing, Swagger |
| Frontend | AngularJS 1.8.3 + ngRoute (served from the API's `wwwroot`) |
| Backend tests | xUnit + Moq (+ `WebApplicationFactory` for HTTP-level role tests) |
| Frontend tests | Jasmine + Karma (ChromeHeadless) + angular-mocks (`$httpBackend`) |
| Hosting | IIS Express (Visual Studio 2022) on `http://localhost:5080` |

## Folder structure

```
App1-AdoNet/
├─ App1-AdoNet.sln
├─ Database/StudentMgmt_AdoNet.sql      ← run this in SSMS first
├─ Postman/                             ← collection + environment
├─ src/StudentMgmt.Api/                 ← the Web API (+ AngularJS app in wwwroot)
│  ├─ Controllers/     StudentsController, AuthController
│  ├─ DTOs/            request/response classes with Data Annotations
│  ├─ Middleware/      global exception handler
│  ├─ Models/          User
│  ├─ Repositories/    ADO.NET data access (behind interfaces)
│  ├─ Services/        AuthService, JwtTokenGenerator
│  ├─ Settings/        JwtSettings
│  ├─ Validation/      [PastDate] attribute
│  └─ wwwroot/         index.html, app/ (AngularJS), css/, lib/ (copied by npm install)
├─ tests/StudentMgmt.Api.Tests/         ← xUnit + Moq
└─ client/                              ← package.json, karma.conf.js, Jasmine specs
```

## ER diagram

```mermaid
erDiagram
    Roles ||--o{ Users : "has"
    Users ||--o{ Students : "creates (CreatedBy)"
    Users ||--o{ StudentAuditLog : "performs (PerformedBy)"
    Students ||..o{ StudentAuditLog : "logged (StudentId, no FK)"

    Roles {
        int Id PK
        nvarchar RoleName UK "Teacher / Student"
    }
    Users {
        int Id PK
        nvarchar Name
        date Dob
        nvarchar Email UK
        nvarchar PasswordHash "BCrypt"
        int RoleId FK
        datetime2 CreatedAt
    }
    Students {
        int Id PK
        nvarchar Name
        date Dob
        nvarchar Email UK
        int CreatedBy FK
        datetime2 CreatedAt
        datetime2 UpdatedAt "nullable"
    }
    StudentAuditLog {
        int Id PK
        int StudentId "no FK on purpose"
        nvarchar Action "CREATE / UPDATE / DELETE"
        int PerformedBy FK
        datetime2 PerformedAt
    }
```

The design is in **3rd normal form**: the role name is stored once in `Roles`, and `Users` refers to it by `RoleId`.
`StudentAuditLog.StudentId` has **no** foreign key so the history is kept after a student is deleted.

## API

| Method | URL | Who | Success | Errors |
|---|---|---|---|---|
| POST | `/api/auth/register` | anyone | 201 + user | 400 validation, 409 email exists |
| POST | `/api/auth/login` | anyone | 200 + `{ token, expiresAt, userId, name, email, role }` | 400, 401 wrong email/password |
| GET | `/api/students` | Student, Teacher | 200 + list (with `createdByName`) | 401 |
| POST | `/api/students` | Teacher | 201 + created student | 400, 401, 403, 409 duplicate email |
| PUT | `/api/students/{id}` | Teacher | 204 | 400, 401, 403, **404**, 409 |
| DELETE | `/api/students/{id}` | Teacher | 204 | 400, 401, 403, **404** |

Every error has the same JSON shape:

```json
{ "status": 404, "message": "Student with id 99 was not found.", "errors": null }
```

For validation errors, `errors` lists the messages for each field, for example `{ "Email": ["Email is not a valid email address."] }`.

Request body for POST/PUT `/api/students`:

```json
{ "name": "Alice Johnson", "dob": "2005-01-15", "email": "alice@school.com" }
```

## Setup and run

### Prerequisites
.NET 9 SDK, Visual Studio 2022, SQL Server (`PSLENL105`, Windows Authentication), Node.js, and Chrome. Admin rights are not needed.

### 1. Create the database (SSMS)
1. Open **SSMS** and connect to `PSLENL105` (Windows Authentication).
2. Open `Database/StudentMgmt_AdoNet.sql` (File → Open → File…).
3. Press **F5** (Execute). It creates the database, the 4 tables, the 2 roles and 5 stored procedures.
   It is safe to run again: it never drops data.

If your server name is different, change `ConnectionStrings:StudentMgmtDb` in
`src/StudentMgmt.Api/appsettings.json`.

### 2. Install the frontend libraries (once)
```powershell
cd App1-AdoNet\client
npm install
```
This downloads AngularJS and the test tools. A `postinstall` script then copies `angular.min.js` and `angular-route.min.js`
into `src/StudentMgmt.Api/wwwroot/lib/`, because IIS Express can only serve files inside `wwwroot`.
**Without this step the page stays blank.**

### 3. Run on IIS Express from Visual Studio 2022
1. Double-click `App1-AdoNet.sln`.
2. In Solution Explorer, right-click **StudentMgmt.Api** → *Set as Startup Project*.
3. In the toolbar's green ▶ dropdown, pick **IIS Express**.
4. Press **F5** (debug) or **Ctrl+F5** (no debugger).
5. The browser opens `http://localhost:5080/`, which is the AngularJS app.
   Swagger is at `http://localhost:5080/swagger`.

The IIS Express settings are in `src/StudentMgmt.Api/Properties/launchSettings.json` (`iisSettings` + the `"IIS Express"` profile).

**Without Visual Studio**, run this from the `App1-AdoNet` folder:
```powershell
dotnet run --project src/StudentMgmt.Api --launch-profile http
```
This starts the same app on the same URL, using Kestrel instead of IIS Express.

### 4. Use the app
1. Click **Register** and create a **Teacher** account, then a **Student** account.
2. Log in as the Teacher. You can **+ Add Student**, **Edit** and **Delete**.
3. Click **Logout**, then log in as the Student. You only see the list, with a "read-only" note.

### Swagger with a token
1. `POST /api/auth/login` → *Try it out* → copy the `token` value from the response.
2. Click **Authorize** (top right) and paste **only the token** (no "Bearer " prefix).
3. Now the `/api/students` calls are sent with the token.

## Running the tests

### Backend: xUnit + Moq (38 tests)
```powershell
cd App1-AdoNet
dotnet test
```
Or in Visual Studio: **Test → Test Explorer → Run All**. These tests do not need SQL Server: the repository is mocked.

| File | What it tests |
|---|---|
| `StudentsControllerTests.cs` | valid CRUD results (200/201/204), null body and invalid id (400), not found (404), missing user id (401), repository exceptions |
| `StudentRequestValidationTests.cs` | Data Annotations: required fields, invalid email, future DOB |
| `AuthServiceTests.cs` | BCrypt hash saved (not plain text), duplicate email, login with correct, wrong and unknown details |
| `ExceptionHandlingMiddlewareTests.cs` | exceptions become 500/400 JSON without leaking details |
| `RoleAuthorizationTests.cs` | `[Authorize]` attributes, plus real HTTP: no token → 401, Student GET → 200, Student POST/PUT/DELETE → 403, Teacher POST → 201, invalid body → 400, DB failure → 500 JSON |

### Frontend: Jasmine + Karma (16 tests)
```powershell
cd App1-AdoNet\client
npm test
```
Karma starts **headless Chrome**, runs all specs once and prints `TOTAL: 16 SUCCESS`.
Use `npm run test:watch` to re-run the tests every time you save a file.

| Spec | What it tests |
|---|---|
| `student.service.spec.js` | success (200 list), error (400), PUT/DELETE URLs, interceptor adds the `Bearer` token, 401 → token removed + redirect to `/login` |
| `auth.service.spec.js` | login success stores the token, login failure stores nothing, Student is not a Teacher, expired token, logout |
| `students.controller.spec.js` | list loads, API error message shown, **Teacher sees Add/Edit/Delete**, **Student sees none of them**, add posts `yyyy-MM-dd`, delete 404 shows an error |

Karma uses `CHROME_BIN` if it is set; otherwise `karma.conf.js` uses the default path `C:\Program Files\Google\Chrome\Application\chrome.exe`. If Chrome is installed elsewhere, set it first:
`$env:CHROME_BIN = "C:\Program Files\Google\Chrome\Application\chrome.exe"`

## Postman

1. Start the API (step 3 above).
2. In Postman: **Import** → select both files in `App1-AdoNet/Postman/`:
   - `StudentMgmt-App1.postman_collection.json`
   - `StudentMgmt-App1.postman_environment.json`
3. In the top-right environment dropdown, choose **StudentMgmt - App1 ADO.NET (local)**.
4. Run the requests **from top to bottom**, or right-click the collection → **Run collection**.

| # | Request | Expected |
|---|---|---|
| 1 | Register Teacher / Register Student | 201 (or 409 if they already exist) |
| 2 | Login Student | 200. The test script saves the token into `{{token}}` |
| 3 | GET students WITHOUT token | 401 |
| 4 | GET students as Student | 200 |
| 5 | POST student as Student | 403 |
| 6 | Login Teacher | 200 (`{{token}}` is replaced) |
| 7 | POST student | 201 (`{{studentId}}` saved) |
| 8 | POST invalid body | 400 + field errors |
| 9 | GET students | 200 |
| 10 | PUT student | 204 |
| 11 | PUT unknown id | 404 |
| 12 | DELETE student | 204 |

The collection uses **Bearer `{{token}}`** at collection level, so every request sends the saved token automatically.
Requests that must not send it use *No Auth*.

If you use the Postman **web** app, keep the **Postman Desktop Agent** running so it can reach `localhost`.

## Removing the auth endpoints

Registration and login are kept separate so they can be removed cleanly if the mentor says no.
**Keep** JWT *validation* (Program.cs section 4), `Settings/JwtSettings.cs`, the `Jwt` section in `appsettings.json`
and the `Users`/`Roles` tables. The student endpoints still need a valid token and a `Users` row for `CreatedBy`.

**Delete these files** (each one starts with a comment `AUTH FILE (removable)`):

| File |
|---|
| `src/StudentMgmt.Api/Controllers/AuthController.cs` |
| `src/StudentMgmt.Api/Services/IAuthService.cs` |
| `src/StudentMgmt.Api/Services/AuthService.cs` |
| `src/StudentMgmt.Api/Services/IJwtTokenGenerator.cs` |
| `src/StudentMgmt.Api/Services/JwtTokenGenerator.cs` |
| `src/StudentMgmt.Api/Repositories/IUserRepository.cs` |
| `src/StudentMgmt.Api/Repositories/UserRepository.cs` |
| `src/StudentMgmt.Api/Models/User.cs` |
| `src/StudentMgmt.Api/DTOs/AuthDtos.cs` |
| `tests/StudentMgmt.Api.Tests/AuthServiceTests.cs` |

**Change `src/StudentMgmt.Api/Program.cs`:**
- delete line 9: `using StudentMgmt.Api.Services;`
- delete the block between `// ---- AUTH (removable)` and `// ---- END AUTH ----` (lines 48–52, three `AddScoped` lines).

**Optional:** remove `BCrypt.Net-Next` from `StudentMgmt.Api.csproj`, since only AuthService uses it.

**Frontend** (`src/StudentMgmt.Api/wwwroot`):
- delete `app/views/register.html` and `app/controllers/register.controller.js`, and remove its `<script>` line in `index.html`;
- in `app/app.module.js`, remove the `.when('/register', …)` route;
- in `index.html`, remove the `Register` link;
- `authService.register` / `authService.login` (in `app/services/auth.service.js`) call the removed endpoints.
  Point `login` at whatever token source the mentor specifies, or remove the login page too.
- in `client/test/auth.service.spec.js`, delete the two `login …` tests.

**Postman:** delete the *Register* and *Login* requests and paste a token into the `token` environment variable by hand.

Then run `dotnet build`, `dotnet test` and `npm test` again. Everything else keeps working.
