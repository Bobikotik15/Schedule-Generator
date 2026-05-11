using Schedule_Generator .Data .Db;
using Schedule_Generator .Import .Parsers;
using Schedule_Generator .Models;
using System;
using System .Collections .Generic;
using System .Data .SqlClient;
using System .IO;
using System .Text .RegularExpressions;

namespace Schedule_Generator .Services
{
    public class AcademicCalendarImportService
    {
        public void Import (string filePath)
        {
            var parser = new AcademicCalendarParser();
            var items = parser .Parse(filePath);

            if ( items == null || items .Count == 0 )
                throw new Exception("В файле не найден график учебного процесса.");

            string academicYear = GetAcademicYearFromFileName(filePath);
            string sourceFileName = Path .GetFileName(filePath);

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                SqlTransaction transaction = connection .BeginTransaction();

                try
                {
                    int calendarId = CreateAcademicCalendar(
                        connection ,
                        transaction ,
                        academicYear ,
                        sourceFileName);

                    foreach ( var item in items )
                    {
                        int groupId = GetOrCreateGroup(
                            connection ,
                            transaction ,
                            item .GroupName);

                        InsertPeriod(
                            connection ,
                            transaction ,
                            calendarId ,
                            groupId ,
                            item .StartWeek ,
                            item .EndWeek ,
                            item .StartDate ,
                            item .EndDate ,
                            item .PeriodType ,
                            item .RawValue ,
                            item .Comment);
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

        public List<AcademicCalendarDisplayItem> GetCalendars ( )
        {
            var result = new List<AcademicCalendarDisplayItem>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT 
    ac.Id,
    ac.AcademicYear,
    ac.SourceFileName,
    ac.ImportedAt,
    COUNT(acp.Id) AS PeriodsCount,
    COUNT(DISTINCT acp.GroupId) AS GroupsCount
FROM AcademicCalendars ac
LEFT JOIN AcademicCalendarPeriods acp ON acp.AcademicCalendarId = ac.Id
GROUP BY ac.Id, ac.AcademicYear, ac.SourceFileName, ac.ImportedAt
ORDER BY ac.ImportedAt DESC";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                using ( SqlDataReader reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        result .Add(new AcademicCalendarDisplayItem
                        {
                            Id = Convert .ToInt32(reader["Id"]) ,
                            AcademicYear = reader["AcademicYear"] .ToString() ,
                            SourceFileName = reader["SourceFileName"] .ToString() ,
                            ImportedAt = Convert .ToDateTime(reader["ImportedAt"]) ,
                            PeriodsCount = Convert .ToInt32(reader["PeriodsCount"]) ,
                            GroupsCount = Convert .ToInt32(reader["GroupsCount"])
                        });
                    }
                }
            }

            return result;
        }

        public List<AcademicCalendarPeriodDisplayItem> GetPeriods (int calendarId)
        {
            var result = new List<AcademicCalendarPeriodDisplayItem>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT
    acp.Id,
    g.Name AS GroupName,
    acp.StartWeek,
    acp.EndWeek,
    acp.StartDate,
    acp.EndDate,
    acp.PeriodType,
    acp.RawValue,
    acp.Comment
FROM AcademicCalendarPeriods acp
INNER JOIN Groups g ON g.Id = acp.GroupId
WHERE acp.AcademicCalendarId = @CalendarId
ORDER BY g.Name, acp.StartWeek";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@CalendarId" , calendarId);

                    using ( SqlDataReader reader = command .ExecuteReader() )
                    {
                        while ( reader .Read() )
                        {
                            result .Add(new AcademicCalendarPeriodDisplayItem
                            {
                                Id = Convert .ToInt32(reader["Id"]) ,
                                GroupName = reader["GroupName"] .ToString() ,
                                StartWeek = Convert .ToInt32(reader["StartWeek"]) ,
                                EndWeek = Convert .ToInt32(reader["EndWeek"]) ,
                                StartDate = Convert .ToDateTime(reader["StartDate"]) ,
                                EndDate = Convert .ToDateTime(reader["EndDate"]) ,
                                PeriodType = reader["PeriodType"] .ToString() ,
                                RawValue = reader["RawValue"] == DBNull .Value ? "" : reader["RawValue"] .ToString() ,
                                Comment = reader["Comment"] == DBNull .Value ? "" : reader["Comment"] .ToString()
                            });
                        }
                    }
                }
            }

            return result;
        }

        public void DeleteCalendar (int calendarId)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
DELETE FROM AcademicCalendars
WHERE Id = @Id";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@Id" , calendarId);
                    command .ExecuteNonQuery();
                }
            }
        }

        private int CreateAcademicCalendar (
            SqlConnection connection ,
            SqlTransaction transaction ,
            string academicYear ,
            string sourceFileName)
        {
            string query = @"
INSERT INTO AcademicCalendars
(
    AcademicYear,
    SourceFileName,
    ImportedAt
)
OUTPUT INSERTED.Id
VALUES
(
    @AcademicYear,
    @SourceFileName,
    GETDATE()
)";

            using ( SqlCommand command = new SqlCommand(query , connection , transaction) )
            {
                command .Parameters .AddWithValue("@AcademicYear" , academicYear);
                command .Parameters .AddWithValue("@SourceFileName" , sourceFileName);

                return Convert .ToInt32(command .ExecuteScalar());
            }
        }

        private int GetOrCreateGroup (
            SqlConnection connection ,
            SqlTransaction transaction ,
            string groupName)
        {
            string normalizedGroupName = NormalizeGroupName(groupName);

            string selectQuery = @"
SELECT TOP 1 Id
FROM Groups
WHERE Name = @Name";

            using ( SqlCommand command = new SqlCommand(selectQuery , connection , transaction) )
            {
                command .Parameters .AddWithValue("@Name" , normalizedGroupName);

                object result = command .ExecuteScalar();

                if ( result != null && result != DBNull .Value )
                    return Convert .ToInt32(result);
            }

            string insertQuery = @"
INSERT INTO Groups
(
    Name,
    Course,
    StudentCount,
    IsExtramural
)
OUTPUT INSERTED.Id
VALUES
(
    @Name,
    @Course,
    0,
    0
)";

            using ( SqlCommand command = new SqlCommand(insertQuery , connection , transaction) )
            {
                command .Parameters .AddWithValue("@Name" , normalizedGroupName);
                command .Parameters .AddWithValue("@Course" , DetectCourse(normalizedGroupName));

                return Convert .ToInt32(command .ExecuteScalar());
            }
        }

        private void InsertPeriod (
            SqlConnection connection ,
            SqlTransaction transaction ,
            int calendarId ,
            int groupId ,
            int startWeek ,
            int endWeek ,
            DateTime startDate ,
            DateTime endDate ,
            string periodType ,
            string rawValue ,
            string comment)
        {
            string query = @"
INSERT INTO AcademicCalendarPeriods
(
    AcademicCalendarId,
    GroupId,
    StartWeek,
    EndWeek,
    StartDate,
    EndDate,
    PeriodType,
    RawValue,
    Comment
)
VALUES
(
    @AcademicCalendarId,
    @GroupId,
    @StartWeek,
    @EndWeek,
    @StartDate,
    @EndDate,
    @PeriodType,
    @RawValue,
    @Comment
)";

            using ( SqlCommand command = new SqlCommand(query , connection , transaction) )
            {
                command .Parameters .AddWithValue("@AcademicCalendarId" , calendarId);
                command .Parameters .AddWithValue("@GroupId" , groupId);
                command .Parameters .AddWithValue("@StartWeek" , startWeek);
                command .Parameters .AddWithValue("@EndWeek" , endWeek);
                command .Parameters .AddWithValue("@StartDate" , startDate);
                command .Parameters .AddWithValue("@EndDate" , endDate);
                command .Parameters .AddWithValue("@PeriodType" , string .IsNullOrWhiteSpace(periodType) ? "Другое" : periodType);

                command .Parameters .AddWithValue("@RawValue" ,
                    string .IsNullOrWhiteSpace(rawValue) ? (object)DBNull .Value : rawValue);

                command .Parameters .AddWithValue("@Comment" ,
                    string .IsNullOrWhiteSpace(comment) ? (object)DBNull .Value : comment);

                command .ExecuteNonQuery();
            }
        }

        private string GetAcademicYearFromFileName (string filePath)
        {
            string fileName = Path .GetFileNameWithoutExtension(filePath);

            Match match = Regex .Match(fileName , @"(20\d{2})\s*[-–—]\s*(20\d{2})");

            if ( match .Success )
                return match .Groups[1] .Value + "-" + match .Groups[2] .Value;

            Match oneYearMatch = Regex .Match(fileName , @"(20\d{2})");

            if ( oneYearMatch .Success )
            {
                int startYear = Convert .ToInt32(oneYearMatch .Groups[1] .Value);
                return startYear + "-" + (startYear + 1);
            }

            return DateTime .Now .Year + "-" + (DateTime .Now .Year + 1);
        }

        private string NormalizeGroupName (string value)
        {
            if ( string .IsNullOrWhiteSpace(value) )
                return "";

            string result = value .Trim() .ToUpper();

            result = result .Replace(" " , "");
            result = result .Replace("–" , "-");
            result = result .Replace("—" , "-");

            return result;
        }

        private int DetectCourse (string groupName)
        {
            if ( string .IsNullOrWhiteSpace(groupName) )
                return 1;

            Match match = Regex .Match(groupName , @"(\d{2})");

            if ( !match .Success )
                return 1;

            int startYearShort = Convert .ToInt32(match .Groups[1] .Value);
            int startYear = 2000 + startYearShort;

            int currentAcademicYear = DateTime .Now .Month >= 9
                ? DateTime .Now .Year
                : DateTime .Now .Year - 1;

            int course = currentAcademicYear - startYear + 1;

            if ( course < 1 )
                course = 1;

            if ( course > 5 )
                course = 5;

            return course;
        }
    }
}