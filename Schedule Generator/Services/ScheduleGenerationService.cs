using Schedule_Generator .Data .Db;
using Schedule_Generator .Models;
using System;
using System .Collections .Generic;
using System .Data;
using System .Data .SqlClient;
using System .Linq;

namespace Schedule_Generator .Services
{
    /// <summary>
    /// Основной сервис генерации расписания.
    /// Объединяет загрузку исходных данных, проверку готовности, построение слотов,
    /// размещение занятий и сохранение результата в базу данных.
    /// </summary>
    public class ScheduleGenerationService
    {
        private const int MaxLessonsPerDay = 4;
        private const int MaxLessonsPerWeek = 18;
        private const int HoursPerLesson = 2;

        private int _currentGenerationRunId;

        /// <summary>
        /// Загружает список учебных групп, доступных для генерации расписания.
        /// Дополнительно определяет номер курса по полю Course или по названию группы.
        /// </summary>
        public List<GenerationGroupOption> GetGroups ( )
        {
            var result = new List<GenerationGroupOption>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT 
    Id,
    Name,
    CASE
        WHEN TRY_CONVERT(INT, Course) IS NOT NULL THEN TRY_CONVERT(INT, Course)
        WHEN Course LIKE N'%1%' THEN 1
        WHEN Course LIKE N'%2%' THEN 2
        WHEN Course LIKE N'%3%' THEN 3
        WHEN Course LIKE N'%4%' THEN 4
        WHEN Name LIKE N'%25%' THEN 1
        WHEN Name LIKE N'%24%' THEN 2
        WHEN Name LIKE N'%23%' THEN 3
        WHEN Name LIKE N'%22%' THEN 4
        ELSE NULL
    END AS CourseNumber
FROM Groups
ORDER BY Name";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                using ( SqlDataReader reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        result .Add(new GenerationGroupOption
                        {
                            Id = Convert .ToInt32(reader["Id"]) ,
                            Name = reader["Name"] .ToString() ,
                            Course = reader["CourseNumber"] == DBNull .Value ? (int?)null : Convert .ToInt32(reader["CourseNumber"])
                        });
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Возвращает список курсов, найденных в справочнике групп.
        /// Используется для режима генерации расписания сразу по курсу.
        /// </summary>
        public List<int> GetCourses ( )
        {
            var result = new List<int>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT DISTINCT
    CASE
        WHEN TRY_CONVERT(INT, Course) IS NOT NULL THEN TRY_CONVERT(INT, Course)
        WHEN Course LIKE N'%1%' THEN 1
        WHEN Course LIKE N'%2%' THEN 2
        WHEN Course LIKE N'%3%' THEN 3
        WHEN Course LIKE N'%4%' THEN 4
        WHEN Name LIKE N'%25%' THEN 1
        WHEN Name LIKE N'%24%' THEN 2
        WHEN Name LIKE N'%23%' THEN 3
        WHEN Name LIKE N'%22%' THEN 4
        ELSE NULL
    END AS CourseNumber
FROM Groups
ORDER BY CourseNumber";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                using ( SqlDataReader reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        if ( reader["CourseNumber"] == DBNull .Value )
                            continue;

                        int course = Convert .ToInt32(reader["CourseNumber"]);
                        if ( course > 0 && !result .Contains(course) )
                            result .Add(course);
                    }
                }
            }

            if ( result .Count == 0 )
                result .AddRange(new[] { 1 , 2 , 3 , 4 });

            return result .OrderBy(x => x) .ToList();
        }

        public List<GenerationPeriodOption> GetPeriodOptions (string academicYear , int semester)
        {
            var result = new List<GenerationPeriodOption>();

            int startYear = GetAcademicYearStart(academicYear);
            if ( startYear <= 0 )
                startYear = DateTime .Today .Month >= 8 ? DateTime .Today .Year : DateTime .Today .Year - 1;

            if ( semester % 2 == 1 )
            {
                result .Add(new GenerationPeriodOption
                {
                    DisplayName = "1 период: сентябрь–октябрь" ,
                    StartDate = new DateTime(startYear , 9 , 1) ,
                    EndDate = new DateTime(startYear , 10 , 31) ,
                    IsWholeSemester = false
                });

                result .Add(new GenerationPeriodOption
                {
                    DisplayName = "2 период: ноябрь–декабрь" ,
                    StartDate = new DateTime(startYear , 11 , 1) ,
                    EndDate = new DateTime(startYear , 12 , 31) ,
                    IsWholeSemester = false
                });

                result .Add(new GenerationPeriodOption
                {
                    DisplayName = "Весь 1 семестр" ,
                    StartDate = new DateTime(startYear , 9 , 1) ,
                    EndDate = new DateTime(startYear , 12 , 31) ,
                    IsWholeSemester = true
                });
            }
            else
            {
                result .Add(new GenerationPeriodOption
                {
                    DisplayName = "3 период: январь–февраль" ,
                    StartDate = new DateTime(startYear + 1 , 1 , 1) ,
                    EndDate = new DateTime(startYear + 1 , 2 , DateTime .DaysInMonth(startYear + 1 , 2)) ,
                    IsWholeSemester = false
                });

                result .Add(new GenerationPeriodOption
                {
                    DisplayName = "4 период: март–май" ,
                    StartDate = new DateTime(startYear + 1 , 3 , 1) ,
                    EndDate = new DateTime(startYear + 1 , 5 , 31) ,
                    IsWholeSemester = false
                });

                result .Add(new GenerationPeriodOption
                {
                    DisplayName = "Весь 2 семестр" ,
                    StartDate = new DateTime(startYear + 1 , 1 , 1) ,
                    EndDate = new DateTime(startYear + 1 , 5 , 31) ,
                    IsWholeSemester = true
                });
            }

            return result;
        }

        private int GetAcademicYearStart (string academicYear)
        {
            if ( string .IsNullOrWhiteSpace(academicYear) )
                return 0;

            string[] parts = academicYear .Split('-' , '–' , '—');
            int year;
            if ( parts .Length > 0 && int .TryParse(parts[0] .Trim() , out year) )
                return year;

            return 0;
        }

        public List<string> GetAcademicYears ( )
        {
            var result = new List<string>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT DISTINCT AcademicYear
FROM AcademicCalendars
WHERE AcademicYear IS NOT NULL AND LTRIM(RTRIM(AcademicYear)) <> ''

UNION

SELECT DISTINCT AcademicYear
FROM CurriculumPlans
WHERE AcademicYear IS NOT NULL AND LTRIM(RTRIM(AcademicYear)) <> ''

ORDER BY AcademicYear DESC";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                using ( SqlDataReader reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                        result .Add(reader["AcademicYear"] .ToString());
                }
            }

            return result;
        }

        public List<int> GetSemestersByGroup (int groupId)
        {
            var result = new List<int>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT DISTINCT cis.Semester
FROM CurriculumItemSemesters cis
INNER JOIN CurriculumItems ci ON ci.Id = cis.CurriculumItemId
INNER JOIN CurriculumPlans cp ON cp.Id = ci.CurriculumPlanId
WHERE cp.GroupId = @GroupId
ORDER BY cis.Semester";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@GroupId" , groupId);

                    using ( SqlDataReader reader = command .ExecuteReader() )
                    {
                        while ( reader .Read() )
                            result .Add(Convert .ToInt32(reader["Semester"]));
                    }
                }
            }

            return result;
        }

        public List<GenerationReadinessItem> CheckReadiness (
            int groupId ,
            int semester ,
            string academicYear)
        {
            var result = new List<GenerationReadinessItem>();

            bool hasCurriculumPlan = HasCurriculumPlan(groupId);
            bool hasSemesterSubjects = HasSemesterSubjects(groupId , semester);
            bool hasCalendar = HasCalendar(groupId , academicYear);
            bool hasTheoreticalPeriods = HasTheoreticalPeriods(groupId , academicYear , semester);
            bool hasAssignments = HasAssignments(groupId , semester);
            bool hasTeachers = AllAssignmentsHaveTeachers(groupId , semester);
            bool hasRooms = AllAssignmentsHaveRooms(groupId , semester);

            decimal planHours = GetPlanHours(groupId , semester);
            decimal assignedHours = GetAssignedHours(groupId , semester);

            result .Add(new GenerationReadinessItem
            {
                CheckName = "Учебный план" ,
                Description = hasCurriculumPlan
                    ? "Для выбранной группы найден учебный план."
                    : "Для выбранной группы не найден учебный план." ,
                IsSuccess = hasCurriculumPlan
            });

            result .Add(new GenerationReadinessItem
            {
                CheckName = "Предметы семестра" ,
                Description = hasSemesterSubjects
                    ? "В учебном плане найдены предметы для выбранного семестра."
                    : "В учебном плане нет предметов для выбранного семестра." ,
                IsSuccess = hasSemesterSubjects
            });

            result .Add(new GenerationReadinessItem
            {
                CheckName = "График учебного процесса" ,
                Description = hasCalendar
                    ? "Для группы найден график учебного процесса на выбранный учебный год."
                    : "Для группы не найден график учебного процесса." ,
                IsSuccess = hasCalendar
            });

            result .Add(new GenerationReadinessItem
            {
                CheckName = "Теоретическое обучение" ,
                Description = hasTheoreticalPeriods
                    ? "Найдены периоды теоретического обучения для выбранного семестра."
                    : "Не найдены периоды теоретического обучения для выбранного семестра." ,
                IsSuccess = hasTheoreticalPeriods
            });

            result .Add(new GenerationReadinessItem
            {
                CheckName = "Назначенная нагрузка" ,
                Description = hasAssignments
                    ? "Для группы и семестра найдены назначения преподавателей."
                    : "Для группы и семестра нет назначенной нагрузки." ,
                IsSuccess = hasAssignments
            });

            result .Add(new GenerationReadinessItem
            {
                CheckName = "Преподаватели" ,
                Description = hasTeachers
                    ? "У всех назначений указан преподаватель."
                    : "Есть назначения без преподавателя." ,
                IsSuccess = hasTeachers
            });

            result .Add(new GenerationReadinessItem
            {
                CheckName = "Кабинеты" ,
                Description = hasRooms
                    ? "У всех назначений указан кабинет."
                    : "Есть назначения без кабинета.Это не блокирует генерацию." ,
                IsSuccess = hasRooms ,
                IsWarning = !hasRooms
            });

            if ( planHours > 0 )
            {
                bool hoursOk = assignedHours > 0 && assignedHours <= planHours;

                result .Add(new GenerationReadinessItem
                {
                    CheckName = "Проверка часов" ,
                    Description =
                        "План по семестру: " + planHours .ToString("0.##") +
                        " ч.| Назначено: " + assignedHours .ToString("0.##") + " ч." ,
                    IsSuccess = hoursOk ,
                    IsWarning = assignedHours > planHours
                });
            }

            return result;
        }

        public List<GenerationPreviewEntry> BuildPreview (
            int groupId ,
            int semester ,
            string academicYear)
        {
            var result = new List<GenerationPreviewEntry>();

            string periodInfo = GetTheoreticalPeriodInfo(groupId , academicYear , semester);

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT
    tsa.Id AS AssignmentId,
    g.Name AS GroupName,
    tsa.Semester,
    ci.ItemIndex,
    ci.Name AS SubjectName,
    t.FullName AS TeacherName,
    r.Number AS RoomNumber,
    tsa.Hours
FROM TeacherSubjectAssignments tsa
INNER JOIN Groups g ON g.Id = tsa.GroupId
INNER JOIN CurriculumItems ci ON ci.Id = tsa.CurriculumItemId
LEFT JOIN Teachers t ON t.Id = tsa.TeacherId
LEFT JOIN Rooms r ON r.Id = tsa.RoomId
WHERE tsa.GroupId = @GroupId
  AND tsa.Semester = @Semester
ORDER BY ci.ItemIndex, ci.Name, t.FullName";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@GroupId" , groupId);
                    command .Parameters .AddWithValue("@Semester" , semester);

                    using ( SqlDataReader reader = command .ExecuteReader() )
                    {
                        while ( reader .Read() )
                        {
                            decimal hours = reader["Hours"] == DBNull .Value
                                ? 0
                                : Convert .ToDecimal(reader["Hours"]);

                            int lessonsCount = ConvertHoursToLessons(hours);

                            result .Add(new GenerationPreviewEntry
                            {
                                AssignmentId = Convert .ToInt32(reader["AssignmentId"]) ,
                                GroupName = reader["GroupName"] .ToString() ,
                                Semester = Convert .ToInt32(reader["Semester"]) ,
                                SubjectIndex = reader["ItemIndex"] == DBNull .Value ? "" : reader["ItemIndex"] .ToString() ,
                                SubjectName = reader["SubjectName"] .ToString() ,
                                TeacherName = reader["TeacherName"] == DBNull .Value ? "Не назначен" : reader["TeacherName"] .ToString() ,
                                RoomNumber = reader["RoomNumber"] == DBNull .Value ? "Не указан" : reader["RoomNumber"] .ToString() ,
                                Hours = hours ,
                                LessonsCount = lessonsCount ,
                                PeriodInfo = periodInfo
                            });
                        }
                    }
                }
            }

            return result;
        }

        private void EnsureGenerationRunSchema ( )
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string sql = @"
IF OBJECT_ID(N'ScheduleGenerationRuns', N'U') IS NULL
BEGIN
    CREATE TABLE ScheduleGenerationRuns
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        PeriodNumber INT NULL,
        CourseNumber INT NULL,
        Semester INT NULL,
        AcademicYear NVARCHAR(20) NULL,
        StartDate DATE NULL,
        EndDate DATE NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        Comment NVARCHAR(300) NULL
    );
END;

IF COL_LENGTH('ScheduleEntries', 'GenerationRunId') IS NULL
BEGIN
    ALTER TABLE ScheduleEntries ADD GenerationRunId INT NULL;
END;";

                using ( SqlCommand command = new SqlCommand(sql , connection) )
                {
                    command .ExecuteNonQuery();
                }
            }
        }

        private int CreateGenerationRun (int semester , string academicYear , DateTime? startDate , DateTime? endDate , List<int> groupIds)
        {
            EnsureGenerationRunSchema();

            int? courseNumber = TryGetSingleCourseNumber(groupIds);
            int? periodNumber = TryGetPeriodNumber(startDate , endDate);

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string sql = @"
INSERT INTO ScheduleGenerationRuns
(
    PeriodNumber,
    CourseNumber,
    Semester,
    AcademicYear,
    StartDate,
    EndDate,
    Comment,
    CreatedAt
)
OUTPUT INSERTED.Id
VALUES
(
    @PeriodNumber,
    @CourseNumber,
    @Semester,
    @AcademicYear,
    @StartDate,
    @EndDate,
    @Comment,
    GETDATE()
);";

                using ( SqlCommand command = new SqlCommand(sql , connection) )
                {
                    command .Parameters .AddWithValue("@PeriodNumber" , periodNumber .HasValue ? (object)periodNumber .Value : DBNull .Value);
                    command .Parameters .AddWithValue("@CourseNumber" , courseNumber .HasValue ? (object)courseNumber .Value : DBNull .Value);
                    command .Parameters .AddWithValue("@Semester" , semester);
                    command .Parameters .AddWithValue("@AcademicYear" , academicYear ?? "");
                    command .Parameters .AddWithValue("@StartDate" , startDate .HasValue ? (object)startDate .Value .Date : DBNull .Value);
                    command .Parameters .AddWithValue("@EndDate" , endDate .HasValue ? (object)endDate .Value .Date : DBNull .Value);
                    command .Parameters .AddWithValue("@Comment" , "Генерация расписания");

                    return Convert .ToInt32(command .ExecuteScalar());
                }
            }
        }

        private int? TryGetSingleCourseNumber (List<int> groupIds)
        {
            if ( groupIds == null || groupIds .Count == 0 )
                return null;

            var courses = new HashSet<int>();

            foreach ( int groupId in groupIds )
            {
                int? course = GetCourseNumberByGroupId(groupId);
                if ( course .HasValue )
                    courses .Add(course .Value);
            }

            return courses .Count == 1 ? courses .First() : (int?)null;
        }

        private int? GetCourseNumberByGroupId (int groupId)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string sql = @"
SELECT TOP 1
CASE
    WHEN TRY_CONVERT(INT, Course) IS NOT NULL THEN TRY_CONVERT(INT, Course)
    WHEN Course LIKE N'%1%' THEN 1
    WHEN Course LIKE N'%2%' THEN 2
    WHEN Course LIKE N'%3%' THEN 3
    WHEN Course LIKE N'%4%' THEN 4
    WHEN Name LIKE N'%25%' THEN 1
    WHEN Name LIKE N'%24%' THEN 2
    WHEN Name LIKE N'%23%' THEN 3
    WHEN Name LIKE N'%22%' THEN 4
    ELSE NULL
END AS CourseNumber
FROM Groups
WHERE Id = @GroupId";

                using ( SqlCommand command = new SqlCommand(sql , connection) )
                {
                    command .Parameters .AddWithValue("@GroupId" , groupId);
                    object value = command .ExecuteScalar();

                    if ( value == null || value == DBNull .Value )
                        return null;

                    return Convert .ToInt32(value);
                }
            }
        }

        private int? TryGetPeriodNumber (DateTime? startDate , DateTime? endDate)
        {
            if ( !startDate .HasValue )
                return null;

            int month = startDate .Value .Month;

            if ( month == 9 || month == 10 ) return 1;
            if ( month == 11 || month == 12 ) return 2;
            if ( month == 1 || month == 2 ) return 3;
            if ( month >= 3 && month <= 5 ) return 4;

            return null;
        }

        public GenerationResult GenerateSchedule (
            int groupId ,
            int semester ,
            string academicYear ,
            DateTime? startDate ,
            DateTime? endDate ,
            bool considerTeacherConflicts ,
            bool considerRoomConflicts ,
            bool considerGroupConflicts ,
            bool considerWeeklyLoad ,
            bool considerCalendar)
        {
            var result = new GenerationResult();

            EnsureGenerationRunSchema();
            bool createdLocalRun = false;
            if ( _currentGenerationRunId <= 0 )
            {
                _currentGenerationRunId = CreateGenerationRun(semester , academicYear , startDate , endDate , new List<int> { groupId });
                createdLocalRun = true;
            }

            var tasks = BuildLessonTasks(groupId , semester , academicYear , startDate , endDate);

            if ( tasks .Count == 0 )
                throw new Exception("Нет занятий для распределения.Проверьте назначенную нагрузку.");

            var slots = BuildAvailableSlots(groupId , academicYear , semester , startDate , endDate);

            if ( slots .Count == 0 )
                throw new Exception("Не найдены доступные учебные дни для генерации.");

            ClearGeneratedSchedule(groupId , semester , academicYear , startDate , endDate);

            var placedEntries = new List<PlacedEntry>();
            var notPlacedTasks = new List<LessonTask>();

            foreach ( var task in tasks )
            {
                TimeSlot slot = FindBestSlot(
                    task ,
                    slots ,
                    placedEntries ,
                    academicYear ,
                    semester ,
                    considerTeacherConflicts ,
                    considerRoomConflicts ,
                    considerGroupConflicts ,
                    considerWeeklyLoad);

                if ( slot == null )
                {
                    notPlacedTasks .Add(task);
                    continue;
                }

                int entryId = SaveScheduleEntry(task , slot , academicYear , semester);

                placedEntries .Add(new PlacedEntry
                {
                    Id = entryId ,
                    GroupId = groupId ,
                    TeacherId = task .TeacherId ,
                    RoomId = task .RoomId ,
                    SubjectId = task .SubjectId ,
                    CurriculumItemId = task .CurriculumItemId ,
                    AssignmentId = task .AssignmentId ,
                    ScheduleDate = slot .Date ,
                    WeekNumber = slot .WeekNumber ,
                    LessonNumber = slot .LessonNumber
                });
            }

            int savedCount = Count(@"
SELECT COUNT(*)
FROM ScheduleEntries
WHERE GroupId = @GroupId
  AND Semester = @Semester
  AND AcademicYear = @AcademicYear
  AND IsGenerated = 1
  AND(@StartDate IS NULL OR ScheduleDate >= @StartDate)
  AND(@EndDate IS NULL OR ScheduleDate <= @EndDate)" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@Semester" , semester) ,
                new SqlParameter("@AcademicYear" , academicYear) ,
                new SqlParameter("@StartDate" , (object)startDate ?? DBNull .Value) ,
                new SqlParameter("@EndDate" , (object)endDate ?? DBNull .Value));

            result .TotalTasks = tasks .Count;
            result .PlacedTasks = savedCount;
            result .NotPlacedTasks = tasks .Count - savedCount;

            if ( result .NotPlacedTasks > 0 )
            {
                result .Message =
                    "Расписание сформировано частично.Не удалось разместить занятий: " +
                    result .NotPlacedTasks + ".Возможно, не хватает учебных слотов или слишком строгие ограничения.";
            }
            else
            {
                result .Message = "Расписание успешно сгенерировано.";
            }

            return result;
        }

        public void ClearGeneratedSchedule (int groupId , int semester , string academicYear)
        {
            ClearGeneratedSchedule(groupId , semester , academicYear , null , null);
        }

        public void ClearGeneratedSchedule (int groupId , int semester , string academicYear , DateTime? startDate , DateTime? endDate)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
DELETE FROM ScheduleEntries
WHERE GroupId = @GroupId
  AND Semester = @Semester
  AND AcademicYear = @AcademicYear
  AND IsGenerated = 1
  AND(@StartDate IS NULL OR ScheduleDate >= @StartDate)
  AND(@EndDate IS NULL OR ScheduleDate <= @EndDate)";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@GroupId" , groupId);
                    command .Parameters .AddWithValue("@Semester" , semester);
                    command .Parameters .AddWithValue("@AcademicYear" , academicYear);
                    command .Parameters .AddWithValue("@StartDate" , (object)startDate ?? DBNull .Value);
                    command .Parameters .AddWithValue("@EndDate" , (object)endDate ?? DBNull .Value);
                    command .ExecuteNonQuery();
                }
            }
        }

        public List<GeneratedScheduleEntryDisplayItem> GetGeneratedSchedule (
            int groupId ,
            int semester ,
            string academicYear)
        {
            var result = new List<GeneratedScheduleEntryDisplayItem>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT
    se.Id,
    se.ScheduleDate,
    se.DayOfWeek,
    se.LessonNumber,
    se.WeekType,
    g.Name AS GroupName,
    ci.ItemIndex,
    ci.Name AS SubjectName,
    t.FullName AS TeacherName,
    r.Number AS RoomNumber,
    se.EntryType,
    se.Notes
FROM ScheduleEntries se
INNER JOIN Groups g ON g.Id = se.GroupId
INNER JOIN CurriculumItems ci ON ci.Id = se.CurriculumItemId
INNER JOIN Teachers t ON t.Id = se.TeacherId
LEFT JOIN Rooms r ON r.Id = se.RoomId
WHERE se.GroupId = @GroupId
  AND se.Semester = @Semester
  AND se.AcademicYear = @AcademicYear
  AND se.IsGenerated = 1
ORDER BY se.ScheduleDate, se.LessonNumber";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@GroupId" , groupId);
                    command .Parameters .AddWithValue("@Semester" , semester);
                    command .Parameters .AddWithValue("@AcademicYear" , academicYear);

                    using ( SqlDataReader reader = command .ExecuteReader() )
                    {
                        while ( reader .Read() )
                        {
                            result .Add(new GeneratedScheduleEntryDisplayItem
                            {
                                Id = Convert .ToInt32(reader["Id"]) ,
                                ScheduleDate = Convert .ToDateTime(reader["ScheduleDate"]) ,
                                DayOfWeek = Convert .ToInt32(reader["DayOfWeek"]) ,
                                LessonNumber = Convert .ToInt32(reader["LessonNumber"]) ,
                                WeekType = reader["WeekType"] == DBNull .Value ? "" : reader["WeekType"] .ToString() ,
                                GroupName = reader["GroupName"] .ToString() ,
                                SubjectIndex = reader["ItemIndex"] == DBNull .Value ? "" : reader["ItemIndex"] .ToString() ,
                                SubjectName = reader["SubjectName"] .ToString() ,
                                TeacherName = reader["TeacherName"] .ToString() ,
                                RoomNumber = reader["RoomNumber"] == DBNull .Value ? "" : reader["RoomNumber"] .ToString() ,
                                EntryType = reader["EntryType"] .ToString() ,
                                Notes = reader["Notes"] == DBNull .Value ? "" : reader["Notes"] .ToString()
                            });
                        }
                    }
                }
            }

            return result;
        }


        private bool IsExternalPractice (string subjectIndex , string subjectName)
        {
            string value = ((subjectIndex ?? "") + " " + (subjectName ?? ""))
                .Trim()
                .ToUpperInvariant();

            return value .StartsWith("ПП") ||
                   value .StartsWith("ПДП") ||
                   value .Contains("ПРОИЗВОДСТВЕННАЯ ПРАКТИКА") ||
                   value .Contains("ПРЕДДИПЛОМНАЯ ПРАКТИКА");
        }

        private bool IsCollegePractice (string subjectIndex , string subjectName)
        {
            string value = ((subjectIndex ?? "") + " " + (subjectName ?? ""))
                .Trim()
                .ToUpperInvariant();

            return value .StartsWith("УП") ||
                   value .Contains("УЧЕБНАЯ ПРАКТИКА");
        }

        private bool IsTheoreticalPeriod (string periodType)
        {
            string value = (periodType ?? "") .Trim() .ToUpperInvariant();

            return value .Contains("ТЕОРЕТ") ||
                   value == "Т" ||
                   value == "ТО";
        }

        private bool IsCollegePracticePeriod (string periodType)
        {
            string value = (periodType ?? "") .Trim() .ToUpperInvariant();

            return value == "УП" ||
                   value .StartsWith("УП ") ||
                   value .Contains("УЧЕБНАЯ ПРАКТИКА");
        }

        private bool IsSlotSuitableForTask (LessonTask task , TimeSlot slot)
        {
            bool taskIsCollegePractice = IsCollegePractice(task .SubjectIndex , task .SubjectName);

            if ( taskIsCollegePractice )
                return slot .PeriodKind == "УП";

            return slot .PeriodKind == "Теория";
        }

        private int GetMaxLessonsForSlot (TimeSlot slot)
        {
            if ( slot == null )
                return MaxLessonsPerDay;

            if ( slot .PeriodKind == "УП" )
            {
                if ( slot .Date .DayOfWeek == DayOfWeek .Monday ||
                     slot .Date .DayOfWeek == DayOfWeek .Friday )
                    return 3;

                return 4;
            }

            return MaxLessonsPerDay;
        }

        private bool IsLessonAllowedForSlot (TimeSlot slot)
        {
            return slot .LessonNumber <= GetMaxLessonsForSlot(slot);
        }

        private List<LessonTask> BuildLessonTasks (int groupId , int semester , string academicYear , DateTime? startDate , DateTime? endDate)
        {
            var assignments = new List<LessonAssignmentInfo>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT
    tsa.Id AS AssignmentId,
    tsa.GroupId,
    tsa.TeacherId,
    tsa.SubjectId,
    tsa.RoomId,
    tsa.CurriculumItemId,
    tsa.Hours,
    ci.ItemIndex,
    ci.Name AS SubjectName
FROM TeacherSubjectAssignments tsa
INNER JOIN CurriculumItems ci ON ci.Id = tsa.CurriculumItemId
WHERE tsa.GroupId = @GroupId
  AND tsa.Semester = @Semester
  AND tsa.TeacherId IS NOT NULL
ORDER BY ci.ItemIndex, ci.Name";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@GroupId" , groupId);
                    command .Parameters .AddWithValue("@Semester" , semester);

                    using ( SqlDataReader reader = command .ExecuteReader() )
                    {
                        while ( reader .Read() )
                        {
                            decimal hours = reader["Hours"] == DBNull .Value
                                ? 0
                                : Convert .ToDecimal(reader["Hours"]);

                            int lessonsCount = ConvertHoursToLessons(hours);

                            if ( lessonsCount <= 0 )
                                continue;

                            string subjectIndex = reader["ItemIndex"] == DBNull .Value ? "" : reader["ItemIndex"] .ToString();
                            string subjectName = reader["SubjectName"] == DBNull .Value ? "" : reader["SubjectName"] .ToString();

                            /*
                             * ПП и ПДП не ставятся в обычное расписание.
                             * Назначенный преподаватель здесь нужен только для учёта руководителя практики,
                             * поэтому такие записи не должны попадать ни в генерацию, ни в остатки Planner.
                             */
                            if ( IsExternalPractice(subjectIndex , subjectName) )
                                continue;

                            assignments .Add(new LessonAssignmentInfo
                            {
                                AssignmentId = Convert .ToInt32(reader["AssignmentId"]) ,
                                GroupId = Convert .ToInt32(reader["GroupId"]) ,
                                TeacherId = Convert .ToInt32(reader["TeacherId"]) ,
                                SubjectId = reader["SubjectId"] == DBNull .Value
                                    ? (int?)null
                                    : Convert .ToInt32(reader["SubjectId"]) ,
                                RoomId = reader["RoomId"] == DBNull .Value
                                    ? (int?)null
                                    : Convert .ToInt32(reader["RoomId"]) ,
                                CurriculumItemId = Convert .ToInt32(reader["CurriculumItemId"]) ,
                                Hours = hours ,
                                LessonsCount = lessonsCount ,
                                SubjectIndex = subjectIndex ,
                                SubjectName = subjectName
                            });
                        }
                    }
                }
            }

            foreach ( var assignment in assignments )
            {
                bool isCollegePractice = IsCollegePractice(assignment .SubjectIndex , assignment .SubjectName);

                int semesterWeeks = isCollegePractice
                    ? CountCollegePracticeWeeks(groupId , academicYear , semester , null , null)
                    : CountStudyWeeks(groupId , academicYear , semester , null , null);

                int periodWeeks = isCollegePractice
                    ? CountCollegePracticeWeeks(groupId , academicYear , semester , startDate , endDate)
                    : CountStudyWeeks(groupId , academicYear , semester , startDate , endDate);

                if ( semesterWeeks <= 0 )
                    semesterWeeks = periodWeeks;

                if ( periodWeeks <= 0 )
                    periodWeeks = semesterWeeks;

                decimal plannedPeriodHours = assignment .Hours;

                if ( semesterWeeks > 0 && periodWeeks > 0 && periodWeeks < semesterWeeks )
                {
                    plannedPeriodHours = assignment .Hours * periodWeeks / semesterWeeks;
                }

                int alreadyScheduledLessons = CountAlreadyScheduledLessons(
                    assignment .AssignmentId ,
                    assignment .GroupId ,
                    semester ,
                    academicYear ,
                    startDate ,
                    endDate);

                int periodLessons = ConvertHoursToLessons(plannedPeriodHours);
                assignment .LessonsCount = Math .Max(0 , periodLessons - alreadyScheduledLessons);
            }

            assignments = assignments .Where(x => x .LessonsCount > 0) .ToList();

            /*
             * Формируем задачи "по кругам", а не одним большим блоком.
             * Так большой предмет не занимает весь сентябрь подряд.
             */
            var tasks = new List<LessonTask>();

            int maxLessons = assignments .Count == 0 ? 0 : assignments .Max(x => x .LessonsCount);
            int taskOrder = 1;

            for ( int round = 0 ; round < maxLessons ; round++ )
            {
                foreach ( var assignment in assignments .OrderByDescending(x => x .LessonsCount) )
                {
                    if ( round >= assignment .LessonsCount )
                        continue;

                    tasks .Add(new LessonTask
                    {
                        Order = taskOrder ,
                        AssignmentId = assignment .AssignmentId ,
                        GroupId = assignment .GroupId ,
                        TeacherId = assignment .TeacherId ,
                        SubjectId = assignment .SubjectId ,
                        RoomId = assignment .RoomId ,
                        CurriculumItemId = assignment .CurriculumItemId ,
                        SubjectIndex = assignment .SubjectIndex ,
                        SubjectName = assignment .SubjectName
                    });

                    taskOrder++;
                }
            }

            return tasks;
        }

        private List<TimeSlot> BuildAvailableSlots (int groupId , string academicYear , int semester)
        {
            return BuildAvailableSlots(groupId , academicYear , semester , null , null);
        }

        private List<TimeSlot> BuildAvailableSlots (int groupId , string academicYear , int semester , DateTime? startDate , DateTime? endDate)
        {
            var slots = new List<TimeSlot>();

            /*
             * Для обычных дисциплин создаём слоты только по периодам теоретического обучения.
             * Для УП создаём отдельные слоты по периодам учебной практики.
             * ПП и ПДП здесь намеренно не используются: в этот период группа находится вне колледжа.
             */
            var periods = GetGenerationPeriods(groupId , academicYear , semester);

            foreach ( var period in periods )
            {
                DateTime rangeStart = startDate .HasValue && startDate .Value > period .StartDate ? startDate .Value .Date : period .StartDate .Date;
                DateTime rangeEnd = endDate .HasValue && endDate .Value < period .EndDate ? endDate .Value .Date : period .EndDate .Date;

                if ( rangeStart > rangeEnd )
                    continue;

                DateTime date = rangeStart;

                while ( date <= rangeEnd )
                {
                    if ( IsAllowedStudyDay(date) )
                    {
                        int weekNumber = period .StartWeek + ((date .Date - period .StartDate .Date) .Days / 7);

                        var temporarySlot = new TimeSlot
                        {
                            Date = date .Date ,
                            DayOfWeek = ConvertDayOfWeek(date) ,
                            WeekNumber = weekNumber ,
                            WeekType = GetWeekType(weekNumber) ,
                            PeriodKind = period .PeriodKind
                        };

                        int maxLessonsForDay = GetMaxLessonsForSlot(temporarySlot);

                        for ( int lessonNumber = 1 ; lessonNumber <= maxLessonsForDay ; lessonNumber++ )
                        {
                            slots .Add(new TimeSlot
                            {
                                Date = date .Date ,
                                DayOfWeek = ConvertDayOfWeek(date) ,
                                LessonNumber = lessonNumber ,
                                WeekNumber = weekNumber ,
                                WeekType = GetWeekType(weekNumber) ,
                                PeriodKind = period .PeriodKind
                            });
                        }
                    }

                    date = date .AddDays(1);
                }
            }

            return slots
.OrderBy(x => x .Date)
.ThenBy(x => x .LessonNumber)
.ToList();
        }

        private TimeSlot FindBestSlot (
            LessonTask task ,
            List<TimeSlot> slots ,
            List<PlacedEntry> placedEntries ,
            string academicYear ,
            int semester ,
            bool considerTeacherConflicts ,
            bool considerRoomConflicts ,
            bool considerGroupConflicts ,
            bool considerWeeklyLoad)
        {

            foreach ( bool allowSameSubjectNear in new[] { false , true } )
            {
                var orderedSlots = slots
/*
 * Сначала распределяем занятия равномерно по дням недели.
 * Это важно, чтобы генератор не заполнял только понедельник-четверг,
 * оставляя пятницу пустой.
 */
.OrderBy(x => CountGroupLessonsInWeek(task .GroupId , x .WeekNumber , placedEntries))
.ThenBy(x => CountGroupLessonsInDay(task .GroupId , x .Date , placedEntries))
.ThenBy(x => GetExpectedLessonNumber(task .GroupId , x .Date , placedEntries , x .LessonNumber))
.ThenBy(x => x .Date)
.ThenBy(x => x .LessonNumber)
.ToList();

                foreach ( var slot in orderedSlots )
                {
                    if ( !CanPlaceTask(
                        task ,
                        slot ,
                        placedEntries ,
                        academicYear ,
                        semester ,
                        considerTeacherConflicts ,
                        considerRoomConflicts ,
                        considerGroupConflicts ,
                        considerWeeklyLoad ,
                        allowSameSubjectNear) )
                    {
                        continue;
                    }

                    // Кабинет выбирается в момент размещения:
                    // 1) приоритетный кабинет преподавателя/назначения;
                    // 2) второй кабинет, если указан формат 307/317;
                    // 3) специальные кабинеты для рисунка/живописи;
                    // 4) любой свободный кабинет для обычного предмета.
                    int? resolvedRoomId = ResolveRoomForSlot(task , slot , placedEntries , academicYear , semester , considerRoomConflicts);
                    if ( considerRoomConflicts && !resolvedRoomId .HasValue )
                        continue;

                    task .RoomId = resolvedRoomId;
                    return slot;
                }
            }

            return null;
        }


        private int? ResolveRoomForSlot (
            LessonTask task ,
            TimeSlot slot ,
            List<PlacedEntry> placedEntries ,
            string academicYear ,
            int semester ,
            bool considerRoomConflicts)
        {
            var roomIds = GetCandidateRoomIds(task);

            if ( roomIds .Count == 0 )
                return considerRoomConflicts ? (int?)null : task .RoomId;

            foreach ( int roomId in roomIds )
            {
                if ( !considerRoomConflicts || !HasRoomConflict(roomId , slot , placedEntries , academicYear , semester) )
                    return roomId;
            }

            return null;
        }

        private List<int> GetCandidateRoomIds (LessonTask task)
        {
            var result = new List<int>();

            Action<int?> addRoomId = id =>
            {
                if ( id .HasValue && id .Value > 0 && !result .Contains(id .Value) )
                    result .Add(id .Value);
            };

            // 1. Приоритетный кабинет из назначения преподавателя.
            if ( task .RoomId .HasValue && IsRealRoom(task .RoomId .Value) )
            {
                addRoomId(task .RoomId);

                // 2. Если кабинет записан через дробь, например 307/317, оба считаются доступными.
                foreach ( int linkedRoomId in GetLinkedRoomIds(task .RoomId .Value) )
                    addRoomId(linkedRoomId);
            }

            // 3. Специальные предметы не раскидываем по любым кабинетам.
            if ( IsSpecialArtSubject(task .SubjectName) )
            {
                foreach ( int id in GetRoomIdsByNumbers(new[] { "317" , "307" , "303" , "418" }) )
                    addRoomId(id);

                return result;
            }

            // 4. Обычные предметы можно ставить в любой свободный реальный кабинет.
            foreach ( int id in GetAllRealRoomIds() )
                addRoomId(id);

            return result;
        }

        private bool IsSpecialArtSubject (string subjectName)
        {
            if ( string .IsNullOrWhiteSpace(subjectName) )
                return false;

            string value = subjectName .ToLowerInvariant();

            return value .Contains("рис") ||
                   value .Contains("рисунок") ||
                   value .Contains("живоп") ||
                   value .Contains("ижоц") ||
                   value .Contains("дизайн") ||
                   value .Contains("композиц") ||
                   value .Contains("черчен") ||
                   value .Contains("макет");
        }

        private bool IsRealRoom (int roomId)
        {
            string number = GetRoomNumberByIdSafe(roomId);
            if ( string .IsNullOrWhiteSpace(number) )
                return false;

            string value = number .Trim() .ToLowerInvariant();
            return value != "совм" && value != "совместитель" && value != "-" && value != "нет";
        }

        private List<int> GetLinkedRoomIds (int roomId)
        {
            string number = GetRoomNumberByIdSafe(roomId);
            if ( string .IsNullOrWhiteSpace(number) || !number .Contains("/") )
                return new List<int>();

            var parts = number
.Split(new[] { '/' , '\\' , ';' , ',' , ' ' } , StringSplitOptions .RemoveEmptyEntries)
.Select(x => x .Trim())
.Where(x => !string .IsNullOrWhiteSpace(x))
.ToArray();

            return GetRoomIdsByNumbers(parts);
        }

        private List<int> GetRoomIdsByNumbers (IEnumerable<string> numbers)
        {
            var result = new List<int>();
            if ( numbers == null )
                return result;

            foreach ( string number in numbers )
            {
                if ( string .IsNullOrWhiteSpace(number) )
                    continue;

                int? id = GetRoomIdByNumber(number .Trim());
                if ( id .HasValue && !result .Contains(id .Value) )
                    result .Add(id .Value);
            }

            return result;
        }

        private int? GetRoomIdByNumber (string roomNumber)
        {
            if ( string .IsNullOrWhiteSpace(roomNumber) )
                return null;

            object value = Scalar(@"
SELECT TOP 1 Id
FROM Rooms
WHERE LTRIM(RTRIM(Number)) = @Number" ,
                new SqlParameter("@Number" , roomNumber));

            if ( value == null || value == DBNull .Value )
                return null;

            return Convert .ToInt32(value);
        }

        private List<int> GetAllRealRoomIds ( )
        {
            var result = new List<int>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT Id, Number
FROM Rooms
WHERE Number IS NOT NULL
ORDER BY Number";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                using ( SqlDataReader reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        string number = reader["Number"] == DBNull .Value ? "" : reader["Number"] .ToString();
                        string value = number .Trim() .ToLowerInvariant();

                        if ( string .IsNullOrWhiteSpace(value) || value == "совм" || value == "совместитель" || value == "-" || value == "нет" )
                            continue;

                        int id = Convert .ToInt32(reader["Id"]);
                        if ( !result .Contains(id) )
                            result .Add(id);
                    }
                }
            }

            return result;
        }

        private string GetRoomNumberByIdSafe (int roomId)
        {
            object value = Scalar(@"SELECT Number FROM Rooms WHERE Id = @Id" , new SqlParameter("@Id" , roomId));
            return value == null || value == DBNull .Value ? string .Empty : value .ToString();
        }

        private int GetExpectedLessonNumber (
            int groupId ,
            DateTime date ,
            List<PlacedEntry> placedEntries ,
            int lessonNumber)
        {
            /*
             * Метод нужен, чтобы убрать "окна".
             * Если в день уже стоит 1 пара, следующей предпочтительной будет 2 пара.
             * Если стоят 1 и 2, предпочтительной будет 3 и т.д.
             */
            int lessonsInDay = CountGroupLessonsInDay(groupId , date , placedEntries);
            int expectedLessonNumber = lessonsInDay + 1;

            if ( lessonNumber == expectedLessonNumber )
                return 0;

            if ( lessonNumber < expectedLessonNumber )
                return 1;

            return 2 + lessonNumber;
        }

        private bool CanPlaceTask (
            LessonTask task ,
            TimeSlot slot ,
            List<PlacedEntry> placedEntries ,
            string academicYear ,
            int semester ,
            bool considerTeacherConflicts ,
            bool considerRoomConflicts ,
            bool considerGroupConflicts ,
            bool considerWeeklyLoad ,
            bool allowSameSubjectNear)
        {
            if ( slot .DayOfWeek < 1 || slot .DayOfWeek > 5 )
                return false;

            if ( !IsSlotSuitableForTask(task , slot) )
                return false;

            if ( !IsLessonAllowedForSlot(slot) )
                return false;

            int maxLessonsForDay = GetMaxLessonsForSlot(slot);
            if ( CountGroupLessonsInDay(task .GroupId , slot .Date , placedEntries) >= maxLessonsForDay )
                return false;

            if ( considerWeeklyLoad &&
                CountGroupLessonsInWeek(task .GroupId , slot .WeekNumber , placedEntries) >= MaxLessonsPerWeek )
                return false;

            if ( considerGroupConflicts &&
                HasGroupConflict(task .GroupId , slot , placedEntries , academicYear , semester) )
                return false;

            if ( considerTeacherConflicts &&
                HasTeacherConflict(task .TeacherId , slot , placedEntries , academicYear , semester) )
                return false;

            if ( considerRoomConflicts &&
                !ResolveRoomForSlot(task , slot , placedEntries , academicYear , semester , true) .HasValue )
                return false;

            if ( !allowSameSubjectNear &&
                HasSameSubjectNear(task , slot , placedEntries) )
                return false;

            return true;
        }

        private bool HasSameSubjectNear (
            LessonTask task ,
            TimeSlot slot ,
            List<PlacedEntry> placedEntries)
        {
            return placedEntries .Any(x =>
                x .GroupId == task .GroupId &&
                x .CurriculumItemId == task .CurriculumItemId &&
                x .ScheduleDate == slot .Date &&
                Math .Abs(x .LessonNumber - slot .LessonNumber) == 1);
        }

        private bool HasGroupConflict (
            int groupId ,
            TimeSlot slot ,
            List<PlacedEntry> placedEntries ,
            string academicYear ,
            int semester)
        {
            bool memoryConflict = placedEntries .Any(x =>
                x .GroupId == groupId &&
                x .ScheduleDate == slot .Date &&
                x .LessonNumber == slot .LessonNumber);

            if ( memoryConflict )
                return true;

            return Exists(@"
SELECT COUNT(*)
FROM ScheduleEntries
WHERE GroupId = @GroupId
  AND ScheduleDate = @ScheduleDate
  AND LessonNumber = @LessonNumber
  AND AcademicYear = @AcademicYear
  AND Semester = @Semester" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@ScheduleDate" , slot .Date) ,
                new SqlParameter("@LessonNumber" , slot .LessonNumber) ,
                new SqlParameter("@AcademicYear" , academicYear) ,
                new SqlParameter("@Semester" , semester));
        }

        private bool HasTeacherConflict (
            int teacherId ,
            TimeSlot slot ,
            List<PlacedEntry> placedEntries ,
            string academicYear ,
            int semester)
        {
            bool memoryConflict = placedEntries .Any(x =>
                x .TeacherId == teacherId &&
                x .ScheduleDate == slot .Date &&
                x .LessonNumber == slot .LessonNumber);

            if ( memoryConflict )
                return true;

            return Exists(@"
SELECT COUNT(*)
FROM ScheduleEntries
WHERE TeacherId = @TeacherId
  AND ScheduleDate = @ScheduleDate
  AND LessonNumber = @LessonNumber
  AND AcademicYear = @AcademicYear
  AND Semester = @Semester" ,
                new SqlParameter("@TeacherId" , teacherId) ,
                new SqlParameter("@ScheduleDate" , slot .Date) ,
                new SqlParameter("@LessonNumber" , slot .LessonNumber) ,
                new SqlParameter("@AcademicYear" , academicYear) ,
                new SqlParameter("@Semester" , semester));
        }

        private bool HasRoomConflict (
            int roomId ,
            TimeSlot slot ,
            List<PlacedEntry> placedEntries ,
            string academicYear ,
            int semester)
        {
            bool memoryConflict = placedEntries .Any(x =>
                x .RoomId .HasValue &&
                x .RoomId .Value == roomId &&
                x .ScheduleDate == slot .Date &&
                x .LessonNumber == slot .LessonNumber);

            if ( memoryConflict )
                return true;

            return Exists(@"
SELECT COUNT(*)
FROM ScheduleEntries
WHERE RoomId = @RoomId
  AND ScheduleDate = @ScheduleDate
  AND LessonNumber = @LessonNumber
  AND AcademicYear = @AcademicYear
  AND Semester = @Semester" ,
                new SqlParameter("@RoomId" , roomId) ,
                new SqlParameter("@ScheduleDate" , slot .Date) ,
                new SqlParameter("@LessonNumber" , slot .LessonNumber) ,
                new SqlParameter("@AcademicYear" , academicYear) ,
                new SqlParameter("@Semester" , semester));
        }

        private int SaveScheduleEntry (
            LessonTask task ,
            TimeSlot slot ,
            string academicYear ,
            int semester)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
INSERT INTO ScheduleEntries
(
    ScheduleDate,
    DayOfWeek,
    LessonNumber,
    WeekType,
    GroupId,
    TeacherId,
    SubjectId,
    RoomId,
    EntryType,
    IsReplacement,
    IsGenerated,
    Notes,
    AcademicYear,
    Semester,
    CurriculumItemId,
    AssignmentId,
    GenerationRunId,
    CreatedAt
)
OUTPUT INSERTED.Id
VALUES
(
    @ScheduleDate,
    @DayOfWeek,
    @LessonNumber,
    @WeekType,
    @GroupId,
    @TeacherId,
    @SubjectId,
    @RoomId,
    @EntryType,
    0,
    1,
    @Notes,
    @AcademicYear,
    @Semester,
    @CurriculumItemId,
    @AssignmentId,
    @GenerationRunId,
    GETDATE()
)";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@ScheduleDate" , slot .Date);
                    command .Parameters .AddWithValue("@DayOfWeek" , slot .DayOfWeek);
                    command .Parameters .AddWithValue("@LessonNumber" , slot .LessonNumber);
                    command .Parameters .AddWithValue("@WeekType" , slot .WeekType);
                    command .Parameters .AddWithValue("@GroupId" , task .GroupId);
                    command .Parameters .AddWithValue("@TeacherId" , task .TeacherId);

                    SqlParameter subjectIdParameter = new SqlParameter("@SubjectId" , SqlDbType .Int);
                    subjectIdParameter .Value = task .SubjectId .HasValue
                        ? (object)task .SubjectId .Value
                        : DBNull .Value;
                    command .Parameters .Add(subjectIdParameter);

                    SqlParameter roomIdParameter = new SqlParameter("@RoomId" , SqlDbType .Int);
                    roomIdParameter .Value = task .RoomId .HasValue
                        ? (object)task .RoomId .Value
                        : DBNull .Value;
                    command .Parameters .Add(roomIdParameter);

                    command .Parameters .AddWithValue("@EntryType" , "Занятие");
                    command .Parameters .AddWithValue("@Notes" , "Сгенерировано автоматически");
                    command .Parameters .AddWithValue("@AcademicYear" , academicYear);
                    command .Parameters .AddWithValue("@Semester" , semester);
                    command .Parameters .AddWithValue("@CurriculumItemId" , task .CurriculumItemId);
                    command .Parameters .AddWithValue("@AssignmentId" , task .AssignmentId);
                    command .Parameters .AddWithValue("@GenerationRunId" , _currentGenerationRunId > 0 ? (object)_currentGenerationRunId : DBNull .Value);

                    return Convert .ToInt32(command .ExecuteScalar());
                }
            }
        }

        private List<AcademicPeriodInfo> GetTheoreticalPeriods (
            int groupId ,
            string academicYear ,
            int semester)
        {
            return GetAcademicPeriods(groupId , academicYear , semester)
                .Where(x => IsTheoreticalPeriod(x .PeriodType))
                .Select(x =>
                {
                    x .PeriodKind = "Теория";
                    return x;
                })
                .ToList();
        }

        private List<AcademicPeriodInfo> GetCollegePracticePeriods (
            int groupId ,
            string academicYear ,
            int semester)
        {
            return GetAcademicPeriods(groupId , academicYear , semester)
                .Where(x => IsCollegePracticePeriod(x .PeriodType))
                .Select(x =>
                {
                    x .PeriodKind = "УП";
                    return x;
                })
                .ToList();
        }

        private List<AcademicPeriodInfo> GetGenerationPeriods (
            int groupId ,
            string academicYear ,
            int semester)
        {
            var result = new List<AcademicPeriodInfo>();

            result .AddRange(GetTheoreticalPeriods(groupId , academicYear , semester));
            result .AddRange(GetCollegePracticePeriods(groupId , academicYear , semester));

            return result
                .OrderBy(x => x .StartDate)
                .ToList();
        }

        private List<AcademicPeriodInfo> GetAcademicPeriods (
            int groupId ,
            string academicYear ,
            int semester)
        {
            var result = new List<AcademicPeriodInfo>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT
    acp.StartWeek,
    acp.EndWeek,
    acp.StartDate,
    acp.EndDate,
    acp.PeriodType
FROM AcademicCalendarPeriods acp
INNER JOIN AcademicCalendars ac ON ac.Id = acp.AcademicCalendarId
WHERE acp.GroupId = @GroupId
  AND ac.AcademicYear = @AcademicYear
ORDER BY acp.StartDate";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@GroupId" , groupId);
                    command .Parameters .AddWithValue("@AcademicYear" , academicYear);

                    using ( SqlDataReader reader = command .ExecuteReader() )
                    {
                        while ( reader .Read() )
                        {
                            DateTime startDate = Convert .ToDateTime(reader["StartDate"]);
                            DateTime endDate = Convert .ToDateTime(reader["EndDate"]);

                            if ( !IsPeriodForSemester(startDate , semester) )
                                continue;

                            result .Add(new AcademicPeriodInfo
                            {
                                StartWeek = Convert .ToInt32(reader["StartWeek"]) ,
                                EndWeek = Convert .ToInt32(reader["EndWeek"]) ,
                                StartDate = startDate ,
                                EndDate = endDate ,
                                PeriodType = reader["PeriodType"] == DBNull .Value ? "" : reader["PeriodType"] .ToString()
                            });
                        }
                    }
                }
            }

            return result;
        }

        private bool IsPeriodForSemester (DateTime startDate , int semester)
        {
            if ( semester % 2 == 1 )
                return startDate .Month >= 8 && startDate .Month <= 12;

            return startDate .Month >= 1 && startDate .Month <= 7;
        }

        private bool IsAllowedStudyDay (DateTime date)
        {
            return date .DayOfWeek != DayOfWeek .Saturday &&
                   date .DayOfWeek != DayOfWeek .Sunday;
        }

        private int ConvertDayOfWeek (DateTime date)
        {
            switch ( date .DayOfWeek )
            {
                case DayOfWeek .Monday: return 1;
                case DayOfWeek .Tuesday: return 2;
                case DayOfWeek .Wednesday: return 3;
                case DayOfWeek .Thursday: return 4;
                case DayOfWeek .Friday: return 5;
                case DayOfWeek .Saturday: return 6;
                case DayOfWeek .Sunday: return 7;
                default: return 0;
            }
        }

        private string GetWeekType (int weekNumber)
        {
            return weekNumber % 2 == 0 ? "Четная" : "Нечетная";
        }

        private int CountGroupLessonsInDay (
            int groupId ,
            DateTime date ,
            List<PlacedEntry> placedEntries)
        {

            return placedEntries .Count(x =>
                x .GroupId == groupId &&
                x .ScheduleDate == date .Date);
        }

        private int CountGroupLessonsInWeek (
            int groupId ,
            int weekNumber ,
            List<PlacedEntry> placedEntries)
        {
            return placedEntries .Count(x =>
                x .GroupId == groupId &&
                x .WeekNumber == weekNumber);
        }

        private int ConvertHoursToLessons (decimal hours)
        {
            if ( hours <= 0 )
                return 0;

            return (int)Math .Ceiling(hours / HoursPerLesson);
        }

        private bool HasCurriculumPlan (int groupId)
        {
            return Exists(@"
SELECT COUNT(*)
FROM CurriculumPlans
WHERE GroupId = @GroupId" ,
                new SqlParameter("@GroupId" , groupId));
        }

        private bool HasSemesterSubjects (int groupId , int semester)
        {
            return Exists(@"
SELECT COUNT(*)
FROM CurriculumItemSemesters cis
INNER JOIN CurriculumItems ci ON ci.Id = cis.CurriculumItemId
INNER JOIN CurriculumPlans cp ON cp.Id = ci.CurriculumPlanId
WHERE cp.GroupId = @GroupId
  AND cis.Semester = @Semester" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@Semester" , semester));
        }

        private bool HasCalendar (int groupId , string academicYear)
        {
            return Exists(@"
SELECT COUNT(*)
FROM AcademicCalendarPeriods acp
INNER JOIN AcademicCalendars ac ON ac.Id = acp.AcademicCalendarId
WHERE acp.GroupId = @GroupId
  AND ac.AcademicYear = @AcademicYear" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@AcademicYear" , academicYear));
        }

        private bool HasTheoreticalPeriods (int groupId , string academicYear , int semester)
        {
            return GetTheoreticalPeriods(groupId , academicYear , semester) .Count > 0;
        }

        private bool HasAssignments (int groupId , int semester)
        {
            return Exists(@"
SELECT COUNT(*)
FROM TeacherSubjectAssignments
WHERE GroupId = @GroupId
  AND Semester = @Semester" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@Semester" , semester));
        }

        private bool AllAssignmentsHaveTeachers (int groupId , int semester)
        {
            int emptyCount = Count(@"
SELECT COUNT(*)
FROM TeacherSubjectAssignments
WHERE GroupId = @GroupId
  AND Semester = @Semester
  AND TeacherId IS NULL" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@Semester" , semester));

            int totalCount = Count(@"
SELECT COUNT(*)
FROM TeacherSubjectAssignments
WHERE GroupId = @GroupId
  AND Semester = @Semester" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@Semester" , semester));

            return totalCount > 0 && emptyCount == 0;
        }

        private bool AllAssignmentsHaveRooms (int groupId , int semester)
        {
            int emptyCount = Count(@"
SELECT COUNT(*)
FROM TeacherSubjectAssignments
WHERE GroupId = @GroupId
  AND Semester = @Semester
  AND RoomId IS NULL" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@Semester" , semester));

            int totalCount = Count(@"
SELECT COUNT(*)
FROM TeacherSubjectAssignments
WHERE GroupId = @GroupId
  AND Semester = @Semester" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@Semester" , semester));

            return totalCount > 0 && emptyCount == 0;
        }

        private decimal GetPlanHours (int groupId , int semester)
        {
            object value = Scalar(@"
SELECT ISNULL(SUM(cis.TeacherHours), 0)
FROM CurriculumItemSemesters cis
INNER JOIN CurriculumItems ci ON ci.Id = cis.CurriculumItemId
INNER JOIN CurriculumPlans cp ON cp.Id = ci.CurriculumPlanId
WHERE cp.GroupId = @GroupId
  AND cis.Semester = @Semester" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@Semester" , semester));

            return Convert .ToDecimal(value);
        }

        private decimal GetAssignedHours (int groupId , int semester)
        {
            object value = Scalar(@"
SELECT ISNULL(SUM(Hours), 0)
FROM TeacherSubjectAssignments
WHERE GroupId = @GroupId
  AND Semester = @Semester" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@Semester" , semester));

            return Convert .ToDecimal(value);
        }

        private string GetTheoreticalPeriodInfo (int groupId , string academicYear , int semester)
        {
            var parts = new List<string>();
            var periods = GetTheoreticalPeriods(groupId , academicYear , semester);

            foreach ( var period in periods )
            {
                parts .Add(
                    period .StartDate .ToString("dd.MM.yyyy") +
                    " - " +
                    period .EndDate .ToString("dd.MM.yyyy"));
            }

            if ( parts .Count == 0 )
                return "Периоды не найдены";

            return string .Join("; " , parts);
        }

        private bool Exists (string query , params SqlParameter[] parameters)
        {
            return Count(query , parameters) > 0;
        }

        private int Count (string query , params SqlParameter[] parameters)
        {
            object value = Scalar(query , parameters);

            if ( value == null || value == DBNull .Value )
                return 0;

            return Convert .ToInt32(value);
        }

        private object Scalar (string query , params SqlParameter[] parameters)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    foreach ( SqlParameter parameter in parameters )
                        command .Parameters .Add(parameter);

                    return command .ExecuteScalar();
                }
            }
        }


        public int CountGeneratedScheduleForGroups (
            List<int> groupIds ,
            string academicYear ,
            DateTime? startDate ,
            DateTime? endDate)
        {
            if ( groupIds == null || groupIds .Count == 0 )
                return 0;

            int total = 0;

            foreach ( int groupId in groupIds .Distinct() )
            {
                total += Count(@"
SELECT COUNT(*)
FROM ScheduleEntries
WHERE GroupId = @GroupId
  AND AcademicYear = @AcademicYear
  AND IsGenerated = 1
  AND(@StartDate IS NULL OR ScheduleDate >= @StartDate)
  AND(@EndDate IS NULL OR ScheduleDate <= @EndDate)" ,
                    new SqlParameter("@GroupId" , groupId) ,
                    new SqlParameter("@AcademicYear" , academicYear) ,
                    new SqlParameter("@StartDate" , (object)startDate ?? DBNull .Value) ,
                    new SqlParameter("@EndDate" , (object)endDate ?? DBNull .Value));
            }

            return total;
        }

        public int DeleteGeneratedScheduleForGroups (
            List<int> groupIds ,
            string academicYear ,
            DateTime? startDate ,
            DateTime? endDate)
        {
            if ( groupIds == null || groupIds .Count == 0 )
                return 0;

            int total = 0;

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                foreach ( int groupId in groupIds .Distinct() )
                {
                    string query = @"
DELETE FROM ScheduleEntries
WHERE GroupId = @GroupId
  AND AcademicYear = @AcademicYear
  AND IsGenerated = 1
  AND(@StartDate IS NULL OR ScheduleDate >= @StartDate)
  AND(@EndDate IS NULL OR ScheduleDate <= @EndDate)";

                    using ( SqlCommand command = new SqlCommand(query , connection) )
                    {
                        command .Parameters .AddWithValue("@GroupId" , groupId);
                        command .Parameters .AddWithValue("@AcademicYear" , academicYear);
                        command .Parameters .AddWithValue("@StartDate" , (object)startDate ?? DBNull .Value);
                        command .Parameters .AddWithValue("@EndDate" , (object)endDate ?? DBNull .Value);
                        total += command .ExecuteNonQuery();
                    }
                }
            }

            return total;
        }

        public List<int> GetSemesters ( )
        {
            return new List<int> { 1 , 2 };
        }

        public List<GenerationReadinessItem> CheckReadinessForGroups (List<int> groupIds , int semester , string academicYear)
        {
            var result = new List<GenerationReadinessItem>();

            if ( groupIds == null || groupIds .Count == 0 )
            {
                result .Add(new GenerationReadinessItem
                {
                    CheckName = "Выбор групп" ,
                    Description = "Не выбраны группы для проверки готовности." ,
                    IsSuccess = false
                });
                return result;
            }

            foreach ( int groupId in groupIds )
            {
                string groupName = GetGroupNameById(groupId);
                foreach ( var item in CheckReadiness(groupId , semester , academicYear) )
                {
                    item .CheckName = groupName + ": " + item .CheckName;
                    result .Add(item);
                }
            }

            return result;
        }

        public CourseGenerationResult GenerateForGroups (List<int> groupIds , int semester , string academicYear , object periodOption)
        {
            DateTime? startDate = GetObjectDateProperty(periodOption , "StartDate");
            DateTime? endDate = GetObjectDateProperty(periodOption , "EndDate");

            return GenerateForGroups(groupIds , semester , academicYear , startDate , endDate , true , true , true , true , true);
        }

        public CourseGenerationResult GenerateForGroups (
            List<int> groupIds ,
            int semester ,
            string academicYear ,
            DateTime? startDate ,
            DateTime? endDate ,
            bool considerTeacherConflicts ,
            bool considerRoomConflicts ,
            bool considerGroupConflicts ,
            bool considerLongSubjects ,
            bool considerCalendar)
        {
            var result = new CourseGenerationResult
            {
                SelectedGroupsCount = groupIds == null ? 0 : groupIds .Count ,
                SuccessCount = 0 ,
                WarningCount = 0 ,
                ErrorCount = 0 ,
                TotalPlacedLessons = 0
            };

            if ( groupIds == null || groupIds .Count == 0 )
                return result;

            _currentGenerationRunId = CreateGenerationRun(semester , academicYear , startDate , endDate , groupIds);

            foreach ( int groupId in groupIds )
            {
                string groupName = GetGroupNameById(groupId);

                try
                {
                    GenerationResult groupResult = GenerateSchedule(
                        groupId ,
                        semester ,
                        academicYear ,
                        startDate ,
                        endDate ,
                        considerTeacherConflicts ,
                        considerRoomConflicts ,
                        considerGroupConflicts ,
                        considerLongSubjects ,
                        considerCalendar);

                    bool partial = groupResult .NotPlacedTasks > 0;

                    if ( partial )
                        result .WarningCount++;
                    else
                        result .SuccessCount++;

                    result .TotalPlacedLessons += groupResult .PlacedTasks;

                    result .Statuses .Add(new CourseGenerationStatusItem
                    {
                        GroupName = groupName ,
                        Status = partial ? "Частично" : "Успешно" ,
                        PlacedLessons = groupResult .PlacedTasks ,
                        Details = groupResult .Message
                    });

                    if ( partial )
                    {
                        result .Conflicts .Add(new Conflict
                        {
                            GroupName = groupName ,
                            ConflictType = "Неразмещённые занятия" ,
                            Description = "Не удалось разместить занятий: " + groupResult .NotPlacedTasks + "." ,
                            Recommendation = "Проверьте доступные учебные недели, кабинеты, занятость преподавателей и ограничения 18 пар в неделю / 4 пары в день."
                        });
                    }
                }
                catch ( Exception ex )
                {
                    result .ErrorCount++;

                    result .Statuses .Add(new CourseGenerationStatusItem
                    {
                        GroupName = groupName ,
                        Status = "Ошибка" ,
                        PlacedLessons = 0 ,
                        Details = ex .Message
                    });

                    result .Conflicts .Add(new Conflict
                    {
                        GroupName = groupName ,
                        ConflictType = "Ошибка генерации" ,
                        Description = ex .Message ,
                        Recommendation = "Проверьте учебный план, нагрузку, преподавателей, кабинеты и график учебного процесса."
                    });
                }
            }

            _currentGenerationRunId = 0;
            return result;
        }

        public List<GeneratedScheduleEntryDisplayItem> GetGeneratedSchedule (List<int> groupIds , int semester , string academicYear , DateTime? startDate , DateTime? endDate)
        {
            var result = new List<GeneratedScheduleEntryDisplayItem>();

            if ( groupIds == null )
                return result;

            foreach ( int groupId in groupIds )
            {
                result .AddRange(GetGeneratedSchedule(groupId , semester , academicYear)
.Where(x => (!startDate .HasValue || x .ScheduleDate >= startDate .Value .Date) &&
                                (!endDate .HasValue || x .ScheduleDate <= endDate .Value .Date) &&
                                x .DayOfWeek >= 1 && x .DayOfWeek <= 5));
            }

            return result
.OrderBy(x => x .GroupName)
.ThenBy(x => x .ScheduleDate)
.ThenBy(x => x .LessonNumber)
.ToList();
        }

        public List<CourseScheduleWeekViewItem> BuildCourseWeekViews (List<int> groupIds , int semester , string academicYear , DateTime? startDate , DateTime? endDate)
        {
            var schedule = GetGeneratedSchedule(groupIds , semester , academicYear , startDate , endDate);
            var result = new List<CourseScheduleWeekViewItem>();
            var groups = schedule
.GroupBy(x => x .GroupName)
.Select((x , index) => new CourseScheduleGroupHeader
{
    GroupName = x .Key ,
    OrderNumber = index + 1
})
.ToList();

            int weekIndex = 1;
            foreach ( var week in schedule .GroupBy(x => GetWeekStart(x .ScheduleDate)) .OrderBy(x => x .Key) )
            {
                var view = new CourseScheduleWeekViewItem
                {
                    WeekIndex = weekIndex++ ,
                    WeekStartDate = week .Key ,
                    WeekEndDate = week .Key .AddDays(4)
                };

                foreach ( var group in groups )
                    view .GroupHeaders .Add(group);

                for ( int day = 1 ; day <= 5 ; day++ )
                {
                    var dayBlock = new CourseScheduleDayBlock
                    {
                        DayOfWeek = day ,
                        DayName = GetRussianDayName(day) ,
                        VerticalDayName = ToVerticalText(GetRussianDayName(day) .ToUpper())
                    };

                    for ( int lesson = 1 ; lesson <= MaxLessonsPerDay ; lesson++ )
                    {
                        var row = new CourseScheduleRow { LessonNumber = lesson };

                        foreach ( var group in groups )
                        {
                            var lessonEntry = week .FirstOrDefault(x =>
                                x .GroupName == group .GroupName &&
                                x .DayOfWeek == day &&
                                x .LessonNumber == lesson);

                            row .Cells .Add(new CourseScheduleLessonCell
                            {
                                GroupName = group .GroupName ,
                                HasLesson = lessonEntry != null ,
                                SubjectName = lessonEntry == null ? "" : lessonEntry .SubjectName ,
                                TeacherName = lessonEntry == null ? "" : lessonEntry .TeacherName ,
                                RoomNumber = lessonEntry == null ? "" : lessonEntry .RoomNumber
                            });
                        }

                        dayBlock .Rows .Add(row);
                    }

                    view .Days .Add(dayBlock);
                }

                result .Add(view);
            }

            return result;
        }

        private DateTime GetWeekStart (DateTime date)
        {
            int diff = ((int)date .DayOfWeek + 6) % 7;
            return date .Date .AddDays(-diff);
        }

        private string GetRussianDayName (int day)
        {
            switch ( day )
            {
                case 1: return "Понедельник";
                case 2: return "Вторник";
                case 3: return "Среда";
                case 4: return "Четверг";
                case 5: return "Пятница";
                default: return "";
            }
        }

        private string ToVerticalText (string text)
        {
            if ( string .IsNullOrWhiteSpace(text) )
                return "";

            return string .Join("\n" , text .ToCharArray());
        }

        private void GetSemesterGenerationBounds (int groupId , string academicYear , int semester , out DateTime? startDate , out DateTime? endDate)
        {
            var periods = GetTheoreticalPeriods(groupId , academicYear , semester);

            if ( periods .Count == 0 )
            {
                startDate = null;
                endDate = null;
                return;
            }

            startDate = periods .Min(x => x .StartDate);
            endDate = periods .Max(x => x .EndDate);
        }

        private int CountStudyWeeks (int groupId , string academicYear , int semester , DateTime? startDate , DateTime? endDate)
        {
            var periods = GetTheoreticalPeriods(groupId , academicYear , semester);
            var weekNumbers = new HashSet<int>();

            foreach ( var period in periods )
            {
                DateTime rangeStart = startDate .HasValue && startDate .Value .Date > period .StartDate .Date
                    ? startDate .Value .Date
                    : period .StartDate .Date;

                DateTime rangeEnd = endDate .HasValue && endDate .Value .Date < period .EndDate .Date
                    ? endDate .Value .Date
                    : period .EndDate .Date;

                if ( rangeStart > rangeEnd )
                    continue;

                DateTime date = rangeStart;
                while ( date <= rangeEnd )
                {
                    if ( IsAllowedStudyDay(date) )
                    {
                        int weekNumber = period .StartWeek + ((date .Date - period .StartDate .Date) .Days / 7);
                        weekNumbers .Add(weekNumber);
                    }

                    date = date .AddDays(1);
                }
            }

            return weekNumbers .Count;
        }


        private int CountCollegePracticeWeeks (int groupId , string academicYear , int semester , DateTime? startDate , DateTime? endDate)
        {
            var periods = GetCollegePracticePeriods(groupId , academicYear , semester);
            var weekNumbers = new HashSet<int>();

            foreach ( var period in periods )
            {
                DateTime rangeStart = startDate .HasValue && startDate .Value .Date > period .StartDate .Date
                    ? startDate .Value .Date
                    : period .StartDate .Date;

                DateTime rangeEnd = endDate .HasValue && endDate .Value .Date < period .EndDate .Date
                    ? endDate .Value .Date
                    : period .EndDate .Date;

                if ( rangeStart > rangeEnd )
                    continue;

                DateTime date = rangeStart;
                while ( date <= rangeEnd )
                {
                    if ( IsAllowedStudyDay(date) )
                    {
                        int weekNumber = period .StartWeek + ((date .Date - period .StartDate .Date) .Days / 7);
                        weekNumbers .Add(weekNumber);
                    }

                    date = date .AddDays(1);
                }
            }

            return weekNumbers .Count;
        }

        private int CountAlreadyScheduledLessons (
            int assignmentId ,
            int groupId ,
            int semester ,
            string academicYear ,
            DateTime? startDate ,
            DateTime? endDate)
        {
            /*
             * Здесь не считаем текущие автоматически сгенерированные записи,
             * потому что перед новой генерацией они очищаются.
             * Считаем только вручную внесённые пары и замены, чтобы в будущем
             * можно было вычитать уже проведённые занятия.
             */
            return Count(@"
SELECT COUNT(*)
FROM ScheduleEntries
WHERE GroupId = @GroupId
  AND Semester = @Semester
  AND AcademicYear = @AcademicYear
  AND AssignmentId = @AssignmentId
  AND ISNULL(IsGenerated, 0) = 0
  AND(@StartDate IS NULL OR ScheduleDate >= @StartDate)
  AND(@EndDate IS NULL OR ScheduleDate <= @EndDate)" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@Semester" , semester) ,
                new SqlParameter("@AcademicYear" , academicYear) ,
                new SqlParameter("@AssignmentId" , assignmentId) ,
                new SqlParameter("@StartDate" , (object)startDate ?? DBNull .Value) ,
                new SqlParameter("@EndDate" , (object)endDate ?? DBNull .Value));
        }

        private DateTime? GetObjectDateProperty (object source , string propertyName)
        {
            if ( source == null )
                return null;

            var property = source .GetType() .GetProperty(propertyName);
            if ( property == null )
                return null;

            object value = property .GetValue(source , null);
            if ( value == null )
                return null;

            try
            {
                return Convert .ToDateTime(value);
            }
            catch
            {
                return null;
            }
        }

        private string GetGroupNameById (int groupId)
        {
            return GetGroups() .FirstOrDefault(x => x .Id == groupId)?.Name ?? ("ID " + groupId);
        }

        private class LessonAssignmentInfo
        {
            public int AssignmentId { get; set; }
            public int GroupId { get; set; }
            public int TeacherId { get; set; }
            public int? SubjectId { get; set; }
            public int? RoomId { get; set; }
            public int CurriculumItemId { get; set; }
            public decimal Hours { get; set; }
            public int LessonsCount { get; set; }
            public string SubjectIndex { get; set; }
            public string SubjectName { get; set; }
        }

        private class LessonTask
        {
            public int Order { get; set; }
            public int AssignmentId { get; set; }
            public int GroupId { get; set; }
            public int TeacherId { get; set; }
            public int? SubjectId { get; set; }
            public int? RoomId { get; set; }
            public int CurriculumItemId { get; set; }
            public string SubjectIndex { get; set; }
            public string SubjectName { get; set; }
        }

        private class TimeSlot
        {
            public DateTime Date { get; set; }
            public int DayOfWeek { get; set; }
            public int LessonNumber { get; set; }
            public int WeekNumber { get; set; }
            public string WeekType { get; set; }
            public string PeriodKind { get; set; }
        }

        private class PlacedEntry
        {
            public int Id { get; set; }
            public int GroupId { get; set; }
            public int TeacherId { get; set; }
            public int? RoomId { get; set; }
            public int? SubjectId { get; set; }
            public int CurriculumItemId { get; set; }
            public int AssignmentId { get; set; }
            public DateTime ScheduleDate { get; set; }
            public int WeekNumber { get; set; }
            public int LessonNumber { get; set; }
        }

        private class AcademicPeriodInfo
        {
            public int StartWeek { get; set; }
            public int EndWeek { get; set; }
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
            public string PeriodType { get; set; }
            public string PeriodKind { get; set; }
        }
    }
}
