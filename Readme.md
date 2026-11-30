# HostelHub

HostelHub is an ASP.NET Web Forms application for hostel administration and student services. It brings public information, account access, hostel-management screens, and student-facing pages together in one web project.

> **Project status:** This repository contains a working database-backed account registration and login flow, along with a number of demonstration screens. Several student pages are static UI, and several admin management screens use sample records stored in the user's session rather than the SQL database. See [Current implementation notes](#current-implementation-notes) before using it with real data.

## Features

### Public site
- Home page introducing HostelHub and its features
- About and Contact pages
- Contact form that saves messages to the SQL Server `ContactMessages` table

### Accounts: registration to logout
1. A student can register with their name, enrollment number, email, phone, academic details, and hostel details.
2. Server-side validation checks required fields, valid email/phone and enrollment formats, matching passwords, and a password of at least eight characters containing a letter and a number. Duplicate email addresses and enrollment numbers are rejected.
3. Registration creates a `Users` record and a related `Students` record in a database transaction. New accounts are assigned the `Student` role. Passwords are stored as PBKDF2 hashes with individual salts, not as plain text.
4. After registration, the user is sent to the login page. They can sign in using either their email address or enrollment number and password.
5. Login checks the account is active and verifies the password. The user's ID, name, and role are stored in the ASP.NET session. Admin accounts are routed to the admin dashboard; student accounts go to the student dashboard.
6. Selecting **Logout** opens the logout endpoint, which clears and abandons the session and returns the user to the login page.

### Student portal screens
The student area includes pages for a dashboard, profile, room details, complaints, mess menu, mess feedback, and notices. At present, most of these pages are presentation/demo screens and are not fully connected to the database.

### Admin portal screens
The admin area includes a dashboard and screens for student records, rooms, complaints, mess menus, and notices. Some screens provide sample-data workflows such as listing, filtering, editing, and exporting. These records are currently held in ASP.NET session state and are not persisted to the SQL tables.

## Technology
- C# and ASP.NET Web Forms
- .NET Framework 4.7.2
- SQL Server / SQL Server LocalDB
- Bootstrap 5.2.3 and jQuery 3.7.0
- ADO.NET (`System.Data.SqlClient`)

## Prerequisites
- Windows
- Visual Studio with the **ASP.NET and web development** workload
- .NET Framework 4.7.2 Developer Pack / targeting pack
- SQL Server LocalDB (included with many Visual Studio installations), or a SQL Server instance

## Run locally

1. Clone or download this repository and open `HostelHub.slnx` in Visual Studio.
2. Restore the NuGet packages if Visual Studio does not do so automatically.
3. Create the `HostelHub` database in SQL Server LocalDB (or your chosen SQL Server instance).
4. Open `Database/schema.sql` in SQL Server Management Studio or Visual Studio's SQL tooling, select the `HostelHub` database, and execute the script. It creates the tables and inserts starter room and weekly mess-menu data when those tables are empty.
5. Check the `HostelHubDb` connection string in `Web.config`. The checked-in default is configured for LocalDB:

   ```text
   Server=(localdb)\MSSQLLocalDB;Database=HostelHub;Trusted_Connection=True;
   ```

   Update the server/database values if your SQL Server setup differs. Do not commit credentials or production connection strings to a public repository.
6. Set `HostelHub` as the startup project and run it with IIS Express from Visual Studio. The public home page is `Public/Default.aspx`; account pages are under `Account/`.
7. Register a student account and log in. Registration creates student accounts only. To test the admin route, assign an existing user the `Admin` role in the local database, for example:

   ```sql
   UPDATE dbo.Users
   SET Role = 'Admin'
   WHERE Email = 'admin@example.com';
   ```

   Use the email address of the account you registered; this example is a placeholder, not a built-in account.

## Database

The repeatable schema and starter data are in [`Database/schema.sql`](Database/schema.sql). The schema includes users and student profiles, rooms, complaints, mess menus and feedback, notices, fees, attendance, room-change requests, and contact messages. Although several tables are defined, not every table or portal screen is currently wired to database-backed behavior.

## Repository layout

```text
Account/       Registration, login, logout, and password-recovery page
Admin/         Admin dashboard and management screens
Database/      SQL Server schema and starter data
Helpers/       Database access, password hashing, and authentication helpers
Public/        Public home, about, and contact pages
Student/       Student dashboard and service screens
Content/       Site styles and Bootstrap stylesheets
Images/        Site imagery
```

## Current implementation notes

- **Password recovery:** `Account/ForgotPassword.aspx` is present, but its code-behind does not implement password reset.
- **Student pages:** Many student pages currently display hard-coded sample content and do not yet load or save the signed-in student's records.
- **Admin data:** Admin management screens initialize sample records in session state. Edits are not durable across sessions and do not update the corresponding SQL tables.
- **Admin setup:** Public registration creates `Student` accounts. An admin role must be assigned separately in the local database for testing.
- **Production use:** Replace development configuration with secure deployment settings, configure appropriate authentication and authorization, and complete/persist the demo workflows before using real student information.

