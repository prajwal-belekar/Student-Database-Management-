# EduTrack — Student Database Management System (Web)
### ASP.NET Core MVC | Dark Dashboard | Local JSON Storage

---

## Features
- Dashboard with live stats and charts
- Add / Edit / Delete / View students
- Search & Filter (name, course, year, GPA range)
- Export all data to CSV
- Data stored locally in `Data/students.json`

---

## Requirements
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- VS Code + C# Dev Kit extension

---

## How to Run

```bash
# 1. Open this folder in VS Code
# 2. Open the integrated terminal (Ctrl + `)
# 3. Restore packages
dotnet restore

# 4. Run the app
dotnet run

# 5. Open your browser at:
#    http://localhost:5000
```

---

## Project Structure

```
StudentWebDMS/
├── Controllers/
│   ├── HomeController.cs       # Dashboard
│   └── StudentsController.cs   # All student CRUD + export
├── Models/
│   └── Student.cs              # Student model + stats model
├── Services/
│   └── StudentService.cs       # File I/O, CRUD, search, stats
├── Views/
│   ├── Shared/_Layout.cshtml   # Sidebar layout
│   ├── Home/Index.cshtml       # Dashboard page
│   └── Students/
│       ├── Index.cshtml        # Student list + search
│       ├── Create.cshtml       # Add student form
│       ├── Edit.cshtml         # Edit student form
│       └── Details.cshtml      # Student profile
├── wwwroot/
│   ├── css/site.css            # Dark dashboard styles
│   └── js/site.js              # Chart.js initializers
├── Data/
│   └── students.json           # ← All data stored here (auto-created)
├── Program.cs
├── appsettings.json
└── StudentWebDMS.csproj
```

---

## Data File
All student records are saved in **`Data/students.json`** automatically.
The file is human-readable and can be backed up or moved freely.
# Student-Database-Management-
