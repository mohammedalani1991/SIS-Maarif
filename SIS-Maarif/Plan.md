# Student Information System (SIS) - Project Specification

## Role
You are a senior software architect and database designer with deep expertise in ASP.NET Core MVC and SQL Server, building production systems for academic institutions.

## Project Overview
Design and scaffold a complete Student Information System (SIS) to manage student marks and academic records for ~1,700 students. The Ministry's system is down, so this needs to be **simple, fast, reliable, and deployable quickly**.

## Technology Stack
- **ASP.NET Core 10** (MVC only - NO Web APIs)
- **SQL Server** (with Entity Framework Core)
- **Razor Views** (server-side rendering)
- **Excel import/export** capabilities
- Single-user/admin-only (no authentication needed initially)

## Academic Structure (Hierarchical)

```
Academic Year (e.g., 2025-2026)
└── Semester (First/Second)
    └── Stage (First/Second/Third/Fourth year)
        └── Course
            └── Students (manual enrollment)
```

### Key Relationships:
- Each **Semester** belongs to one **Academic Year**
- Each **Course** belongs to one **Semester** AND one **Stage**
- Each **Student** belongs to one **Stage**
- **Enrollment is manual** - not all students in a stage take the same courses
- Students enroll in courses based on their stage and the course's semester

## Marks Structure (Dynamic per Course)

### Key Requirement: **Flexible Mark Components**

Each course defines its **own mark breakdown**. Not all courses have the same components.

### Examples:
- **Course A**: Quiz (10) + Midterm (15) + Practical (25) + Final (50) = 100
- **Course B**: Project (20) + Report (10) + Midterm (20) + Final (50) = 100  
- **Course C**: Quiz (10) + Midterm (40) + Final (50) = 100

### Structure:
1. **Course Configuration** - Each course defines:
   - Which mark components it uses (Quiz, Project, Report, Practical, Midterm)
   - Maximum marks for each component
   - **Semester Work total must = 50 marks**
   - **Final Exam = 50 marks**
   - **Total = 100 marks**

2. **Mark Entry** - For each student enrollment:
   - Only show/enter marks for components enabled in that course
   - System validates that component totals match course configuration
   - Auto-calculate semester work and total degree

### Database Design Requirements:

**Option 1: Flexible Schema (Recommended)**
```
CourseMarkComponents table:
- CourseId (FK)
- ComponentType (enum: Quiz, Project, Report, Practical, Midterm)
- MaxMarks (decimal)
- IsEnabled (bool)

StudentMarks table:
- EnrollmentId (FK)
- ComponentType (enum)
- MarksObtained (decimal)
```

**Option 2: JSON Configuration**
```
Courses table includes:
- MarkComponentsConfig (JSON) - stores enabled components and max marks

StudentMarks table:
- EnrollmentId (FK)
- MarksData (JSON) - stores all component marks
```

**Choose the option that provides:**
- Easy mark entry (grid view showing only relevant components)
- Simple Excel import/export
- Clear validation rules
- Good performance

### UI Implications:
- **Course Setup Page**: Admin configures which components each course uses
- **Mark Entry Grid**: Dynamically shows only enabled columns per course
- **Excel Templates**: Generate course-specific templates with only relevant columns
- **Validation**: Ensure semester work components sum to 50 marks

### Excel Import Format Example:

For a course with Quiz + Midterm + Practical + Final:
```
StudentID | Quiz | Midterm | Practical | Final
12345     | 8    | 12      | 22        | 45
12346     | 9    | 14      | 24        | 48
```

For a course with only Project + Report + Midterm + Final:
```
StudentID | Project | Report | Midterm | Final
12345     | 18      | 9      | 20      | 46
12346     | 19      | 10     | 21      | 47
```

## Database Requirements

Design a **normalized SQL Server schema** with:

1. **Tables** for:
   - Academic Years
   - Semesters
   - Stages
   - Courses
   - Course Mark Components (dynamic configuration)
   - Students
   - Enrollments (many-to-many: Students ↔ Courses)
   - Student Marks (flexible per course configuration)

2. **Relationships**:
   - Clear foreign keys
   - Proper indexes for performance (~1,700 students)
   - Cascading rules where appropriate

3. **Naming Conventions**:
   - Use clear, consistent names
   - Follow C# conventions (PascalCase for entities)

## Entity Models (ASP.NET Core)

Provide **POCO classes** with:
- Navigation properties for relationships
- Data annotations for validation
- Computed properties (e.g., `TotalDegree`, `SemesterWork`)
- Display attributes for UI labels
- Support for dynamic mark components

Example computed property:
```csharp
public decimal SemesterWork => CalculateSemesterWork(); // based on course configuration
public decimal TotalDegree => SemesterWork + FinalExam;
```

## Core Features (MVP)

### 1. Course Mark Configuration
- Define which mark components each course uses
- Set maximum marks for each component
- Validate that semester work components = 50 marks
- Preview mark entry grid based on configuration

### 2. Bulk Excel Import
- Import student enrollments (Student ID, Course ID)
- Import marks (Student ID, Course ID, dynamic mark components)
- Generate course-specific Excel templates with only relevant columns
- Validation and error reporting
- Use **EPPlus** or **ClosedXML** library

### 3. Mark Entry & Editing
- View all students enrolled in a course
- Dynamically display only enabled mark components for that course
- Edit marks in a grid/table format
- Auto-calculate totals based on course configuration
- Save changes to database

### 4. Reports & Export
**Priority reports:**
- **Student Transcript** - all courses for one student (with totals)
- **Course Grade Sheet** - all students in one course with all mark components (exportable to Excel)
- **Stage-wide Statistics** - average, min, max per course

All reports must be **exportable to Excel**.

## What to Deliver

1. **Complete SQL Server Schema**:
   - CREATE TABLE statements
   - Foreign keys and indexes
   - Sample data insert scripts (for testing)
   - Support for dynamic mark components

2. **Entity Framework Models**:
   - All entity classes
   - DbContext configuration
   - Fluent API configurations if needed
   - Models for course mark configuration

3. **EF Core Migrations**:
   - Initial migration ready to run
   - Seeding data for Academic Years, Semesters, Stages

4. **MVC Controllers & Views**:
   - **CoursesController** - manage courses and mark configuration
   - **StudentsController** - manage students
   - **EnrollmentsController** - manual enrollment
   - **MarksController** - bulk import, view/edit, export (dynamic columns)
   - **ReportsController** - transcripts, grade sheets, statistics

5. **Excel Import/Export Service**:
   - Service class for reading Excel (enrollments, marks)
   - Service class for generating Excel exports
   - **Dynamic template generation** based on course mark configuration
   - Template Excel files for import

6. **Course Mark Configuration**:
   - UI for setting up mark components per course
   - Validation that semester work = 50 marks
   - Preview of mark entry grid based on configuration
   - Ability to enable/disable components per course

7. **Dynamic Excel Templates**:
   - Generate course-specific import templates
   - Include only enabled mark components
   - Validation on import
   - Error reporting for invalid data

8. **Razor Views**:
   - Simple, clean Bootstrap-based UI
   - **Dynamic grid layouts** for mark entry (showing only relevant components)
   - Forms for filters (by course, by student, by stage)
   - Course configuration interface

## Design Principles

✅ **Keep it simple** - no over-engineering  
✅ **Flexibility** - dynamic mark components per course  
✅ **Performance** - efficient queries for 1,700 students  
✅ **Data integrity** - proper validation and constraints  
✅ **Easy maintenance** - clear code, good naming  
✅ **Quick deployment** - ready to run with minimal setup  

❌ **Avoid**:
- Microservices
- CQRS patterns
- Web APIs
- Complex authorization (single admin user)
- Over-abstraction

## File Structure Expected

```
/Data
  - ApplicationDbContext.cs
  - Entities/ (all entity models including CourseMarkComponent)
  - Enums/ (MarkComponentType enum)
/Services
  - ExcelImportService.cs
  - ExcelExportService.cs
  - ReportService.cs
  - MarkCalculationService.cs
/Controllers
  - MarksController.cs
  - StudentsController.cs
  - CoursesController.cs
  - EnrollmentsController.cs
  - ReportsController.cs
/Views
  - Marks/ (Index, Edit, Import - with dynamic columns)
  - Students/ (Index, Details)
  - Courses/ (Index, Details, ConfigureMarks)
  - Reports/ (Transcript, GradeSheet, Statistics)
/Migrations
  - Initial migration
/wwwroot
  - Excel templates (dynamically generated per course)
```

## Success Criteria

The system must allow admin to:
1. Set up academic year → semesters → stages → courses
2. **Configure mark components for each course** (which components, max marks)
3. Import student list and enrollments from Excel
4. **Generate course-specific Excel templates** for mark import
5. Import marks from Excel (with validation)
6. View and manually edit marks for any course (showing only relevant components)
7. Generate and export student transcripts
8. Generate and export course grade sheets
9. View stage-wide statistics

## Notes
- This is an **internal system** for university staff
- Target: University of Al-Maaref, Iraq (~1,700 students)
- Must be deployable quickly (Ministry system is down)
- **Critical**: Each course has different mark components - system must be fully flexible
- Future expansion: more reports, transcript templates, grade letters

---

**Start by providing:**
1. Complete database schema with explanations (including dynamic mark components)
2. All entity models with navigation properties
3. DbContext setup
4. Initial migration code
5. Explanation of how dynamic mark components are handled

Then we'll build the controllers, services, and views with dynamic column support.

