# Student Information System (SIS) - University of Al-Maaref

## 🎯 Project Status

### ✅ COMPLETED COMPONENTS

#### 1. Database Layer
- ✅ Entity models for all tables (AcademicYear, Semester, Stage, Course, Student, Enrollment, StudentMark, CourseMarkComponent)
- ✅ ApplicationDbContext with full entity configurations
- ✅ Proper relationships, indexes, and constraints
- ✅ Enum for MarkComponentType
- ✅ Initial migration created
- ✅ Seed data for Stages, Academic Year, and Semesters

#### 2. Services Layer
- ✅ ExcelImportService - Import students, enrollments, and marks from Excel
- ✅ ExcelExportService - Export reports and generate course-specific templates
- ✅ ReportService - Generate statistics and transcript data

#### 3. Controllers
- ✅ CoursesController - Full CRUD + Configure Mark Components
- ✅ StudentsController - Full CRUD + Excel import
- ✅ EnrollmentsController - Manage enrollments + Bulk enroll
- ✅ MarksController - View/Edit marks + Excel import/export
- ✅ ReportsController - Transcripts, grade sheets, statistics

#### 4. User Interface
- ✅ Updated layout with navigation
- ✅ Dashboard (Home/Index)
- ✅ Course mark configuration view (Courses/ConfigureMarks) - **KEY FEATURE**
- ✅ Marks grid view (Marks/Index) with dynamic columns - **KEY FEATURE**

---

## 🔧 SETUP INSTRUCTIONS

### Prerequisites
- .NET 10 SDK
- SQL Server (LocalDB, Express, or Full)
- Visual Studio 2022 or VS Code

### Step 1: Database Configuration

1. Update the connection string in `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER;Database=SIS_Maarif;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  }
}
```

**Connection String Examples:**
- LocalDB: `Server=(localdb)\\mssqllocaldb;Database=SIS_Maarif;...`
- SQL Express: `Server=.\\SQLEXPRESS;Database=SIS_Maarif;...`
- Full SQL Server: `Server=localhost;Database=SIS_Maarif;...`
- Remote: `Server=YOUR_IP,1433;Database=SIS_Maarif;User Id=sa;Password=YourPassword;...`

### Step 2: Apply Database Migration

```bash
cd SIS-Maarif
dotnet ef database update
```

This will:
- Create the database
- Create all tables with proper relationships
- Seed initial data (Stages, Academic Year 2025-2026, Semesters)

### Step 3: Run the Application

```bash
dotnet run
```

Navigate to `https://localhost:5001` or the URL shown in the console.

---

## 📋 REMAINING VIEWS TO CREATE

While the core functionality is complete, you'll need to create additional CRUD views for a complete system. Here's the list:

### Courses Views
- [x] ConfigureMarks.cshtml - **DONE**
- [ ] Index.cshtml - List all courses with filters
- [ ] Create.cshtml - Add new course
- [ ] Edit.cshtml - Edit course details
- [ ] Details.cshtml - View course details
- [ ] Delete.cshtml - Confirm deletion

### Students Views
- [ ] Index.cshtml - List all students with search/filter
- [ ] Create.cshtml - Add new student
- [ ] Edit.cshtml - Edit student details
- [ ] Details.cshtml - View student details with enrollments
- [ ] Delete.cshtml - Confirm deletion
- [ ] Import.cshtml - Upload Excel file for bulk import

### Enrollments Views
- [ ] Index.cshtml - List enrollments with filters
- [ ] Create.cshtml - Enroll student in course
- [ ] BulkEnroll.cshtml - Enroll all students from a stage
- [ ] Import.cshtml - Upload Excel for bulk enrollment

### Marks Views
- [x] Index.cshtml - **DONE** (Dynamic grid view)
- [ ] Edit.cshtml - Edit marks in grid format with dynamic columns
- [ ] Import.cshtml - Upload Excel for bulk mark import

### Reports Views
- [ ] Index.cshtml - Report selection dashboard
- [ ] StudentTranscript.cshtml - Student transcript with all courses
- [ ] CourseGradeSheet.cshtml - Course grade sheet with all students
- [ ] StageStatistics.cshtml - Statistics for all courses in a stage

---

## 🎨 VIEW CREATION GUIDE

### Standard CRUD View Pattern

All views should follow Bootstrap 5 styling. Here's a template pattern:

#### Index View Example
```cshtml
@model IEnumerable<EntityType>

<h2>Entity List</h2>
<a asp-action="Create" class="btn btn-primary">Create New</a>

<table class="table table-striped">
    <thead>
        <tr>
            <th>Column 1</th>
            <th>Actions</th>
        </tr>
    </thead>
    <tbody>
        @foreach (var item in Model)
        {
            <tr>
                <td>@item.Property</td>
                <td>
                    <a asp-action="Edit" asp-route-id="@item.Id">Edit</a>
                    <a asp-action="Details" asp-route-id="@item.Id">Details</a>
                    <a asp-action="Delete" asp-route-id="@item.Id">Delete</a>
                </td>
            </tr>
        }
    </tbody>
</table>
```

#### Create/Edit View Example
```cshtml
@model EntityType

<h2>Create Entity</h2>

<form asp-action="Create" method="post">
    <div asp-validation-summary="ModelOnly" class="text-danger"></div>

    <div class="form-group">
        <label asp-for="PropertyName"></label>
        <input asp-for="PropertyName" class="form-control" />
        <span asp-validation-for="PropertyName" class="text-danger"></span>
    </div>

    <button type="submit" class="btn btn-primary">Save</button>
    <a asp-action="Index" class="btn btn-secondary">Cancel</a>
</form>

@section Scripts {
    @{await Html.RenderPartialAsync("_ValidationScriptsPartial");}
}
```

---

## 🔑 KEY FEATURES ALREADY IMPLEMENTED

### 1. Dynamic Mark Components
Each course can define its own mark breakdown. See `Courses/ConfigureMarks` view:
- Semester work components must total 50 marks
- Final exam is fixed at 50 marks
- Real-time validation
- Preview of enabled components

### 2. Dynamic Mark Entry Grid
The `Marks/Index` view dynamically displays only the enabled mark components for the selected course:
- Columns adjust based on course configuration
- Shows semester work total and grand total
- Color-coded pass/fail indicators
- Statistics row

### 3. Excel Import/Export
- **Import Students:** Bulk upload students from Excel
- **Import Enrollments:** Bulk enrollment from Excel
- **Import Marks:** Course-specific templates with only relevant columns
- **Export Templates:** Auto-generated Excel templates per course
- **Export Grade Sheets:** Full course reports with all students
- **Export Transcripts:** Individual student transcripts

### 4. Flexible Enrollment
- Manual enrollment (one student at a time)
- Bulk enrollment (all students in a stage)
- Excel import (custom lists)

---

## 📊 SAMPLE DATA

### Create Sample Course with Mark Configuration

1. Navigate to **Courses > Create**
2. Enter:
   - Name: "Programming Fundamentals"
   - Code: "CS101"
   - Semester: "First Semester"
   - Stage: "First Year"
   - Credit Hours: 3
3. Click **Save**
4. You'll be redirected to **Configure Marks**
5. Enable components:
   - Quiz: 10 marks
   - Midterm: 15 marks
   - Practical: 25 marks
   - Final: 50 marks (auto-enabled)
6. Click **Save Configuration**

### Import Students

1. Navigate to **Students > Import**
2. Download the template
3. Fill in student data:
   ```
   StudentID | FullName      | Email              | PhoneNumber | StageNumber
   12345     | John Doe      | john@example.com   | 07701234567 | 1
   12346     | Jane Smith    | jane@example.com   | 07701234568 | 1
   ```
4. Upload the file

### Import Marks

1. Navigate to **Marks > Index**
2. Select course "CS101"
3. Click **Download Template**
4. Template will have columns: StudentID | Quiz | Midterm | Practical | Final
5. Fill in marks and upload

---

## 🏗️ ARCHITECTURE OVERVIEW

### Entity Relationships
```
AcademicYear (1) ──> (N) Semester
Semester (1) ──> (N) Course
Stage (1) ──> (N) Course
Stage (1) ──> (N) Student
Course (1) ──> (N) CourseMarkComponent
Course (1) ──> (N) Enrollment
Student (1) ──> (N) Enrollment
Enrollment (1) ──> (N) StudentMark
```

### Mark Component System
```
Course
  └─> CourseMarkComponent (Quiz, 10)
  └─> CourseMarkComponent (Midterm, 15)
  └─> CourseMarkComponent (Practical, 25)
  └─> CourseMarkComponent (Final, 50) [Required]

Enrollment
  └─> StudentMark (Quiz, 8)
  └─> StudentMark (Midterm, 12)
  └─> StudentMark (Practical, 22)
  └─> StudentMark (Final, 45)

Calculated:
  Semester Work = 8 + 12 + 22 = 42
  Total = 42 + 45 = 87
```

---

## 🚀 DEPLOYMENT CHECKLIST

- [ ] Update connection string for production SQL Server
- [ ] Run `dotnet ef database update`
- [ ] Test all CRUD operations
- [ ] Test Excel import/export
- [ ] Import production data (students, courses)
- [ ] Configure mark components for all courses
- [ ] Bulk enroll students
- [ ] Train users on mark entry
- [ ] Set up backup schedule for database

---

## 📞 SUPPORT

For issues or questions:
1. Check controller actions to understand expected parameters
2. Review service classes for business logic
3. Examine entity models for data structure
4. Check migration files for database schema

---

## 📝 TODO FOR COMPLETION

1. **Create remaining CRUD views** - Use the patterns above
2. **Test complete workflow:**
   - Create courses → Configure marks → Enroll students → Enter marks → Generate reports
3. **Add data validation** on client side (jQuery validation)
4. **Enhance UI** with icons, better styling, confirmation dialogs
5. **Add search/filter functionality** to list views
6. **Implement pagination** for large datasets
7. **Add audit logging** (optional)
8. **Create user manual** for staff

---

## ⚡ QUICK START WORKFLOW

1. **Setup Database** → Run migration
2. **Create Courses** → Configure mark components
3. **Import Students** → Or create manually
4. **Enroll Students** → Bulk or manual
5. **Import/Enter Marks** → Excel or manual grid
6. **Generate Reports** → Transcripts, grade sheets, statistics

---

**System is ready for deployment once remaining views are created!**
**Core functionality (dynamic marks, Excel import/export, calculations) is fully implemented.**
