using Schedule_Generator .Data .Db;
using Schedule_Generator .Models;
using System;
using System .Collections .Generic;
using System .Data .SqlClient;

namespace Schedule_Generator .Services
{
    public class GroupService
    {
        public List<Group> GetAll ( )
        {
            var groups = new List<Group>();

            using ( var connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
                    SELECT 
                        g.ExternalScheduleNumber,
                        g.Id,
                        g.Name,
                        CASE 
                            WHEN cp.Id IS NULL THEN N'Не загружен'
                            ELSE N'Загружен'
                        END AS CurriculumPlanStatus
                    FROM Groups g
                    LEFT JOIN CurriculumPlans cp ON cp.GroupId = g.Id
                    ORDER BY g.Name";

                using ( var command = new SqlCommand(query , connection) )
                using ( var reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        string groupName = reader["Name"] .ToString();

                        groups .Add(new Group
                        {
                            Id = Convert .ToInt32(reader["Id"]) ,
                            Name = groupName ,
                            Course = GetCourse(groupName) ,
                            Status = "Обучается" ,
                            CurriculumPlanStatus = reader["CurriculumPlanStatus"] .ToString() ,
                            ExternalScheduleNumber = reader["ExternalScheduleNumber"] == DBNull .Value
                                ? (int?)null
                                : Convert .ToInt32(reader["ExternalScheduleNumber"])
                        });
                    }
                }
            }

            return groups;
        }

        private string GetCourse (string groupName)
        {
            if ( string .IsNullOrWhiteSpace(groupName) )
                return "";

            for ( int i = 0 ; i < groupName .Length - 1 ; i++ )
            {
                if ( char .IsDigit(groupName[i]) && char .IsDigit(groupName[i + 1]) )
                {
                    int startYear = 2000 + int .Parse(groupName .Substring(i , 2));
                    int currentAcademicStartYear = 2026;

                    int course = currentAcademicStartYear - startYear;

                    if ( course < 1 )
                        course = 1;

                    return course + " курс";
                }
            }

            return "";
        }

        public bool ExistsByName (string groupName , int? excludeId = null)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = "SELECT COUNT(*) FROM Groups WHERE Name = @Name";

                if ( excludeId .HasValue )
                    query += " AND Id <> @Id";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@Name" , groupName);

                    if ( excludeId .HasValue )
                        command .Parameters .AddWithValue("@Id" , excludeId .Value);

                    int count = (int)command .ExecuteScalar();
                    return count > 0;
                }
            }
        }

        public void Add (Group group)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
                    INSERT INTO Groups (Name, Course, ExternalScheduleNumber)
                    VALUES (@Name, @Course, @ExternalScheduleNumber)";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@Name" , group .Name);
                    command .Parameters .AddWithValue("@Course" ,
                        string .IsNullOrWhiteSpace(group .Course) ? (object)DBNull .Value : group .Course);
                    command .Parameters .AddWithValue("@ExternalScheduleNumber" ,
                        group .ExternalScheduleNumber .HasValue ? (object)group .ExternalScheduleNumber .Value : DBNull .Value);

                    command .ExecuteNonQuery();
                }
            }
        }

        public void Update (Group group)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
                    UPDATE Groups
                    SET Name = @Name,
                        Course = @Course,
                        ExternalScheduleNumber = @ExternalScheduleNumber
                    WHERE Id = @Id";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@Id" , group .Id);
                    command .Parameters .AddWithValue("@Name" , group .Name);
                    command .Parameters .AddWithValue("@Course" ,
                        string .IsNullOrWhiteSpace(group .Course) ? (object)DBNull .Value : group .Course);
                    command .Parameters .AddWithValue("@ExternalScheduleNumber" ,
                        group .ExternalScheduleNumber .HasValue ? (object)group .ExternalScheduleNumber .Value : DBNull .Value);

                    command .ExecuteNonQuery();
                }
            }
        }

        public void Delete (int groupId)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string checkQuery = "SELECT COUNT(*) FROM TeacherWorkloads WHERE GroupId = @GroupId";

                using ( SqlCommand checkCommand = new SqlCommand(checkQuery , connection) )
                {
                    checkCommand .Parameters .AddWithValue("@GroupId" , groupId);
                    int count = (int)checkCommand .ExecuteScalar();

                    if ( count > 0 )
                        throw new Exception("Нельзя удалить группу, так как у неё есть связанные записи нагрузки.");
                }

                string deleteQuery = "DELETE FROM Groups WHERE Id = @Id";

                using ( SqlCommand deleteCommand = new SqlCommand(deleteQuery , connection) )
                {
                    deleteCommand .Parameters .AddWithValue("@Id" , groupId);
                    deleteCommand .ExecuteNonQuery();
                }
            }
        }
    }
}