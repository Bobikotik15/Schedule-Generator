using Schedule_Generator .Data .Db;
using Schedule_Generator .Models;
using System;
using System .Collections .Generic;
using System .Data;
using System .Data .SqlClient;
using System .Linq;

namespace Schedule_Generator .Services
{
    public class SchedulePlannerService
    {
        private const int MaxLessonsPerDay = 4;
        private const int MaxLessonsPerWeek = 18;

        public List<SelectableGenerationGroup> GetGroups ( )
        {
            var result = new List<SelectableGenerationGroup>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();
                string query = @"
SELECT Id, Name
FROM Groups
ORDER BY Name";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                using ( SqlDataReader reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        result .Add(new SelectableGenerationGroup
                        {
                            Id = Convert .ToInt32(reader["Id"]) ,
                            Name = reader["Name"] .ToString() ,
                            IsSelected = false
                        });
                    }
                }
            }

            return result;
        }

        public List<PlannerAssignmentItem> GetAssignmentsWithRemaining (
            int groupId ,
            int semester ,
            string academicYear ,
            DateTime startDate ,
            DateTime endDate)
        {
            var result = new List<PlannerAssignmentItem>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT
    tsa.Id AS AssignmentId,
    tsa.GroupId,
    g.Name AS GroupName,
    tsa.Semester,
    tsa.TeacherId,
    ISNULL(t.FullName, N'Не назначен') AS TeacherName,
    tsa.SubjectId,
    tsa.CurriculumItemId,
    ci.ItemIndex,
    ci.Name AS SubjectName,
    tsa.RoomId,
    ISNULL(r.Number, r.Name) AS RoomNumber,
    tsa.Hours,
    (
        SELECT COUNT(*)
        FROM ScheduleEntries se
        WHERE se.AssignmentId = tsa.Id
          AND se.GroupId = tsa.GroupId
          AND se.Semester = tsa.Semester
          AND se.AcademicYear = @AcademicYear
          AND se.ScheduleDate >= @StartDate
          AND se.ScheduleDate <= @EndDate
          AND ISNULL(se.IsReplacement, 0) = 0
    ) AS PlacedLessons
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
                    command .Parameters .AddWithValue("@AcademicYear" , academicYear);
                    command .Parameters .AddWithValue("@StartDate" , startDate .Date);
                    command .Parameters .AddWithValue("@EndDate" , endDate .Date);

                    using ( SqlDataReader reader = command .ExecuteReader() )
                    {
                        while ( reader .Read() )
                        {
                            decimal hours = reader["Hours"] == DBNull .Value ? 0 : Convert .ToDecimal(reader["Hours"]);
                            int fullSemesterLessons = ConvertHoursToLessons(hours);
                            int requiredForPeriod = CalculateRequiredLessonsForPeriod(fullSemesterLessons);
                            int placed = reader["PlacedLessons"] == DBNull .Value ? 0 : Convert .ToInt32(reader["PlacedLessons"]);

                            var item = new PlannerAssignmentItem
                            {
                                AssignmentId = Convert .ToInt32(reader["AssignmentId"]) ,
                                GroupId = Convert .ToInt32(reader["GroupId"]) ,
                                GroupName = reader["GroupName"] .ToString() ,
                                Semester = Convert .ToInt32(reader["Semester"]) ,
                                TeacherId = reader["TeacherId"] == DBNull .Value ? 0 : Convert .ToInt32(reader["TeacherId"]) ,
                                TeacherName = reader["TeacherName"] .ToString() ,
                                SubjectId = reader["SubjectId"] == DBNull .Value ? (int?)null : Convert .ToInt32(reader["SubjectId"]) ,
                                CurriculumItemId = Convert .ToInt32(reader["CurriculumItemId"]) ,
                                SubjectIndex = reader["ItemIndex"] == DBNull .Value ? string .Empty : reader["ItemIndex"] .ToString() ,
                                SubjectName = reader["SubjectName"] .ToString() ,
                                PriorityRoomId = reader["RoomId"] == DBNull .Value ? (int?)null : Convert .ToInt32(reader["RoomId"]) ,
                                PriorityRoomNumber = reader["RoomNumber"] == DBNull .Value ? string .Empty : reader["RoomNumber"] .ToString() ,
                                Hours = hours ,
                                RequiredLessons = requiredForPeriod ,
                                PlacedLessons = placed ,
                                RemainingLessons = Math .Max(0 , requiredForPeriod - placed)
                            };

                            result .Add(item);
                        }
                    }
                }
            }

            return result;
        }

        public List<PlannerSlotItem> GetAvailableSlots (
            PlannerAssignmentItem assignment ,
            string academicYear ,
            DateTime startDate ,
            DateTime endDate)
        {
            var result = new List<PlannerSlotItem>();

            if ( assignment == null || assignment .TeacherId <= 0 )
                return result;

            DateTime date = startDate .Date;
            while ( date <= endDate .Date )
            {
                int day = ConvertDayOfWeek(date);
                if ( day >= 1 && day <= 5 )
                {
                    // Планировщик работает как ручной редактор: показываем все варианты,
                    // где свободны группа, преподаватель и есть хотя бы один свободный кабинет.
                    // Ограничения 4 пары/18 пар здесь не скрывают слот, потому что пользователь
                    // вручную исправляет проблемное расписание.
                    for ( int lesson = 1 ; lesson <= 5 ; lesson++ )
                    {
                        if ( IsGroupBusy(assignment .GroupId , date , lesson , academicYear , assignment .Semester) ) continue;
                        if ( IsTeacherBusy(assignment .TeacherId , date , lesson , academicYear , assignment .Semester) ) continue;

                        int freeRooms = GetFreeRooms(date , lesson , academicYear , assignment .Semester , assignment .PriorityRoomId) .Count;
                        if ( freeRooms == 0 ) continue;

                        result .Add(new PlannerSlotItem
                        {
                            Date = date ,
                            DayOfWeek = day ,
                            DayName = GetRussianDayName(day) ,
                            LessonNumber = lesson ,
                            WeekType = GetWeekType(GetWeekIndex(startDate , date)) ,
                            FreeRoomsCount = freeRooms
                        });
                    }
                }

                date = date .AddDays(1);
            }

            return result
                .OrderBy(x => x .Date)
                .ThenBy(x => x .LessonNumber)
                .ToList();
        }

        public List<PlannerRoomItem> GetFreeRooms (
            DateTime date ,
            int lessonNumber ,
            string academicYear ,
            int semester ,
            int? priorityRoomId)
        {
            var result = new List<PlannerRoomItem>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT r.Id,
       ISNULL(NULLIF(r.Number, N''), r.Name) AS Number,
       r.Name
FROM Rooms r
WHERE NOT EXISTS
(
    SELECT 1
    FROM ScheduleEntries se
    WHERE se.RoomId = r.Id
      AND se.ScheduleDate = @ScheduleDate
      AND se.LessonNumber = @LessonNumber
      AND se.AcademicYear = @AcademicYear
      AND se.Semester = @Semester
)
ORDER BY CASE WHEN r.Id = @PriorityRoomId THEN 0 ELSE 1 END,
         ISNULL(r.Number, r.Name)";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@ScheduleDate" , date .Date);
                    command .Parameters .AddWithValue("@LessonNumber" , lessonNumber);
                    command .Parameters .AddWithValue("@AcademicYear" , academicYear);
                    command .Parameters .AddWithValue("@Semester" , semester);
                    command .Parameters .AddWithValue("@PriorityRoomId" , priorityRoomId .HasValue ? (object)priorityRoomId .Value : DBNull .Value);

                    using ( SqlDataReader reader = command .ExecuteReader() )
                    {
                        while ( reader .Read() )
                        {
                            int id = Convert .ToInt32(reader["Id"]);
                            result .Add(new PlannerRoomItem
                            {
                                Id = id ,
                                Number = reader["Number"] == DBNull .Value ? string .Empty : reader["Number"] .ToString() ,
                                Name = reader["Name"] == DBNull .Value ? string .Empty : reader["Name"] .ToString() ,
                                RoomType = string .Empty ,
                                IsPriority = priorityRoomId .HasValue && priorityRoomId .Value == id
                            });
                        }
                    }
                }
            }

            return result;
        }

        public void PlaceLessonManually (
            PlannerAssignmentItem assignment ,
            PlannerSlotItem slot ,
            PlannerRoomItem room ,
            string academicYear)
        {
            if ( assignment == null ) throw new Exception("Не выбрано занятие для размещения.");
            if ( slot == null ) throw new Exception("Не выбран свободный слот.");
            if ( room == null ) throw new Exception("Не выбран кабинет.");

            if ( IsGroupBusy(assignment .GroupId , slot .Date , slot .LessonNumber , academicYear , assignment .Semester) )
                throw new Exception("У группы уже есть занятие в выбранный слот.");

            if ( IsTeacherBusy(assignment .TeacherId , slot .Date , slot .LessonNumber , academicYear , assignment .Semester) )
                throw new Exception("Преподаватель занят в выбранный слот.");

            if ( IsRoomBusy(room .Id , slot .Date , slot .LessonNumber , academicYear , assignment .Semester) )
                throw new Exception("Кабинет занят в выбранный слот.");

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
    CreatedAt
)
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
    0,
    @Notes,
    @AcademicYear,
    @Semester,
    @CurriculumItemId,
    @AssignmentId,
    GETDATE()
)";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@ScheduleDate" , slot .Date .Date);
                    command .Parameters .AddWithValue("@DayOfWeek" , slot .DayOfWeek);
                    command .Parameters .AddWithValue("@LessonNumber" , slot .LessonNumber);
                    command .Parameters .AddWithValue("@WeekType" , slot .WeekType);
                    command .Parameters .AddWithValue("@GroupId" , assignment .GroupId);
                    command .Parameters .AddWithValue("@TeacherId" , assignment .TeacherId);

                    SqlParameter subjectParameter = new SqlParameter("@SubjectId" , SqlDbType .Int);
                    subjectParameter .Value = assignment .SubjectId .HasValue ? (object)assignment .SubjectId .Value : DBNull .Value;
                    command .Parameters .Add(subjectParameter);

                    command .Parameters .AddWithValue("@RoomId" , room .Id);
                    command .Parameters .AddWithValue("@EntryType" , "Занятие");
                    command .Parameters .AddWithValue("@Notes" , "Размещено вручную через планировщик");
                    command .Parameters .AddWithValue("@AcademicYear" , academicYear);
                    command .Parameters .AddWithValue("@Semester" , assignment .Semester);
                    command .Parameters .AddWithValue("@CurriculumItemId" , assignment .CurriculumItemId);
                    command .Parameters .AddWithValue("@AssignmentId" , assignment .AssignmentId);

                    command .ExecuteNonQuery();
                }
            }
        }

        private int ConvertHoursToLessons (decimal hours)
        {
            if ( hours <= 0 ) return 0;
            return (int)Math .Ceiling(hours / 2m);
        }

        private int CalculateRequiredLessonsForPeriod (int semesterLessons)
        {
            if ( semesterLessons <= 0 ) return 0;
            return (int)Math .Ceiling(semesterLessons / 2.0);
        }

        private bool IsGroupBusy (int groupId , DateTime date , int lessonNumber , string academicYear , int semester)
        {
            return Count(@"
SELECT COUNT(*)
FROM ScheduleEntries
WHERE GroupId = @GroupId
  AND ScheduleDate = @ScheduleDate
  AND LessonNumber = @LessonNumber
  AND AcademicYear = @AcademicYear
  AND Semester = @Semester" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@ScheduleDate" , date .Date) ,
                new SqlParameter("@LessonNumber" , lessonNumber) ,
                new SqlParameter("@AcademicYear" , academicYear) ,
                new SqlParameter("@Semester" , semester)) > 0;
        }

        private bool IsTeacherBusy (int teacherId , DateTime date , int lessonNumber , string academicYear , int semester)
        {
            return Count(@"
SELECT COUNT(*)
FROM ScheduleEntries
WHERE TeacherId = @TeacherId
  AND ScheduleDate = @ScheduleDate
  AND LessonNumber = @LessonNumber
  AND AcademicYear = @AcademicYear
  AND Semester = @Semester" ,
                new SqlParameter("@TeacherId" , teacherId) ,
                new SqlParameter("@ScheduleDate" , date .Date) ,
                new SqlParameter("@LessonNumber" , lessonNumber) ,
                new SqlParameter("@AcademicYear" , academicYear) ,
                new SqlParameter("@Semester" , semester)) > 0;
        }

        private bool IsRoomBusy (int roomId , DateTime date , int lessonNumber , string academicYear , int semester)
        {
            return Count(@"
SELECT COUNT(*)
FROM ScheduleEntries
WHERE RoomId = @RoomId
  AND ScheduleDate = @ScheduleDate
  AND LessonNumber = @LessonNumber
  AND AcademicYear = @AcademicYear
  AND Semester = @Semester" ,
                new SqlParameter("@RoomId" , roomId) ,
                new SqlParameter("@ScheduleDate" , date .Date) ,
                new SqlParameter("@LessonNumber" , lessonNumber) ,
                new SqlParameter("@AcademicYear" , academicYear) ,
                new SqlParameter("@Semester" , semester)) > 0;
        }

        private int CountGroupLessonsInDay (int groupId , DateTime date , string academicYear , int semester)
        {
            return Count(@"
SELECT COUNT(*)
FROM ScheduleEntries
WHERE GroupId = @GroupId
  AND ScheduleDate = @ScheduleDate
  AND AcademicYear = @AcademicYear
  AND Semester = @Semester
  AND ISNULL(EntryType, N'Занятие') <> N'Классный час'" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@ScheduleDate" , date .Date) ,
                new SqlParameter("@AcademicYear" , academicYear) ,
                new SqlParameter("@Semester" , semester));
        }

        private int CountGroupLessonsInWeek (int groupId , DateTime weekStart , string academicYear , int semester)
        {
            return Count(@"
SELECT COUNT(*)
FROM ScheduleEntries
WHERE GroupId = @GroupId
  AND ScheduleDate >= @StartDate
  AND ScheduleDate <= @EndDate
  AND AcademicYear = @AcademicYear
  AND Semester = @Semester
  AND ISNULL(EntryType, N'Занятие') <> N'Классный час'" ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@StartDate" , weekStart .Date) ,
                new SqlParameter("@EndDate" , weekStart .Date .AddDays(4)) ,
                new SqlParameter("@AcademicYear" , academicYear) ,
                new SqlParameter("@Semester" , semester));
        }

        private int Count (string query , params SqlParameter[] parameters)
        {
            object value = Scalar(query , parameters);
            if ( value == null || value == DBNull .Value ) return 0;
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

        private int ConvertDayOfWeek (DateTime date)
        {
            if ( date .DayOfWeek == DayOfWeek .Monday ) return 1;
            if ( date .DayOfWeek == DayOfWeek .Tuesday ) return 2;
            if ( date .DayOfWeek == DayOfWeek .Wednesday ) return 3;
            if ( date .DayOfWeek == DayOfWeek .Thursday ) return 4;
            if ( date .DayOfWeek == DayOfWeek .Friday ) return 5;
            if ( date .DayOfWeek == DayOfWeek .Saturday ) return 6;
            return 7;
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
                default: return string .Empty;
            }
        }

        private DateTime GetWeekStart (DateTime date)
        {
            int diff = ((int)date .DayOfWeek + 6) % 7;
            return date .Date .AddDays(-diff);
        }

        private int GetWeekIndex (DateTime periodStart , DateTime date)
        {
            DateTime firstWeek = GetWeekStart(periodStart);
            DateTime currentWeek = GetWeekStart(date);
            return ((currentWeek - firstWeek) .Days / 7) + 1;
        }

        private string GetWeekType (int weekIndex)
        {
            return weekIndex % 2 == 0 ? "Четная" : "Нечетная";
        }
    }
}
