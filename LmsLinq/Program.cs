using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);

// Q01
{
    var today = new DateTime(2026, 3, 15);
    var cutoff = today.AddDays(-30);

    // 1) Method syntax
    var q01Method = db.StudentList
        .Where(student => student != null
            && student.AdmissionDate.Year == 2025
            && student.User != null
            && (!student.User.LastLoginAtUtc.HasValue
                || student.User.LastLoginAtUtc.Value <= cutoff))
        .OrderBy(student => student.User!.LastLoginAtUtc.HasValue ? 1 : 0)
        .ThenBy(student => student.User!.LastLoginAtUtc ?? DateTime.MinValue)
        .ThenBy(student => student.StudentNumber)
        .Select(student => new
        {
            StudentNumber = student.StudentNumber ?? "",
            FullName = $"{student.User!.FirstName} {student.User.LastName}".Trim(),
            LastLogin = student.User.LastLoginAtUtc.HasValue
                ? student.User.LastLoginAtUtc.Value.ToString("yyyy-MM-dd")
                : "never"
        })
        .Take(9)
        .ToList();

    // 2) Query syntax
    var q01Query = (
        from student in db.StudentList
        where student != null
            && student.AdmissionDate.Year == 2025
            && student.User != null
            && (!student.User.LastLoginAtUtc.HasValue
                || student.User.LastLoginAtUtc.Value <= cutoff)
        orderby student.User!.LastLoginAtUtc.HasValue ? 1 : 0,
            student.User!.LastLoginAtUtc ?? DateTime.MinValue,
            student.StudentNumber
        select new
        {
            StudentNumber = student.StudentNumber ?? "",
            FullName = $"{student.User!.FirstName} {student.User.LastName}".Trim(),
            LastLogin = student.User.LastLoginAtUtc.HasValue
                ? student.User.LastLoginAtUtc.Value.ToString("yyyy-MM-dd")
                : "never"
        }
    ).Take(9).ToList();

    Console.WriteLine("=== Q01 (Method syntax) ===");
    foreach (var item in q01Method)
    {
        Console.WriteLine($"{item.StudentNumber}  {item.FullName}  last login: {item.LastLogin}");
    }

    Console.WriteLine("=== Q01 (Query syntax) ===");
    foreach (var item in q01Query)
    {
        Console.WriteLine($"{item.StudentNumber}  {item.FullName}  last login: {item.LastLogin}");
    }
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
            && section.Term.TermCode == "2026-SPRING"
            && section.Capacity > 0)
        .Select(section => new
        {
            SectionCode = section.SectionCode ?? "",
            EnrolledCount = (section.Enrollments ?? []).Count(enrollment =>
                enrollment != null
                && enrollment.WaitlistPosition == null
                && enrollment.EnrollmentStatusId == enrolledStatusId),
            Capacity = section.Capacity,
            NextWaitlisted = (section.Enrollments ?? [])
                .Where(enrollment => enrollment != null
                    && enrollment.WaitlistPosition.HasValue
                    && enrollment.Student != null)
                .OrderBy(enrollment => enrollment.WaitlistPosition!.Value)
                .FirstOrDefault()
        })
        .Where(item => item.EnrolledCount < item.Capacity && item.NextWaitlisted != null)
        .OrderBy(item => item.SectionCode)
        .Take(6)
        .ToList();

    Console.WriteLine("=== Q10 ===");
    foreach (var item in q10Result)
    {
        var studentNumber = item.NextWaitlisted!.Student?.StudentNumber ?? "";
        var waitlistPosition = item.NextWaitlisted.WaitlistPosition!.Value;
        Console.WriteLine($"{item.SectionCode}: promote {studentNumber} (waitlist #{waitlistPosition})");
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

// Q12
{
    const string invoiceNumber = "INV-2026-SPRING-S202100014";

    var invoice = db.InvoiceList
        .FirstOrDefault(invoiceItem => invoiceItem != null && invoiceItem.InvoiceNumber == invoiceNumber);

    Console.WriteLine("=== Q12 ===");
    if (invoice != null)
    {
        var invoiceLines = (invoice.Items ?? [])
            .Where(line => line != null)
            .OrderBy(line => line.Id)
            .Select(line => new
            {
                Description = line.Description ?? "",
                Amount = line.LineAmount ?? (line.Quantity * line.UnitPrice)
            })
            .ToList();

        foreach (var line in invoiceLines)
        {
            Console.WriteLine($"{line.Description}  {line.Amount:0.##}");
        }

        var invoicePayments = (invoice.Payments ?? [])
            .Where(payment => payment != null)
            .ToList();

        var totalAmount = invoice.TotalAmount;
        var paidAmount = invoicePayments.Count > 0
            ? invoicePayments.Sum(payment => payment.Amount)
            : invoice.PaidAmount;
        var remainingAmount = totalAmount - paidAmount;

        Console.WriteLine($"Total {totalAmount:0.##}  Paid {paidAmount:0.0}  Remaining {remainingAmount:0.0}");
    }
    else
    {
        Console.WriteLine($"Invoice {invoiceNumber} not found.");
    }
}

// Q13
{
    const int batchSize = 100;

    var unpaidStudentEmails = db.InvoiceList
        .Where(invoice => invoice != null
            && invoice.TotalAmount > invoice.PaidAmount
            && invoice.Student != null
            && invoice.Student.User != null
            && !string.IsNullOrWhiteSpace(invoice.Student.User.Email))
        .Select(invoice => invoice.Student.User.Email.Trim())
        .Distinct()
        .OrderBy(email => email, StringComparer.OrdinalIgnoreCase)
        .ToList();

    var emailBatches = unpaidStudentEmails
        .Chunk(batchSize)
        .ToList();

    Console.WriteLine("=== Q13 ===");
    for (int batchIndex = 0; batchIndex < emailBatches.Count; batchIndex++)
    {
        var currentBatch = emailBatches[batchIndex];
        var firstEmail = currentBatch.FirstOrDefault() ?? "";
        var lastEmail = currentBatch.LastOrDefault() ?? "";
        Console.WriteLine($"batch {batchIndex + 1} of {currentBatch.Length}: [{firstEmail}] .. [{lastEmail}]");
    }
}

// Q14
{
    const string studentNumber = "S202400059";

    var student = db.StudentList
        .FirstOrDefault(item => item != null && item.StudentNumber == studentNumber);

    Console.WriteLine("=== Q14 ===");
    if (student != null)
    {
        var passedGradesByCourseId = (student.Enrollments ?? [])
            .Where(enrollment => enrollment != null
                && enrollment.Section != null
                && enrollment.Section.Course != null
                && enrollment.FinalScore.HasValue
                && enrollment.FinalScore.Value >= enrollment.Section.Course.PassingScore)
            .GroupBy(enrollment => enrollment.Section.CourseId)
            .ToDictionary(
                group => group.Key,
                group => group.Max(enrollment => enrollment.FinalScore!.Value));

        var activeMemberships = (student.Memberships ?? [])
            .Where(membership => membership != null && membership.IsActive && !membership.IsDeleted)
            .ToList();

        var programIds = activeMemberships
            .Select(membership => membership.ProgramId)
            .Distinct()
            .ToHashSet();

        var programCourses = db.ProgramCourseList
            .Where(programCourse => programCourse != null
                && programIds.Contains(programCourse.ProgramId)
                && programCourse.Course != null)
            .Select(programCourse => programCourse.Course)
            .Distinct()
            .ToList();

        var eligibleCourses = programCourses
            .Where(course => !passedGradesByCourseId.ContainsKey(course.Id))
            .Where(course =>
            {
                var prerequisites = db.CoursePrerequisiteList
                    .Where(prerequisite => prerequisite != null && prerequisite.CourseId == course.Id)
                    .ToList();

                return prerequisites.All(prerequisite =>
                    passedGradesByCourseId.TryGetValue(prerequisite.PrerequisiteCourseId, out var bestScore)
                    && bestScore >= prerequisite.MinimumGradePercent);
            })
            .OrderBy(course => course.Code)
            .ToList();

        var programCode = activeMemberships
            .Select(membership => membership.Program?.Code)
            .FirstOrDefault(code => !string.IsNullOrWhiteSpace(code)) ?? "";

        Console.WriteLine($"{programCode}, passed {passedGradesByCourseId.Count} courses");
        Console.WriteLine(string.Join(", ", eligibleCourses.Select(course => course.Code)));
    }
    else
    {
        Console.WriteLine($"Student {studentNumber} not found.");
    }
}

// Q15
{
    const byte enrolledStatusId = 1;
    const byte absentStatusId = 2;

    var q15Result = db.EnrollmentList
        .Where(enrollment => enrollment != null
            && enrollment.EnrollmentStatusId == enrolledStatusId
            && enrollment.WaitlistPosition == null
            && enrollment.Student != null
            && enrollment.Student.CurrentGpa.HasValue
            && enrollment.Student.CurrentGpa.Value < 2.0m
            && enrollment.Section != null
            && enrollment.Section.Term != null
            && enrollment.Section.Term.TermCode == "2026-SPRING"
            && enrollment.Section.Course != null
            && (enrollment.AttendanceRecords ?? []).Any(record =>
                record != null && record.AttendanceStatusId == absentStatusId))
        .Select(enrollment => new
        {
            StudentNumber = enrollment.Student.StudentNumber ?? "",
            Gpa = enrollment.Student.CurrentGpa!.Value,
            CourseCode = enrollment.Section.Course.Code ?? ""
        })
        .Distinct()
        .OrderBy(item => item.Gpa)
        .ThenBy(item => item.StudentNumber)
        .ThenBy(item => item.CourseCode)
        .Take(8)
        .ToList();

    Console.WriteLine($"=== Q15 ({q15Result.Count} rows) ===");
    foreach (var item in q15Result)
    {
        Console.WriteLine($"{item.StudentNumber} {item.Gpa:0.00}  {item.CourseCode}");
    }
}

// Q16
{
    var q16Result = db.EnrollmentList
        .Where(enrollment => enrollment != null
            && enrollment.Section != null
            && enrollment.Section.Term != null
            && enrollment.Section.Term.TermCode == "2025-SPRING"
            && enrollment.Section.Course != null
            && enrollment.Student != null
            && enrollment.AttendanceRecords != null
            && enrollment.AttendanceRecords.Count > 0
            && enrollment.AttendanceRecords.All(record =>
                record != null
                && record.AttendanceStatusId == 1
                && record.MinutesLate == 0))
        .Select(enrollment => new
        {
            StudentNumber = enrollment.Student.StudentNumber ?? "",
            CourseCode = enrollment.Section.Course.Code ?? "",
            SessionsCount = enrollment.AttendanceRecords.Count
        })
        .Distinct()
        .OrderByDescending(item => item.SessionsCount)
        .ThenBy(item => item.StudentNumber)
        .ThenBy(item => item.CourseCode)
        .Take(8)
        .ToList();

    Console.WriteLine($"=== Q16 ===");
    foreach (var item in q16Result)
    {
        Console.WriteLine($"{item.StudentNumber}  {item.CourseCode}  ({item.SessionsCount} sessions)");
    }
}

// Q17
{
    const byte enrolledStatusId = 1;

    var q17Result = db.StudentList
        .Where(student => student != null
            && student.CurrentGpa.HasValue
            && student.CurrentGpa.Value < 2.0m
            && (student.Enrollments ?? []).Any(enrollment =>
                enrollment != null
                && enrollment.EnrollmentStatusId == enrolledStatusId
                && enrollment.WaitlistPosition == null
                && enrollment.Section != null
                && enrollment.Section.Term != null
                && enrollment.Section.Term.TermCode == "2026-SPRING"))
        .Select(student => new
        {
            StudentNumber = student.StudentNumber ?? "",
            Gpa = student.CurrentGpa!.Value,
            OwedAmount = (student.Invoices ?? [])
                .Where(invoice => invoice != null && invoice.TotalAmount > invoice.PaidAmount)
                .Sum(invoice => invoice.TotalAmount - invoice.PaidAmount)
        })
        .Where(item => item.OwedAmount > 0)
        .OrderBy(item => item.Gpa)
        .ThenByDescending(item => item.OwedAmount)
        .ThenBy(item => item.StudentNumber)
        .Take(8)
        .ToList();

    Console.WriteLine($"=== Q17 ===");
    foreach (var item in q17Result)
    {
        Console.WriteLine($"{item.StudentNumber}  GPA {item.Gpa:0.00}  owes {item.OwedAmount:0.0}");
    }
}

// Q18
{
    var q18Result = db.EnrollmentList
        .Where(enrollment => enrollment != null
            && enrollment.FinalScore.HasValue
            && enrollment.Section != null
            && enrollment.Section.Term != null
            && enrollment.Section.Term.TermCode == "2025-SPRING"
            && enrollment.Section.Course != null)
        .GroupBy(enrollment => enrollment.Section.Course.Code ?? "")
        .Select(group => new
        {
            CourseCode = group.Key,
            AverageScore = group.Average(enrollment => enrollment.FinalScore!.Value),
            MinScore = group.Min(enrollment => enrollment.FinalScore!.Value),
            MaxScore = group.Max(enrollment => enrollment.FinalScore!.Value)
        })
        .OrderBy(item => item.AverageScore)
        .Take(5)
        .ToList();

    Console.WriteLine("=== Q18 ===");
    foreach (var item in q18Result)
    {
        Console.WriteLine($"{item.CourseCode}  avg {item.AverageScore:0.00}  min {item.MinScore:0.00}  max {item.MaxScore:0.00}");
    }
}


// Q20
{
    const byte enrolledStatusId = 1;

    var q20Result = db.SectionList
        .Where(section => section != null
            && section.Term != null
            && section.Term.TermCode == "2026-SPRING"
            && section.Course != null
            && section.Capacity > 0)
        .GroupBy(section => section.Course.Code ?? "")
        .Where(group =>
            group.All(section =>
            {
                var enrolledCount = (section.Enrollments ?? []).Count(enrollment =>
                    enrollment != null
                    && enrollment.WaitlistPosition == null
                    && enrollment.EnrollmentStatusId == enrolledStatusId);
                return (enrolledCount * 100.0 / section.Capacity) >= 80.0;
            })
            && group.Any(section =>
                (section.Enrollments ?? []).Any(enrollment => enrollment != null && enrollment.WaitlistPosition != null)))
        .Select(group => new
        {
            CourseCode = group.Key,
            SectionsCount = group.Count()
        })
        .Take(5)
        .ToList();

    Console.WriteLine("=== Q20 ===");
    foreach (var item in q20Result)
    {
        Console.WriteLine($"{item.CourseCode}: {item.SectionsCount} sections");
    }
}