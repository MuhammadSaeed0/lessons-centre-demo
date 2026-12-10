using Microsoft.EntityFrameworkCore;
using LessonCentre.Api.Domain;

namespace LessonCentre.Api.Data;

/// <summary>
/// بيانات الديمو. كلها بتتولد بنفس الشكل كل مرة (Seed ثابت) عشان العرض يبقى متسق.
/// </summary>
public static class DemoSeeder
{
    private const int RandomSeed = 20261210;

    public static void SeedIfEmpty(AppDbContext db)
    {
        if (db.Centres.IgnoreQueryFilters().Any())
        {
            return;
        }
        using var transaction = db.Database.BeginTransaction();
        Seed(db);
        transaction.Commit();
    }

    private record GroupSeed(
        string Name,
        string Subject,
        string Grade,
        string Teacher,
        decimal Fee,
        string Days,
        string Time,
        string Room,
        DayOfWeek[] SessionDays);

    private static void Seed(AppDbContext db)
    {
        var rnd = new Random(RandomSeed);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        var lastMonth = thisMonth.AddMonths(-1);

        var centre = new Centre
        {
            Slug = "demo",
            Name = "سنتر النخبة",
            Phone = "01X XXXX XXXX",
            Address = null,
            Currency = "EGP"
        };
        db.Centres.Add(centre);
        db.SaveChanges();

        db.Settings.AddRange(
            new Setting { CentreId = centre.Id, Key = "whatsapp.absenceTemplate", Value = "السلام عليكم، {student} غاب النهاردة عن حصة {group}. برجاء المتابعة." },
            new Setting { CentreId = centre.Id, Key = "centre.workingHours", Value = "من 2 العصر لـ 10 بالليل" },
            new Setting { CentreId = centre.Id, Key = "reports.footer", Value = "شكراً لثقتكم" });
        db.FeatureFlags.AddRange(
            new FeatureFlag { CentreId = centre.Id, Key = "whatsapp_messages", Label = "رسائل واتساب لأولياء الأمور", Enabled = false },
            new FeatureFlag { CentreId = centre.Id, Key = "parent_portal", Label = "بوابة ولي الأمر", Enabled = false },
            new FeatureFlag { CentreId = centre.Id, Key = "exams", Label = "امتحانات ودرجات", Enabled = false },
            new FeatureFlag { CentreId = centre.Id, Key = "teacher_payroll", Label = "حساب المدرسين", Enabled = false },
            new FeatureFlag { CentreId = centre.Id, Key = "multi_branch", Label = "أكثر من فرع", Enabled = false },
            new FeatureFlag { CentreId = centre.Id, Key = "online_payment", Label = "دفع أونلاين", Enabled = false });
        db.SaveChanges();

        var subjectNames = new[] { "رياضيات", "لغة إنجليزية", "فيزياء", "كيمياء", "لغة عربية", "علوم" };
        var gradeNames = new[]
        {
            "الصف الأول الإعدادي", "الصف الثاني الإعدادي", "الصف الثالث الإعدادي",
            "الصف الأول الثانوي", "الصف الثاني الثانوي", "الصف الثالث الثانوي"
        };

        var subjects = subjectNames.Select(n => new Subject { Name = n }).ToList();
        var grades = gradeNames.Select((n, i) => new Grade { Name = n, Order = i + 1 }).ToList();
        db.Subjects.AddRange(subjects);
        db.Grades.AddRange(grades);
        db.SaveChanges();

        var teacherDefs = new[]
        {
            new Teacher { CentreId = centre.Id, Name = "أ. محمود عبد العال", Phone = "01X XXXX XXXX", Specialty = "رياضيات" },
            new Teacher { CentreId = centre.Id, Name = "أ. هدى شعبان", Phone = "01X XXXX XXXX", Specialty = "لغة إنجليزية" },
            new Teacher { CentreId = centre.Id, Name = "أ. كريم فتحي", Phone = "01X XXXX XXXX", Specialty = "فيزياء" }
        };
        db.Teachers.AddRange(teacherDefs);
        db.SaveChanges();

        var groupDefs = new[]
        {
            new GroupSeed("رياضيات تانية ثانوي", "رياضيات", "الصف الثاني الثانوي", "أ. محمود عبد العال", 350m,
                "الأحد والثلاثاء", "4:00 م", "قاعة 1", new[] { DayOfWeek.Sunday, DayOfWeek.Tuesday }),
            new GroupSeed("رياضيات تالتة ثانوي", "رياضيات", "الصف الثالث الثانوي", "أ. محمود عبد العال", 450m,
                "السبت والاثنين", "6:00 م", "قاعة 1", new[] { DayOfWeek.Saturday, DayOfWeek.Monday }),
            new GroupSeed("إنجليزي أولى ثانوي", "لغة إنجليزية", "الصف الأول الثانوي", "أ. هدى شعبان", 300m,
                "الأحد والأربع", "3:00 م", "قاعة 2", new[] { DayOfWeek.Sunday, DayOfWeek.Wednesday }),
            new GroupSeed("إنجليزي تانية ثانوي", "لغة إنجليزية", "الصف الثاني الثانوي", "أ. هدى شعبان", 300m,
                "الثلاثاء والخميس", "5:00 م", "قاعة 2", new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday }),
            new GroupSeed("فيزياء تالتة ثانوي", "فيزياء", "الصف الثالث الثانوي", "أ. كريم فتحي", 400m,
                "السبت والأربع", "7:00 م", "قاعة 3", new[] { DayOfWeek.Saturday, DayOfWeek.Wednesday }),
            new GroupSeed("رياضيات إعدادي", "رياضيات", "الصف الثالث الإعدادي", "أ. محمود عبد العال", 250m,
                "الاثنين والخميس", "2:00 م", "قاعة 1", new[] { DayOfWeek.Monday, DayOfWeek.Thursday })
        };

        var groups = new List<Group>();
        foreach (var g in groupDefs)
        {
            groups.Add(new Group
            {
                CentreId = centre.Id,
                Name = g.Name,
                SubjectId = subjects.First(s => s.Name == g.Subject).Id,
                GradeId = grades.First(x => x.Name == g.Grade).Id,
                TeacherId = teacherDefs.First(t => t.Name == g.Teacher).Id,
                MonthlyFee = g.Fee,
                Days = g.Days,
                Time = g.Time,
                Room = g.Room,
                IsActive = true
            });
        }
        db.Groups.AddRange(groups);
        db.SaveChanges();

        var firstNames = new[]
        {
            "أحمد", "محمد", "يوسف", "عمر", "حسين", "كريم", "مصطفى", "عبد الرحمن", "زياد", "طارق",
            "مريم", "فاطمة", "سلمى", "نور", "هبة", "ملك", "جنى", "رنا", "سارة", "آية",
            "إبراهيم", "خالد", "ياسين", "أدهم", "حازم", "بلال", "أنس", "معاذ", "شريف", "وليد",
            "دينا", "إسراء", "شروق", "ندى", "منة", "حبيبة", "رقية", "بسملة", "لمار", "تهاني"
        };
        var familyNames = new[]
        {
            "السيد", "عبد الله", "إبراهيم", "الشافعي", "النجار", "عوض", "سليمان", "منصور", "الشرقاوي", "حجازي",
            "فهمي", "الطحاوي", "زكي", "العشري", "بدوي", "سالم", "راشد", "الديب", "قنديل", "مرسي"
        };

        // توزيع الطلبة بالتساوي على المجموعات، وصف الطالب بييجي من المجموعة نفسها.
        var groupsByGrade = groups.GroupBy(g => g.GradeId).ToDictionary(k => k.Key, v => v.ToList());
        var students = new List<Student>();
        var plannedGroup = new List<Group>();
        var enrollments = new List<Enrollment>();

        for (var i = 0; i < 40; i++)
        {
            var first = firstNames[i % firstNames.Length];
            var family = familyNames[rnd.Next(familyNames.Length)];
            var name = $"{first} {family}";

            var group = groups[i % groups.Count];
            var joined = today.AddDays(-rnd.Next(30, 400));

            var guardianName = $"{(rnd.Next(2) == 0 ? "أ. " : "م. ")}{familyNames[rnd.Next(familyNames.Length)]} {family}";
            _ = rnd.Next(0, 3); _ = rnd.Next(10000000, 99999999);
            var hasPhone = rnd.Next(3) == 0;
            if (hasPhone) { _ = rnd.Next(0, 3); _ = rnd.Next(10000000, 99999999); }
            var student = new Student
            {
                CentreId = centre.Id,
                Name = name,
                GuardianName = guardianName,
                GuardianPhone = "01X XXXX XXXX",
                Phone = hasPhone ? "01X XXXX XXXX" : null,
                GradeId = group.GradeId,
                JoinedAt = joined,
                IsActive = rnd.Next(20) != 0,
                Notes = null
            };
            students.Add(student);
            plannedGroup.Add(group);
        }
        db.Students.AddRange(students);
        db.SaveChanges();

        for (var i = 0; i < students.Count; i++)
        {
            var student = students[i];
            var pick = plannedGroup[i];

            enrollments.Add(new Enrollment
            {
                CentreId = centre.Id,
                StudentId = student.Id,
                GroupId = pick.Id,
                JoinedAt = student.JoinedAt
            });

            // بعض الطلبة بياخدوا مادة تانية كمان (نفس الصف).
            if (rnd.Next(100) < 30)
            {
                var other = groupsByGrade[student.GradeId].Where(g => g.Id != pick.Id).ToList();
                if (other.Count > 0)
                {
                    var second = other[rnd.Next(other.Count)];
                    enrollments.Add(new Enrollment
                    {
                        CentreId = centre.Id,
                        StudentId = student.Id,
                        GroupId = second.Id,
                        JoinedAt = student.JoinedAt
                    });
                }
            }
        }
        db.Enrollments.AddRange(enrollments);
        db.SaveChanges();

        // اشتراكات شهرين + مدفوعات: اشتراك لكل مجموعة على حدة، والمدفوع بيتوزع
        // على مجموعات الطالب بنسبة صافي كل مجموعة، فإجمالي كل طالب زي ما كان بالظبط.
        // السحب العشوائي بنفس ترتيب الأول (دورة، يوم الدفع، طريقة الدفع لو فيه دفعة)
        // عشان بيانات الديمو تفضل هي هي.
        var enrollmentsByStudent = enrollments.GroupBy(e => e.StudentId)
            .ToDictionary(k => k.Key, v => v.Select(x => x.GroupId).Distinct().OrderBy(x => x).ToList());
        var feeByGroup = groups.ToDictionary(g => g.Id, g => g.MonthlyFee);

        var subscriptions = new List<Subscription>();
        var payments = new List<Payment>();

        foreach (var student in students)
        {
            var studentGroupIds = enrollmentsByStudent[student.Id];
            if (studentGroupIds.Count == 0) continue;

            foreach (var month in new[] { lastMonth, thisMonth })
            {
                var isLastMonth = month == lastMonth;
                var roll = rnd.Next(100);
                var fullPaid = isLastMonth ? roll < 82 : roll < 48;
                var partial = !fullPaid && roll < (isLastMonth ? 93 : 70);

                var payDay = month.AddDays(rnd.Next(0, 20));
                if (payDay > today) payDay = today;

                var rows = studentGroupIds.Select(groupId => new Subscription
                {
                    CentreId = centre.Id,
                    StudentId = student.Id,
                    GroupId = groupId,
                    Month = month,
                    Amount = feeByGroup[groupId],
                    Discount = 0m,
                    DueDate = month.AddDays(9)
                }).ToList();

                db.Subscriptions.AddRange(rows);
                db.SaveChanges();

                var net = rows.Sum(r => r.Amount - r.Discount);
                var paid = fullPaid ? net : partial ? Math.Round(net * 0.5m, 0) : 0m;
                if (paid <= 0)
                {
                    foreach (var row in rows) row.Status = SubscriptionStatus.Unpaid;
                    continue;
                }

                // الدفع الكامل بيسحب طريقة الدفع، والدفع الجزئي دايمًا كاش — زي الأول بالظبط.
                var method = PaymentMethod.Cash;
                if (fullPaid) method = rnd.Next(100) < 70 ? PaymentMethod.Cash : PaymentMethod.Wallet;
                var shares = Allocation.ByFee(paid, rows.Select(r => r.Amount - r.Discount).ToList());
                for (var i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    var rowNet = row.Amount - row.Discount;
                    if (shares[i] > 0)
                    {
                        payments.Add(new Payment
                        {
                            CentreId = centre.Id,
                            SubscriptionId = row.Id,
                            Amount = shares[i],
                            PaidOn = payDay,
                            Method = method,
                            Note = partial ? "دفع جزء من الشهر" : null,
                            RecordedBy = "السكرتيرة"
                        });
                    }
                    row.Status = shares[i] >= rowNet
                        ? SubscriptionStatus.Paid
                        : shares[i] > 0 ? SubscriptionStatus.Partial : SubscriptionStatus.Unpaid;
                }
            }
        }
        db.Payments.AddRange(payments);
        db.SaveChanges();

        // حضور آخر ٨ أسابيع لكل مجموعة.
        var attendance = new List<Attendance>();
        var enrollmentsByGroup = enrollments.GroupBy(e => e.GroupId)
            .ToDictionary(k => k.Key, v => v.Select(x => x.StudentId).ToList());

        foreach (var def in groupDefs)
        {
            var group = groups.First(g => g.Name == def.Name);
            var studentIds = enrollmentsByGroup.TryGetValue(group.Id, out var ids) ? ids : new List<int>();

            for (var week = 8; week >= 1; week--)
            {
                foreach (var day in def.SessionDays)
                {
                    var date = DateOnly.FromDateTime(DateTime.Today.AddDays(-7 * week));
                    var offset = ((int)day - (int)date.DayOfWeek + 7) % 7;
                    var sessionDate = date.AddDays(offset);
                    if (sessionDate > today)
                    {
                        continue;
                    }

                    foreach (var studentId in studentIds)
                    {
                        var roll = rnd.Next(100);
                        var status = roll < 84 ? AttendanceStatus.Present
                            : roll < 93 ? AttendanceStatus.Absent
                            : roll < 97 ? AttendanceStatus.Late
                            : AttendanceStatus.Excused;

                        attendance.Add(new Attendance
                        {
                            CentreId = centre.Id,
                            GroupId = group.Id,
                            StudentId = studentId,
                            Date = sessionDate,
                            Status = status
                        });
                    }
                }
            }
        }

        // منع التكرار: قاعدة البيانات عليها فهرس فريد (مجموعة + طالب + تاريخ).
        var deduped = attendance
            .GroupBy(a => new { a.GroupId, a.StudentId, a.Date })
            .Select(g => g.First())
            .ToList();

        db.Settings.Add(new Setting { CentreId = centre.Id, Key = "demo.fictional-v2", Value = "true" });
        db.Attendances.AddRange(deduped);
        db.SaveChanges();
    }
}
