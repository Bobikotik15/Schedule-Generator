using Schedule_Generator .Data .Db;
using Schedule_Generator .Models;
using System;
using System .Collections .Generic;
using System .Data .SqlClient;
using System .Linq;

namespace Schedule_Generator .Services
{
    public class SchedulePlannerService
    {
        public List<SelectableGenerationGroup> GetGroups ( )
        {
            var result = new List<SelectableGenerationGroup>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string sql = @"
SELECT Id, Name,
CASE
    WHEN TRY_CONVERT(INT, Course) IS NOT NULL THEN TRY_CONVERT(INT, Course)
    WHEN Name LIKE N'%25%' THEN 1
    WHEN Name LIKE N'%24%' THEN 2
    WHEN Name LIKE N'%23%' THEN 3
    WHEN Name LIKE N'%22%' THEN 4
    ELSE 1
END AS CourseNumber
FROM Groups
ORDER BY CourseNumber, Name";

                using ( SqlCommand command = new SqlCommand(sql , connection) )
                using ( SqlDataReader reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        result .Add(new SelectableGenerationGroup
                        {
                            Id = Convert .ToInt32(reader["Id"]) ,
                            Name = reader["Name"] .ToString() ,
                            Course = reader["CourseNumber"] == DBNull .Value ? 1 : Convert .ToInt32(reader["CourseNumber"]) ,
                            IsSelected = false
                        });
                    }
                }
            }

            return result;
        }

        public List<Teacher> GetTeachers ( )
        {
            var result = new List<Teacher>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                using ( SqlCommand command = new SqlCommand("SELECT Id, FullName FROM Teachers ORDER BY FullName" , connection) )
                using ( SqlDataReader reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        result .Add(new Teacher
                        {
                            Id = Convert .ToInt32(reader["Id"]) ,
                            FullName = reader["FullName"] .ToString()
                        });
                    }
                }
            }

            return result;
        }

        public List<PlannerRoomItem> GetRooms ( )
        {
            var result = new List<PlannerRoomItem>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string sql = @"SELECT Id, Number, Name, RoomType FROM Rooms ORDER BY Number";

                using ( SqlCommand command = new SqlCommand(sql , connection) )
                using ( SqlDataReader reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        result .Add(new PlannerRoomItem
                        {
                            Id = Convert .ToInt32(reader["Id"]) ,
                            Number = reader["Number"] == DBNull .Value ? "" : reader["Number"] .ToString() ,
                            Name = reader["Name"] == DBNull .Value ? "" : reader["Name"] .ToString() ,
                            RoomType = reader["RoomType"] == DBNull .Value ? "" : reader["RoomType"] .ToString()
                        });
                    }
                }
            }

            return result;
        }

        public bool HasScheduleEntriesForGroupPeriod (int groupId , string academicYear , DateTime startDate , DateTime endDate)
        {
            string sql = @"
SELECT COUNT(*)
FROM ScheduleEntries
WHERE GroupId = @GroupId
  AND AcademicYear = @AcademicYear
  AND ScheduleDate >= @StartDate
  AND ScheduleDate <= @EndDate";

            int count = ExecuteCount(sql ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@AcademicYear" , academicYear) ,
                new SqlParameter("@StartDate" , startDate .Date) ,
                new SqlParameter("@EndDate" , endDate .Date));

            return count > 0;
        }

        public List<PlannerScheduleEntryItem> GetScheduleForPeriod (int groupId , string academicYear , DateTime startDate , DateTime endDate)
        {
            var result = new List<PlannerScheduleEntryItem>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string sql = @"
SELECT
    se.Id,
    se.ScheduleDate,
    se.DayOfWeek,
    se.LessonNumber,
    se.WeekType,
    se.GroupId,
    g.Name AS GroupName,
    se.TeacherId,
    t.FullName AS TeacherName,
    se.RoomId,
    r.Number AS RoomNumber,
    se.SubjectId,
    se.CurriculumItemId,
    se.AssignmentId,
    ci.ItemIndex,
    ci.Name AS SubjectName,
    se.EntryType,
    se.Notes,
    se.IsReplacement,
    CASE WHEN COL_LENGTH('ScheduleEntries', 'GenerationRunId') IS NULL THEN NULL ELSE se.GenerationRunId END AS GenerationRunId
FROM ScheduleEntries se
INNER JOIN Groups g ON g.Id = se.GroupId
INNER JOIN Teachers t ON t.Id = se.TeacherId
INNER JOIN CurriculumItems ci ON ci.Id = se.CurriculumItemId
LEFT JOIN Rooms r ON r.Id = se.RoomId
WHERE se.GroupId = @GroupId
  AND se.AcademicYear = @AcademicYear
  AND se.ScheduleDate >= @StartDate
  AND se.ScheduleDate <= @EndDate
  AND DATEPART(WEEKDAY, se.ScheduleDate) NOT IN (1, 7)
ORDER BY se.ScheduleDate, se.LessonNumber";

                using ( SqlCommand command = new SqlCommand(sql , connection) )
                {
                    command .Parameters .AddWithValue("@GroupId" , groupId);
                    command .Parameters .AddWithValue("@AcademicYear" , academicYear);
                    command .Parameters .AddWithValue("@StartDate" , startDate .Date);
                    command .Parameters .AddWithValue("@EndDate" , endDate .Date);

                    using ( SqlDataReader reader = command .ExecuteReader() )
                    {
                        while ( reader .Read() )
                        {
                            var item = ReadScheduleEntry(reader);
                            if ( !IsExternalPractice(item .SubjectIndex , item .SubjectName) )
                                result .Add(item);
                        }
                    }
                }
            }

            return result;
        }

        public List<PlannerAssignmentItem> GetAssignmentsWithRemaining (int groupId , int semester , string academicYear , DateTime startDate , DateTime endDate)
        {
            var result = new List<PlannerAssignmentItem>();

            if ( !HasScheduleEntriesForGroupPeriod(groupId , academicYear , startDate , endDate) )
                return result;

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string sql = @"
SELECT
    tsa.Id AS AssignmentId,
    tsa.GroupId,
    g.Name AS GroupName,
    tsa.Semester,
    tsa.TeacherId,
    t.FullName AS TeacherName,
    tsa.SubjectId,
    tsa.CurriculumItemId,
    ci.Name AS SubjectName,
    ci.ItemIndex AS SubjectIndex,
    tsa.RoomId AS PriorityRoomId,
    r.Number AS PriorityRoomNumber,
    tsa.Hours,
    CAST(CEILING(CAST(ISNULL(tsa.Hours, 0) AS FLOAT) / 2.0) AS INT) AS RequiredLessons,
    (
        SELECT COUNT(*)
        FROM ScheduleEntries se
        WHERE se.AssignmentId = tsa.Id
          AND se.AcademicYear = @AcademicYear
          AND se.ScheduleDate >= @StartDate
          AND se.ScheduleDate <= @EndDate
    ) AS PlacedLessons
FROM TeacherSubjectAssignments tsa
INNER JOIN Groups g ON g.Id = tsa.GroupId
INNER JOIN Teachers t ON t.Id = tsa.TeacherId
INNER JOIN CurriculumItems ci ON ci.Id = tsa.CurriculumItemId
LEFT JOIN Rooms r ON r.Id = tsa.RoomId
WHERE tsa.GroupId = @GroupId
  AND tsa.Semester = @Semester
ORDER BY ci.Name";

                using ( SqlCommand command = new SqlCommand(sql , connection) )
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
                            int required = Convert .ToInt32(reader["RequiredLessons"]);
                            int placed = Convert .ToInt32(reader["PlacedLessons"]);

                            var item = new PlannerAssignmentItem
                            {
                                AssignmentId = Convert .ToInt32(reader["AssignmentId"]) ,
                                GroupId = Convert .ToInt32(reader["GroupId"]) ,
                                GroupName = reader["GroupName"] .ToString() ,
                                Semester = Convert .ToInt32(reader["Semester"]) ,
                                TeacherId = Convert .ToInt32(reader["TeacherId"]) ,
                                TeacherName = reader["TeacherName"] .ToString() ,
                                SubjectId = reader["SubjectId"] == DBNull .Value ? (int?)null : Convert .ToInt32(reader["SubjectId"]) ,
                                CurriculumItemId = Convert .ToInt32(reader["CurriculumItemId"]) ,
                                SubjectName = reader["SubjectName"] .ToString() ,
                                SubjectIndex = reader["SubjectIndex"] == DBNull .Value ? "" : reader["SubjectIndex"] .ToString() ,
                                PriorityRoomId = reader["PriorityRoomId"] == DBNull .Value ? (int?)null : Convert .ToInt32(reader["PriorityRoomId"]) ,
                                PriorityRoomNumber = reader["PriorityRoomNumber"] == DBNull .Value ? "" : reader["PriorityRoomNumber"] .ToString() ,
                                Hours = reader["Hours"] == DBNull .Value ? 0 : Convert .ToDecimal(reader["Hours"]) ,
                                RequiredLessons = required ,
                                PlacedLessons = placed ,
                                RemainingLessons = Math .Max(0 , required - placed) ,
                                Reason = "Недостаточно свободных слотов или конфликт преподавателя/кабинета"
                            };

                            if ( item .RemainingLessons > 0 && !IsExternalPractice(item .SubjectIndex , item .SubjectName) )
                                result .Add(item);
                        }
                    }
                }
            }

            return result;
        }

        public List<PlannerSlotItem> GetAvailableSlots (PlannerAssignmentItem assignment , string academicYear , DateTime startDate , DateTime endDate)
        {
            var result = new List<PlannerSlotItem>();

            if ( assignment == null )
                return result;

            DateTime date = startDate .Date;
            while ( date <= endDate .Date )
            {
                if ( IsStudyDay(date) )
                {
                    int maxPair = IsCollegePractice(assignment .SubjectIndex , assignment .SubjectName) ? 5 : 4;

                    for ( int pair = 1 ; pair <= maxPair ; pair++ )
                    {
                        if ( IsSlotFreeForGroupAndTeacher(assignment .GroupId , assignment .TeacherId , date , pair , academicYear , null) )
                        {
                            result .Add(new PlannerSlotItem
                            {
                                Date = date ,
                                DayOfWeek = ToRussianDayNumber(date .DayOfWeek) ,
                                DayName = GetDayName(date .DayOfWeek) ,
                                LessonNumber = pair ,
                                WeekType = GetWeekType(date) ,
                                FreeRoomsCount = CountFreeRooms(date , pair , academicYear)
                            });
                        }
                    }
                }

                date = date .AddDays(1);
            }

            return result;
        }

        public List<PlannerRoomItem> GetFreeRooms (DateTime date , int lessonNumber , string academicYear , int? priorityRoomId)
        {
            var allRooms = GetRooms();
            var busyRoomIds = new HashSet<int>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string sql = @"
SELECT DISTINCT RoomId
FROM ScheduleEntries
WHERE ScheduleDate = @Date
  AND LessonNumber = @LessonNumber
  AND AcademicYear = @AcademicYear
  AND RoomId IS NOT NULL";

                using ( SqlCommand command = new SqlCommand(sql , connection) )
                {
                    command .Parameters .AddWithValue("@Date" , date .Date);
                    command .Parameters .AddWithValue("@LessonNumber" , lessonNumber);
                    command .Parameters .AddWithValue("@AcademicYear" , academicYear);

                    using ( SqlDataReader reader = command .ExecuteReader() )
                    {
                        while ( reader .Read() )
                            busyRoomIds .Add(Convert .ToInt32(reader["RoomId"]));
                    }
                }
            }

            foreach ( PlannerRoomItem room in allRooms )
                room .IsPriority = priorityRoomId .HasValue && room .Id == priorityRoomId .Value;

            return allRooms
                .Where(x => !busyRoomIds .Contains(x .Id))
                .OrderByDescending(x => x .IsPriority)
                .ThenBy(x => x .Number)
                .ToList();
        }

        public void PlaceLessonManually (PlannerAssignmentItem assignment , PlannerSlotItem slot , PlannerRoomItem room , string academicYear)
        {
            if ( assignment == null || slot == null || room == null )
                throw new Exception("Не выбраны предмет, слот или кабинет.");

            if ( !IsSlotFreeForGroupAndTeacher(assignment .GroupId , assignment .TeacherId , slot .Date , slot .LessonNumber , academicYear , null) )
                throw new Exception("Слот уже занят группой или преподавателем.");

            if ( !IsRoomFree(room .Id , slot .Date , slot .LessonNumber , academicYear , null) )
                throw new Exception("Кабинет уже занят.");

            InsertScheduleEntry(
                slot .Date ,
                ToRussianDayNumber(slot .Date .DayOfWeek) ,
                slot .LessonNumber ,
                slot .WeekType ,
                assignment .GroupId ,
                assignment .TeacherId ,
                assignment .SubjectId ,
                room .Id ,
                assignment .CurriculumItemId ,
                assignment .AssignmentId ,
                academicYear ,
                assignment .Semester ,
                "Добавлено вручную через планировщик" ,
                true ,
                false);
        }

        public void SaveReplacement (PlannerScheduleEntryItem source , string replacementType , string reason , DateTime newDate , int newPair , int? newTeacherId , int? newRoomId , bool isDistance , string comment , string academicYear)
        {
            if ( source == null )
                throw new Exception("Не выбрана пара для изменения.");

            if ( !IsStudyDay(newDate) )
                throw new Exception("Замены можно оформлять только с понедельника по пятницу.");

            int teacherId = newTeacherId .HasValue ? newTeacherId .Value : source .TeacherId;
            int? roomId = isDistance ? (int?)null : (newRoomId .HasValue ? newRoomId : source .RoomId);

            if ( replacementType != "Отменить пару" )
            {
                if ( !IsSlotFreeForGroupAndTeacher(source .GroupId , teacherId , newDate , newPair , academicYear , source .Id) )
                    throw new Exception("Конфликт: группа или преподаватель уже заняты.");

                if ( !isDistance && roomId .HasValue && !IsRoomFree(roomId .Value , newDate , newPair , academicYear , source .Id) )
                    throw new Exception("Конфликт: кабинет уже занят.");
            }

            string newTeacherName = newTeacherId .HasValue ? GetTeacherName(newTeacherId .Value) : source .TeacherName;
            string newRoomName = roomId .HasValue ? GetRoomNumber(roomId .Value) : null;

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();
                SqlTransaction transaction = connection .BeginTransaction();

                try
                {
                    EnsureScheduleReplacementsTable(connection , transaction);

                    string insert = @"
INSERT INTO ScheduleReplacements
(
    OriginalScheduleEntryId, GroupId, SubjectName,
    OldTeacherName, NewTeacherName, OldRoomName, NewRoomName,
    ReplacementDate, PairNumber, ReplacementType, Reason, Comment, CreatedAt
)
VALUES
(
    @OriginalScheduleEntryId, @GroupId, @SubjectName,
    @OldTeacherName, @NewTeacherName, @OldRoomName, @NewRoomName,
    @ReplacementDate, @PairNumber, @ReplacementType, @Reason, @Comment, GETDATE()
)";

                    using ( SqlCommand command = new SqlCommand(insert , connection , transaction) )
                    {
                        command .Parameters .AddWithValue("@OriginalScheduleEntryId" , source .Id);
                        command .Parameters .AddWithValue("@GroupId" , source .GroupId);
                        command .Parameters .AddWithValue("@SubjectName" , source .SubjectName ?? "");
                        command .Parameters .AddWithValue("@OldTeacherName" , (object)source .TeacherName ?? DBNull .Value);
                        command .Parameters .AddWithValue("@NewTeacherName" , (object)newTeacherName ?? DBNull .Value);
                        command .Parameters .AddWithValue("@OldRoomName" , (object)source .RoomNumber ?? DBNull .Value);
                        command .Parameters .AddWithValue("@NewRoomName" , (object)newRoomName ?? DBNull .Value);
                        command .Parameters .AddWithValue("@ReplacementDate" , newDate .Date);
                        command .Parameters .AddWithValue("@PairNumber" , newPair);
                        command .Parameters .AddWithValue("@ReplacementType" , replacementType ?? "Изменить пару");
                        command .Parameters .AddWithValue("@Reason" , reason ?? "Другое");
                        command .Parameters .AddWithValue("@Comment" , string .IsNullOrWhiteSpace(comment) ? (object)DBNull .Value : comment);
                        command .ExecuteNonQuery();
                    }

                    if ( replacementType == "Отменить пару" )
                    {
                        using ( SqlCommand command = new SqlCommand("DELETE FROM ScheduleEntries WHERE Id = @Id" , connection , transaction) )
                        {
                            command .Parameters .AddWithValue("@Id" , source .Id);
                            command .ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        string update = @"
UPDATE ScheduleEntries
SET ScheduleDate = @Date,
    DayOfWeek = @DayOfWeek,
    LessonNumber = @LessonNumber,
    WeekType = @WeekType,
    TeacherId = @TeacherId,
    RoomId = @RoomId,
    EntryType = @EntryType,
    IsReplacement = 1,
    Notes = @Notes
WHERE Id = @Id";

                        using ( SqlCommand command = new SqlCommand(update , connection , transaction) )
                        {
                            command .Parameters .AddWithValue("@Date" , newDate .Date);
                            command .Parameters .AddWithValue("@DayOfWeek" , ToRussianDayNumber(newDate .DayOfWeek));
                            command .Parameters .AddWithValue("@LessonNumber" , newPair);
                            command .Parameters .AddWithValue("@WeekType" , GetWeekType(newDate));
                            command .Parameters .AddWithValue("@TeacherId" , teacherId);
                            command .Parameters .AddWithValue("@RoomId" , roomId .HasValue ? (object)roomId .Value : DBNull .Value);
                            command .Parameters .AddWithValue("@EntryType" , isDistance ? "Дистанционно" : "Занятие");
                            command .Parameters .AddWithValue("@Notes" , string .IsNullOrWhiteSpace(comment) ? "Изменено через модуль замен" : comment);
                            command .Parameters .AddWithValue("@Id" , source .Id);
                            command .ExecuteNonQuery();
                        }
                    }

                    transaction .Commit();
                }
                catch
                {
                    transaction .Rollback();
                    throw;
                }
            }
        }

        public List<PlannerReplacementItem> GetReplacements (DateTime startDate , DateTime endDate , int? groupId)
        {
            var result = new List<PlannerReplacementItem>();

            if ( !TableExists("ScheduleReplacements") )
                return result;

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string sql = @"
SELECT sr.*, g.Name AS GroupName
FROM ScheduleReplacements sr
LEFT JOIN Groups g ON g.Id = sr.GroupId
WHERE sr.ReplacementDate >= @StartDate
  AND sr.ReplacementDate <= @EndDate
  AND (@GroupId IS NULL OR sr.GroupId = @GroupId)
ORDER BY sr.ReplacementDate, g.Name, sr.PairNumber";

                using ( SqlCommand command = new SqlCommand(sql , connection) )
                {
                    command .Parameters .AddWithValue("@StartDate" , startDate .Date);
                    command .Parameters .AddWithValue("@EndDate" , endDate .Date);
                    command .Parameters .AddWithValue("@GroupId" , groupId .HasValue ? (object)groupId .Value : DBNull .Value);

                    using ( SqlDataReader reader = command .ExecuteReader() )
                    {
                        while ( reader .Read() )
                        {
                            string type = reader["ReplacementType"] == DBNull .Value ? "" : reader["ReplacementType"] .ToString();

                            result .Add(new PlannerReplacementItem
                            {
                                Id = Convert .ToInt32(reader["Id"]) ,
                                OriginalScheduleEntryId = reader["OriginalScheduleEntryId"] == DBNull .Value ? (int?)null : Convert .ToInt32(reader["OriginalScheduleEntryId"]) ,
                                GroupId = Convert .ToInt32(reader["GroupId"]) ,
                                GroupName = reader["GroupName"] == DBNull .Value ? "" : reader["GroupName"] .ToString() ,
                                SubjectName = reader["SubjectName"] == DBNull .Value ? "" : reader["SubjectName"] .ToString() ,
                                OldTeacherName = reader["OldTeacherName"] == DBNull .Value ? "" : reader["OldTeacherName"] .ToString() ,
                                NewTeacherName = reader["NewTeacherName"] == DBNull .Value ? "" : reader["NewTeacherName"] .ToString() ,
                                OldRoomName = reader["OldRoomName"] == DBNull .Value ? "" : reader["OldRoomName"] .ToString() ,
                                NewRoomName = reader["NewRoomName"] == DBNull .Value ? "" : reader["NewRoomName"] .ToString() ,
                                ReplacementDate = Convert .ToDateTime(reader["ReplacementDate"]) ,
                                PairNumber = Convert .ToInt32(reader["PairNumber"]) ,
                                ReplacementType = type ,
                                Reason = reader["Reason"] == DBNull .Value ? "" : reader["Reason"] .ToString() ,
                                Comment = reader["Comment"] == DBNull .Value ? "" : reader["Comment"] .ToString() ,
                                IsDistance = type == "Дистанционно" ,
                                IsCancelled = type == "Отменить пару"
                            });
                        }
                    }
                }
            }

            return result;
        }

        private PlannerScheduleEntryItem ReadScheduleEntry (SqlDataReader reader)
        {
            string entryType = reader["EntryType"] == DBNull .Value ? "" : reader["EntryType"] .ToString();
            DateTime date = Convert .ToDateTime(reader["ScheduleDate"]);

            return new PlannerScheduleEntryItem
            {
                Id = Convert .ToInt32(reader["Id"]) ,
                GenerationRunId = reader["GenerationRunId"] == DBNull .Value ? 0 : Convert .ToInt32(reader["GenerationRunId"]) ,
                ScheduleDate = date ,
                DayOfWeek = Convert .ToInt32(reader["DayOfWeek"]) ,
                DayName = GetDayName(date .DayOfWeek) ,
                LessonNumber = Convert .ToInt32(reader["LessonNumber"]) ,
                WeekType = reader["WeekType"] == DBNull .Value ? "" : reader["WeekType"] .ToString() ,
                GroupId = Convert .ToInt32(reader["GroupId"]) ,
                GroupName = reader["GroupName"] .ToString() ,
                TeacherId = Convert .ToInt32(reader["TeacherId"]) ,
                TeacherName = reader["TeacherName"] .ToString() ,
                RoomId = reader["RoomId"] == DBNull .Value ? (int?)null : Convert .ToInt32(reader["RoomId"]) ,
                RoomNumber = reader["RoomNumber"] == DBNull .Value ? "" : reader["RoomNumber"] .ToString() ,
                SubjectId = reader["SubjectId"] == DBNull .Value ? (int?)null : Convert .ToInt32(reader["SubjectId"]) ,
                CurriculumItemId = Convert .ToInt32(reader["CurriculumItemId"]) ,
                AssignmentId = reader["AssignmentId"] == DBNull .Value ? 0 : Convert .ToInt32(reader["AssignmentId"]) ,
                SubjectIndex = reader["ItemIndex"] == DBNull .Value ? "" : reader["ItemIndex"] .ToString() ,
                SubjectName = reader["SubjectName"] .ToString() ,
                EntryType = entryType ,
                Notes = reader["Notes"] == DBNull .Value ? "" : reader["Notes"] .ToString() ,
                IsReplacement = reader["IsReplacement"] != DBNull .Value && Convert .ToBoolean(reader["IsReplacement"]) ,
                IsDistance = entryType == "Дистанционно"
            };
        }

        private int InsertScheduleEntry (DateTime date , int dayOfWeek , int lessonNumber , string weekType , int groupId , int teacherId , int? subjectId , int? roomId , int curriculumItemId , int assignmentId , string academicYear , int semester , string notes , bool isReplacement , bool isGenerated)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string sql = @"
INSERT INTO ScheduleEntries
(ScheduleDate, DayOfWeek, LessonNumber, WeekType, GroupId, TeacherId, SubjectId, RoomId, EntryType, IsReplacement, IsGenerated, Notes, AcademicYear, Semester, CurriculumItemId, AssignmentId, CreatedAt)
OUTPUT INSERTED.Id
VALUES
(@ScheduleDate, @DayOfWeek, @LessonNumber, @WeekType, @GroupId, @TeacherId, @SubjectId, @RoomId, @EntryType, @IsReplacement, @IsGenerated, @Notes, @AcademicYear, @Semester, @CurriculumItemId, @AssignmentId, GETDATE())";

                using ( SqlCommand command = new SqlCommand(sql , connection) )
                {
                    command .Parameters .AddWithValue("@ScheduleDate" , date .Date);
                    command .Parameters .AddWithValue("@DayOfWeek" , dayOfWeek);
                    command .Parameters .AddWithValue("@LessonNumber" , lessonNumber);
                    command .Parameters .AddWithValue("@WeekType" , weekType ?? "");
                    command .Parameters .AddWithValue("@GroupId" , groupId);
                    command .Parameters .AddWithValue("@TeacherId" , teacherId);
                    command .Parameters .AddWithValue("@SubjectId" , subjectId .HasValue ? (object)subjectId .Value : DBNull .Value);
                    command .Parameters .AddWithValue("@RoomId" , roomId .HasValue ? (object)roomId .Value : DBNull .Value);
                    command .Parameters .AddWithValue("@EntryType" , "Занятие");
                    command .Parameters .AddWithValue("@IsReplacement" , isReplacement);
                    command .Parameters .AddWithValue("@IsGenerated" , isGenerated);
                    command .Parameters .AddWithValue("@Notes" , notes ?? "");
                    command .Parameters .AddWithValue("@AcademicYear" , academicYear);
                    command .Parameters .AddWithValue("@Semester" , semester);
                    command .Parameters .AddWithValue("@CurriculumItemId" , curriculumItemId);
                    command .Parameters .AddWithValue("@AssignmentId" , assignmentId);

                    return Convert .ToInt32(command .ExecuteScalar());
                }
            }
        }

        private bool IsSlotFreeForGroupAndTeacher (int groupId , int teacherId , DateTime date , int lessonNumber , string academicYear , int? excludeEntryId)
        {
            string sql = @"
SELECT COUNT(*)
FROM ScheduleEntries
WHERE ScheduleDate = @Date
  AND LessonNumber = @LessonNumber
  AND AcademicYear = @AcademicYear
  AND (GroupId = @GroupId OR TeacherId = @TeacherId)
  AND (@ExcludeId IS NULL OR Id <> @ExcludeId)";

            int count = ExecuteCount(sql ,
                new SqlParameter("@Date" , date .Date) ,
                new SqlParameter("@LessonNumber" , lessonNumber) ,
                new SqlParameter("@AcademicYear" , academicYear) ,
                new SqlParameter("@GroupId" , groupId) ,
                new SqlParameter("@TeacherId" , teacherId) ,
                new SqlParameter("@ExcludeId" , excludeEntryId .HasValue ? (object)excludeEntryId .Value : DBNull .Value));

            return count == 0;
        }

        private bool IsRoomFree (int roomId , DateTime date , int lessonNumber , string academicYear , int? excludeEntryId)
        {
            string sql = @"
SELECT COUNT(*)
FROM ScheduleEntries
WHERE ScheduleDate = @Date
  AND LessonNumber = @LessonNumber
  AND AcademicYear = @AcademicYear
  AND RoomId = @RoomId
  AND (@ExcludeId IS NULL OR Id <> @ExcludeId)";

            int count = ExecuteCount(sql ,
                new SqlParameter("@Date" , date .Date) ,
                new SqlParameter("@LessonNumber" , lessonNumber) ,
                new SqlParameter("@AcademicYear" , academicYear) ,
                new SqlParameter("@RoomId" , roomId) ,
                new SqlParameter("@ExcludeId" , excludeEntryId .HasValue ? (object)excludeEntryId .Value : DBNull .Value));

            return count == 0;
        }

        private int CountFreeRooms (DateTime date , int lessonNumber , string academicYear)
        {
            return GetFreeRooms(date , lessonNumber , academicYear , null) .Count;
        }

        private bool IsStudyDay (DateTime date)
        {
            return date .DayOfWeek >= DayOfWeek .Monday && date .DayOfWeek <= DayOfWeek .Friday;
        }

        private bool IsExternalPractice (string index , string name)
        {
            string value = ((index ?? "") + " " + (name ?? "")) .Trim() .ToUpper();
            return value .StartsWith("ПП") || value .StartsWith("ПДП") || value .Contains("ПРОИЗВОДСТВЕННАЯ ПРАКТИКА") || value .Contains("ПРЕДДИПЛОМНАЯ ПРАКТИКА");
        }

        private bool IsCollegePractice (string index , string name)
        {
            string value = ((index ?? "") + " " + (name ?? "")) .Trim() .ToUpper();
            return value .StartsWith("УП") || value .Contains("УЧЕБНАЯ ПРАКТИКА");
        }

        private int ToRussianDayNumber (DayOfWeek day)
        {
            if ( day == DayOfWeek .Monday ) return 1;
            if ( day == DayOfWeek .Tuesday ) return 2;
            if ( day == DayOfWeek .Wednesday ) return 3;
            if ( day == DayOfWeek .Thursday ) return 4;
            if ( day == DayOfWeek .Friday ) return 5;
            return 0;
        }

        private string GetDayName (DayOfWeek day)
        {
            if ( day == DayOfWeek .Monday ) return "Понедельник";
            if ( day == DayOfWeek .Tuesday ) return "Вторник";
            if ( day == DayOfWeek .Wednesday ) return "Среда";
            if ( day == DayOfWeek .Thursday ) return "Четверг";
            if ( day == DayOfWeek .Friday ) return "Пятница";
            return "";
        }

        private string GetDayShort (DayOfWeek day)
        {
            if ( day == DayOfWeek .Monday ) return "ПН";
            if ( day == DayOfWeek .Tuesday ) return "ВТ";
            if ( day == DayOfWeek .Wednesday ) return "СР";
            if ( day == DayOfWeek .Thursday ) return "ЧТ";
            if ( day == DayOfWeek .Friday ) return "ПТ";
            return "";
        }

        public string GetWeekType (DateTime date)
        {
            int week = System .Globalization .CultureInfo .CurrentCulture .Calendar .GetWeekOfYear(date , System .Globalization .CalendarWeekRule .FirstFourDayWeek , DayOfWeek .Monday);
            return week % 2 == 0 ? "Четная" : "Нечетная";
        }

        public PlannerMonthDayItem CreateMonthDay (DateTime date , IEnumerable<PlannerScheduleEntryItem> entries)
        {
            var day = new PlannerMonthDayItem
            {
                Date = date .Date ,
                DayShort = GetDayShort(date .DayOfWeek) ,
                DateText = date .ToString("dd.MM")
            };

            foreach ( PlannerScheduleEntryItem entry in entries .OrderBy(x => x .LessonNumber) )
                day .Lessons .Add(entry);

            return day;
        }

        private int ExecuteCount (string sql , params SqlParameter[] parameters)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                using ( SqlCommand command = new SqlCommand(sql , connection) )
                {
                    command .Parameters .AddRange(parameters);
                    return Convert .ToInt32(command .ExecuteScalar());
                }
            }
        }

        private object ExecuteScalar (string sql , params SqlParameter[] parameters)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                using ( SqlCommand command = new SqlCommand(sql , connection) )
                {
                    command .Parameters .AddRange(parameters);
                    return command .ExecuteScalar();
                }
            }
        }

        private string GetTeacherName (int id)
        {
            object value = ExecuteScalar("SELECT FullName FROM Teachers WHERE Id = @Id" , new SqlParameter("@Id" , id));
            return value == null || value == DBNull .Value ? "" : value .ToString();
        }

        private string GetRoomNumber (int id)
        {
            object value = ExecuteScalar("SELECT Number FROM Rooms WHERE Id = @Id" , new SqlParameter("@Id" , id));
            return value == null || value == DBNull .Value ? "" : value .ToString();
        }

        private bool TableExists (string tableName)
        {
            string sql = @"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = @TableName";
            int count = ExecuteCount(sql , new SqlParameter("@TableName" , tableName));
            return count > 0;
        }

        private void EnsureScheduleReplacementsTable (SqlConnection connection , SqlTransaction transaction)
        {
            string sql = @"
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'ScheduleReplacements')
BEGIN
    CREATE TABLE ScheduleReplacements
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        OriginalScheduleEntryId INT NULL,
        GroupId INT NOT NULL,
        SubjectName NVARCHAR(300) NULL,
        OldTeacherName NVARCHAR(200) NULL,
        NewTeacherName NVARCHAR(200) NULL,
        OldRoomName NVARCHAR(100) NULL,
        NewRoomName NVARCHAR(100) NULL,
        ReplacementDate DATE NOT NULL,
        PairNumber INT NOT NULL,
        ReplacementType NVARCHAR(100) NOT NULL,
        Reason NVARCHAR(100) NOT NULL,
        Comment NVARCHAR(500) NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
    )
END";

            using ( SqlCommand command = new SqlCommand(sql , connection , transaction) )
                command .ExecuteNonQuery();
        }
    }
}
