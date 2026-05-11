using Schedule_Generator .Data .Db;
using Schedule_Generator .Models;
using System;
using System .Collections .Generic;
using System .Data .SqlClient;

namespace Schedule_Generator .Services
{
    public class TeacherWorkloadService
    {
        public List<TeacherWorkloadInfo> GetAll ( )
        {
            var result = new List<TeacherWorkloadInfo>();

            using ( var connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
                    SELECT 
                        tw.Id,
                        g.Name AS GroupName,
                        tw.TeacherName,
                        tw.SubjectFullName,
                        tw.TotalHours,
                        tw.Semester1Hours,
                        tw.Semester2Hours
                    FROM TeacherWorkloads tw
                    JOIN Groups g ON g.Id = tw.GroupId
                    ORDER BY g.Name, tw.TeacherName, tw.SubjectFullName";

                using ( var command = new SqlCommand(query , connection) )
                using ( var reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        result .Add(new TeacherWorkloadInfo
                        {
                            Id = Convert .ToInt32(reader["Id"]) ,
                            GroupName = reader["GroupName"] .ToString() ,
                            TeacherName = reader["TeacherName"] .ToString() ,
                            SubjectFullName = reader["SubjectFullName"] .ToString() ,
                            TotalHours = Convert .ToDecimal(reader["TotalHours"]) ,
                            Semester1Hours = Convert .ToDecimal(reader["Semester1Hours"]) ,
                            Semester2Hours = Convert .ToDecimal(reader["Semester2Hours"])
                        });
                    }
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
FROM CurriculumPlans cp
INNER JOIN CurriculumItems ci ON ci.CurriculumPlanId = cp.Id
INNER JOIN CurriculumItemSemesters cis ON cis.CurriculumItemId = ci.Id
WHERE cp.GroupId = @GroupId
ORDER BY cis.Semester";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@GroupId" , groupId);

                    using ( SqlDataReader reader = command .ExecuteReader() )
                    {
                        while ( reader .Read() )
                        {
                            result .Add(Convert .ToInt32(reader["Semester"]));
                        }
                    }
                }
            }

            return result;
        }
        public void Delete (int id)
        {
            using ( var connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = "DELETE FROM TeacherWorkloads WHERE Id = @Id";

                using ( var command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@Id" , id);
                    command .ExecuteNonQuery();
                }
            }
        }

        public void DeleteAll ( )
        {
            using ( var connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = "DELETE FROM TeacherWorkloads";

                using ( var command = new SqlCommand(query , connection) )
                {
                    command .ExecuteNonQuery();
                }
            }
        }
    }
}