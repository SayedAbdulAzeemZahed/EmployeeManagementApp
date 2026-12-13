# EmployeeManagementApp

A WPF desktop application for managing employee records, with a login screen and full CRUD functionality, backed by a MySQL/MariaDB database (with optional XML/JSON file-based data sources).

## Description

The app opens with a login window; once authenticated, the main window shows a searchable/filterable grid of employees with add, update, delete and search operations. It can switch between three data sources at runtime: a MariaDB/MySQL database, a local XML file, or a local JSON file.

## Tech Stack

- WPF (.NET 8, Windows)
- C#
- MySqlConnector / MySql.Data (MySQL/MariaDB connectivity)
- Newtonsoft.Json / System.Text.Json (JSON file data source)

## Features

- Login screen with basic username/password check before the main window is shown
- Employee CRUD: add, update, delete employee records
- Search/filter employees by ID, first name or last name
- Switchable data source: MariaDB, XML file, or JSON file
- Client-side input validation (required fields, no digits in names, date-of-birth not in the future)

## Architecture Overview

- `App.xaml` / `App.xaml.cs` — application entry point
- `LoginWindow.xaml` / `LoginWindow.xaml.cs` — login dialog shown at startup
- `MainWindow.xaml` / `MainWindow.xaml.cs` — main employee grid and CRUD operations; talks directly to MySQL/MariaDB via `MySqlConnector`, or to local `employees.xml` / `employees.json` files, depending on the selected data source
- `Employee.cs` — employee model implementing `INotifyPropertyChanged` and `IDataErrorInfo` for WPF data binding and validation
- `TextValidationRule.cs` — WPF validation rule used by the input fields

There is no separate data-access/service layer — database and file access are performed directly from the window code-behind, which keeps the project simple but means connection details live alongside the UI code.

## Getting Started

### Prerequisites

- .NET 8 SDK with Windows Desktop workload (WPF)
- A MySQL or MariaDB server (only required if you want to use the database data source — the app also supports local XML/JSON files)

### Setup

1. Clone the repository.
2. Open `EmployeeManagementApp.sln` in Visual Studio (Windows).
3. If you intend to use the MariaDB/MySQL data source, update the placeholder connection details described in Configuration below with your own database host, username and password, and create an `Employees` table matching the fields in `Employee.cs` (`EmployeeID`, `LastName`, `FirstName`, `DateOfBirth`, `Gender`, `Department`).
4. Build and run the project.
5. Log in using the credentials configured in `LoginWindow.xaml.cs` (placeholder values by default — see Configuration).

## Configuration

Connection details and login credentials are placeholder values hardcoded directly in the source, for simplicity:

- `MainWindow.xaml.cs` — `connectionString` field (`Server=localhost;Port=3306;Database=EmployeeDB;Uid=demo_user;Pwd=demo_password;...`)
- `LoginWindow.xaml.cs` — the username/password check in `LoginButton_Click` (`demo_user` / `demo_password`)

**Security note:** the original version of this project had a real external database host and working credentials hardcoded in these two files. Those have been replaced with the placeholder values above before publishing. Real credentials must be supplied (and ideally moved into configuration, e.g. `appsettings.json` or environment variables, rather than left in source) before the app can connect to an actual database or log in successfully.

## Project Context

This repository is part of a personal portfolio showcasing a small WPF desktop CRUD application with multiple pluggable data sources and a simple login flow.

## Author

Sayed Abdul Azeem Zahed — eng.sazeem@gmail.com
