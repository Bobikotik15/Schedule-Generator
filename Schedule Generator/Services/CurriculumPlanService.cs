using Schedule_Generator .Data .Db;
using Schedule_Generator .Models;
using System .Collections .Generic;
using System .Data .SqlClient;

namespace Schedule_Generator .Services
{
    public class CurriculumPlanService
    {
        public List<CurriculumPlanInfo> GetAll ( )
        {
            var plans = new List<CurriculumPlanInfo>();

            using ( var connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
                    SELECT 
                        cp.Id,
                        cp.GroupId,
                        g.Name AS GroupName,
                        cp.PlanName,
                        cp.AcademicYear,
                        cp.SourceFileName,
                        CONVERT(NVARCHAR(20), cp.ImportedAt, 104) + ' ' + 
                        CONVERT(NVARCHAR(8), cp.ImportedAt, 108) AS ImportedAt
                    FROM CurriculumPlans cp
                    JOIN Groups g ON g.Id = cp.GroupId
                    ORDER BY cp.ImportedAt DESC";

                using ( var command = new SqlCommand(query , connection) )
                using ( var reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        plans .Add(new CurriculumPlanInfo
                        {
                            Id = (int)reader["Id"] ,
                            GroupId = (int)reader["GroupId"] ,
                            GroupName = reader["GroupName"] .ToString() ,
                            PlanName = reader["PlanName"] .ToString() ,
                            AcademicYear = reader["AcademicYear"] .ToString() ,
                            SourceFileName = reader["SourceFileName"] .ToString() ,
                            ImportedAt = reader["ImportedAt"] .ToString()
                        });
                    }
                }
            }

            return plans;
        }

        public void Delete (int planId)
        {
            using ( var connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = "DELETE FROM CurriculumPlans WHERE Id = @Id";

                using ( var command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@Id" , planId);
                    command .ExecuteNonQuery();
                }
            }
        }
    }
}