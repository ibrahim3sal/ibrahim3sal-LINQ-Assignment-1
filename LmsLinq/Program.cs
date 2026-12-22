using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);

// Q01
var today = new DateTime(2026, 3, 15);
var cutoffUtc = DateTime.SpecifyKind(today.AddDays(-30), DateTimeKind.Utc);

// 1) Method syntax
var q01Method = db.StudentList
    .Where(student => student != null && student.User != null && student.AdmissionDate.Year == 2025)
    .Where(student => student.User.LastLoginAtUtc == null || student.User.LastLoginAtUtc <= cutoffUtc)
    .OrderBy(student => student.User.LastLoginAtUtc ?? DateTime.MinValue)
    .ThenBy(student => student.StudentNumber)
    .Select(student => new
    {
        student.StudentNumber,
        FullName = $"{student.User.FirstName} {student.User.LastName}".Trim(),
        LastLoginLabel = student.User.LastLoginAtUtc.HasValue
            ? student.User.LastLoginAtUtc.Value.ToString("yyyy-MM-dd")
            : "never"
    })
    .ToList();

// 2) Query syntax
var q01Query = (
    from student in db.StudentList
    where student != null && student.User != null && student.AdmissionDate.Year == 2025
    where student.User.LastLoginAtUtc == null || student.User.LastLoginAtUtc <= cutoffUtc
    orderby student.User.LastLoginAtUtc ?? DateTime.MinValue, student.StudentNumber
    select new
    {
        student.StudentNumber,
        FullName = $"{student.User.FirstName} {student.User.LastName}".Trim(),
        LastLoginLabel = student.User.LastLoginAtUtc.HasValue
            ? student.User.LastLoginAtUtc.Value.ToString("yyyy-MM-dd")
            : "never"
    }
).ToList();

Console.WriteLine("=== Q01 (Method) ===");
foreach (var item in q01Method)
{
    Console.WriteLine($"{item.StudentNumber}  {item.FullName}  last login: {item.LastLoginLabel}");
}

Console.WriteLine("=== Q01 (Query) ===");
foreach (var item in q01Query)
{
    Console.WriteLine($"{item.StudentNumber}  {item.FullName}  last login: {item.LastLoginLabel}");
}

// Q02 
{
    var cs101FirstModule = db.CourseModuleList
        .Where(module => module != null && module.Course != null && module.Course.Code == "CS101")
        .OrderBy(module => module.SortOrder)
        .ThenBy(module => module.Id)
        .FirstOrDefault();

    if (cs101FirstModule != null)
    {
        // 1) Method syntax
        var q02Method = db.LessonList
            .Where(lesson => lesson != null && lesson.ModuleId == cs101FirstModule.Id)
            .OrderBy(lesson => lesson.SortOrder)
            .ThenBy(lesson => lesson.Id)
            .Select(lesson => new
            {
                lesson.SortOrder,
                lesson.Title,
                Minutes = lesson.EstimatedMinutes ?? 0
            })
            .ToList();

        var totalMinutesMethod = q02Method.Sum(lesson => lesson.Minutes);

        // 2) Query syntax
        var q02Query = (
            from lesson in db.LessonList
            where lesson != null && lesson.ModuleId == cs101FirstModule.Id
            orderby lesson.SortOrder, lesson.Id
            select new
            {
                lesson.SortOrder,
                lesson.Title,
                Minutes = lesson.EstimatedMinutes ?? 0
            }
        ).ToList();

        var totalMinutesQuery = q02Query.Sum(lesson => lesson.Minutes);

        Console.WriteLine("=== Q02 — Method syntax ===");
        foreach (var item in q02Method)
        {
            Console.WriteLine($"{item.SortOrder}. {item.Title} ({item.Minutes} min)");
        }
        Console.WriteLine($"Total: {totalMinutesMethod} min");
        Console.WriteLine();

        Console.WriteLine("=== Q02 — Query syntax ===");
        foreach (var item in q02Query)
        {
            Console.WriteLine($"{item.SortOrder}. {item.Title} ({item.Minutes} min)");
        }
        Console.WriteLine($"Total: {totalMinutesQuery} min");
    }
}

// Q03
{
    var q03Result = db.SectionList
        .Where(section => section != null && section.Term != null && section.Term.TermCode == "2026-SPRING")
        .Where(section => section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus != null && enrollment.EnrollmentStatus.CountsTowardCapacity) == 0)
        .OrderBy(section => section.SectionCode)
        .Select(section => new
        {
            section.SectionCode,
            CourseTitle = section.Course != null ? section.Course.Title : "",
            section.Capacity
        })
        .ToList();

    Console.WriteLine("=== Q03 ===");
    foreach (var item in q03Result)
    {
        Console.WriteLine($"{item.SectionCode}  {item.CourseTitle}  (capacity {item.Capacity})");
    }
}

// Q04
{
    var q04Result = db.InstructorList
        .Where(instructor => instructor != null && instructor.Department != null && instructor.Department.Code == "SE")
        .OrderBy(instructor => instructor.HireDate)
        .Take(5)
        .Select(instructor => new
        {
            HireDateLabel = instructor.HireDate.ToString("yyyy-MM-dd"),
            FullName = instructor.User != null ? $"{instructor.User.FirstName} {instructor.User.LastName}".Trim() : "",
            Title = instructor.AcademicTitle ?? ""
        })
        .ToList();

    Console.WriteLine("=== Q04 ===");
    foreach (var item in q04Result)
    {
        Console.WriteLine($"{item.HireDateLabel}  {item.FullName}, {item.Title}");
    }
}

// Q05 
{
    var dayOrder = new Dictionary<char, int>
    {
        ['U'] = 0, ['S'] = 0,
        ['M'] = 1,
        ['T'] = 2,
        ['W'] = 3,
        ['R'] = 4,
        ['F'] = 5
    };

    var q05Result = db.EnrollmentList
        .Where(enrollment => enrollment != null
            && enrollment.Student != null && enrollment.Student.StudentNumber == "S202500108"
            && enrollment.Section != null
            && enrollment.Section.Term != null && enrollment.Section.Term.TermCode == "2026-SPRING"
            && enrollment.WaitlistPosition == null)
        .SelectMany(enrollment => enrollment.Section.MeetingSlots.Select(slot => new
        {
            slot.DayCode,
            slot.StartTime,
            slot.EndTime,
            CourseCode = enrollment.Section.Course != null ? enrollment.Section.Course.Code : "",
            CourseTitle = enrollment.Section.Course != null ? enrollment.Section.Course.Title : "",
            Location = enrollment.Section.Location ?? ""
        }))
        .OrderBy(item => dayOrder.GetValueOrDefault(item.DayCode, 99))
        .ThenBy(item => item.StartTime)
        .ToList();

    Console.WriteLine("=== Q05 ===");
    foreach (var item in q05Result)
    {
        Console.WriteLine($"{item.DayCode} {item.StartTime:HH:mm}-{item.EndTime:HH:mm}  {item.CourseCode} {item.CourseTitle}  @ {item.Location}");
    }
}

// Q06

var q06Result = db.SectionInstructorList
    .Where(assignment => assignment != null
        && assignment.Instructor != null && assignment.Instructor.EmployeeNumber == "EMP-2015-1000"
        && assignment.Section != null
        && assignment.Section.Term != null && assignment.Section.Term.TermCode == "2026-SPRING")
    .Select(assignment => assignment.Section)
    .Distinct()
    .Select(section =>
    {
        var enrollments = section.Enrollments ?? [];
        var enrolledCount = enrollments.Count(enrollment =>
            enrollment != null
            && enrollment.WaitlistPosition == null
            && (enrollment.EnrollmentStatus == null || enrollment.EnrollmentStatus.CountsTowardCapacity));
        var waitlistCount = enrollments.Count(enrollment =>
            enrollment != null && enrollment.WaitlistPosition != null);
        var fillPercent = section.Capacity > 0
            ? (int)Math.Round(enrolledCount * 100.0 / section.Capacity)
            : 0;

        return new
        {
            section.SectionCode,
            EnrolledCount = enrolledCount,
            WaitlistCount = waitlistCount,
            section.Capacity,
            FillPercent = fillPercent
        };
    })
    .OrderByDescending(item => item.FillPercent)
    .ThenByDescending(item => item.EnrolledCount)
    .ThenBy(item => item.SectionCode)
    .ToList();

Console.WriteLine("=== Q06 ===");
foreach (var item in q06Result)
{
    Console.WriteLine($"{item.SectionCode}  {item.EnrolledCount}/{item.Capacity} ({item.FillPercent}%)  waitlist {item.WaitlistCount}");
}

// Q07 — Total collected & largest payment per payment method (0 if none, never crash)
{
    var q07Result = db.PaymentMethodList
        .Where(method => method != null)
        .Select(method => new
        {
            method.Name,
            Payments = db.PaymentList.Where(payment => payment != null && payment.PaymentMethodId == method.Id).ToList()
        })
        .Select(entry => new
        {
            entry.Name,
            TotalCollected = entry.Payments.Sum(payment => payment.Amount),
            LargestPayment = entry.Payments.Count > 0 ? entry.Payments.Max(payment => payment.Amount) : 0m
        })
        .OrderByDescending(item => item.TotalCollected)
        .ToList();

    Console.WriteLine("=== Q07 ===");
    foreach (var item in q07Result)
    {
        Console.WriteLine($"{item.Name}: {item.TotalCollected:N0} EGP   largest {item.LargestPayment:N0}");
    }
}

// Q08 — Instructors with no section at all this term (2026-SPRING)
{
    var busyInstructorIds = db.SectionInstructorList
        .Where(assignment => assignment != null
            && assignment.Section != null
            && assignment.Section.Term != null && assignment.Section.Term.TermCode == "2026-SPRING")
        .Select(assignment => assignment.InstructorId)
        .Distinct()
        .ToHashSet();

    var q08Result = db.InstructorList
        .Where(instructor => instructor != null && !busyInstructorIds.Contains(instructor.Id))
        .Select(instructor => new
        {
            DeptCode = instructor.Department != null ? instructor.Department.Code : "",
            FullName = instructor.User != null ? $"{instructor.User.FirstName} {instructor.User.LastName}".Trim() : "",
            Title = instructor.AcademicTitle ?? ""
        })
        .OrderBy(item => item.DeptCode)
        .ThenBy(item => item.FullName)
        .ToList();

    Console.WriteLine("=== Q08 ===");
    foreach (var item in q08Result)
    {
        Console.WriteLine($"{item.DeptCode}  {item.FullName} ({item.Title})");
    }
}

// Q09
{
    const string searchTerm = "data";

    var courseResults = db.CourseList
        .Where(course => course != null
            && ((course.Code ?? "").Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                || (course.Title ?? "").Contains(searchTerm, StringComparison.OrdinalIgnoreCase)))
        .Select(course => new
        {
            Kind = "Course",
            Key = course.Code ?? "",
            Title = course.Title ?? ""
        })
        .ToList();

    var programResults = db.ProgramList
        .Where(program => program != null
            && ((program.Code ?? "").Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                || (program.Name ?? "").Contains(searchTerm, StringComparison.OrdinalIgnoreCase)))
        .Select(program => new
        {
            Kind = "Program",
            Key = program.Code ?? "",
            Title = program.Name ?? ""
        })
        .ToList();

    var departmentResults = db.DepartmentList
        .Where(department => department != null
            && ((department.Code ?? "").Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                || (department.Name ?? "").Contains(searchTerm, StringComparison.OrdinalIgnoreCase)))
        .Select(department => new
        {
            Kind = "Department",
            Key = department.Code ?? "",
            Title = department.Name ?? ""
        })
        .ToList();

    var mixedResults = courseResults
        .Concat(programResults)
        .Concat(departmentResults)
        .ToList();

    var coursesTab = mixedResults
        .Where(entry => entry.Kind == "Course")
        .OrderBy(entry => entry.Key)
        .ToList();

    Console.WriteLine("=== Q09 ===");
    Console.WriteLine($"{mixedResults.Count} results; Courses tab:");
    foreach (var courseItem in coursesTab)
    {
        Console.WriteLine($"{courseItem.Key} {courseItem.Title}");
    }
}

// Q10
{
    const byte enrolledStatusId = 1;

    var q10Result = db.SectionList
        .Where(section => section != null
            && section.Term != null
            && section.Term.TermCode == "2026-SPRING")
        .Select(section =>
        {
            var enrollments = (section.Enrollments ?? [])
                .Where(enrollment => enrollment != null)
                .ToList();

            var enrolledCount = enrollments.Count(enrollment =>
                enrollment.WaitlistPosition == null
                && enrollment.EnrollmentStatusId == enrolledStatusId);

            var nextWaitlisted = enrollments
                .Where(enrollment => enrollment.WaitlistPosition != null)
                .OrderBy(enrollment => enrollment.WaitlistPosition!.Value)
                .ThenBy(enrollment => enrollment.Id)
                .FirstOrDefault();

            return new
            {
                section.SectionCode,
                HasFreeSeats = enrolledCount < section.Capacity,
                NextWaitlisted = nextWaitlisted
            };
        })
        .Where(entry => entry.HasFreeSeats && entry.NextWaitlisted != null)
        .OrderBy(entry => entry.SectionCode)
        .Select(entry => new
        {
            entry.SectionCode,
            StudentNumber = entry.NextWaitlisted!.Student != null
                ? entry.NextWaitlisted.Student.StudentNumber
                : "",
            WaitlistPosition = entry.NextWaitlisted!.WaitlistPosition!.Value
        })
        .ToList();

    Console.WriteLine($"=== Q10 ===");
    foreach (var item in q10Result)
    {
        Console.WriteLine($"{item.SectionCode}: promote {item.StudentNumber} (waitlist #{item.WaitlistPosition})");
    }
}

// Q11
{
    const int pageSize = 10;
    const int pageNumber = 2;

    var q11RosterPage = db.EnrollmentList
        .Where(enrollment => enrollment != null
            && enrollment.Section != null
            && enrollment.Section.SectionCode == "CS101-T6-S1"
            && enrollment.WaitlistPosition == null
            && (enrollment.EnrollmentStatus == null || enrollment.EnrollmentStatus.AllowsAttendance)
            && enrollment.Student != null
            && enrollment.Student.User != null)
        .Select(enrollment => enrollment.Student.User)
        .Distinct()
        .OrderBy(user => user.LastName)
        .ThenBy(user => user.FirstName)
        .ThenBy(user => user.Id)
        .Skip((pageNumber - 1) * pageSize)
        .Take(pageSize)
        .Select(user => $"{user.LastName}, {user.FirstName}")
        .ToList();

    Console.WriteLine("=== Q11 ===");
    Console.WriteLine(string.Join(" | ", q11RosterPage));
}