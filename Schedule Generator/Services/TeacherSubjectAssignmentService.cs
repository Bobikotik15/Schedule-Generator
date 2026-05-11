using Schedule_Generator .Data .Db;
using Schedule_Generator .Models;
using System;
using System .Collections .Generic;
using System .Data .SqlClient;

namespace Schedule_Generator .Services
{
    public class TeacherSubjectAssignmentService
    {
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

        public List<WorkloadSubjectItem> GetWorkloadSubjects (int groupId , int semester)
        {
            var result = new List<WorkloadSubjectItem>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT
    g.Id AS GroupId,
    g.Name AS GroupName,

    ci.Id AS CurriculumItemId,
    ci.ItemIndex,
    ci.Name AS SubjectName,

    cis.Semester,
    cis.TotalHours,
    cis.TeacherHours,
    cis.ConsultationHours,
    cis.AttestationHours,

    ISNULL(assigned.AssignedHours, 0) AS AssignedHours
FROM CurriculumPlans cp
INNER JOIN Groups g ON g.Id = cp.GroupId
INNER JOIN CurriculumItems ci ON ci.CurriculumPlanId = cp.Id
INNER JOIN CurriculumItemSemesters cis ON cis.CurriculumItemId = ci.Id
LEFT JOIN
(
    SELECT 
        GroupId,
        CurriculumItemId,
        Semester,
        SUM(Hours) AS AssignedHours
    FROM TeacherSubjectAssignments
    GROUP BY GroupId, CurriculumItemId, Semester
) assigned
    ON assigned.GroupId = g.Id
    AND assigned.CurriculumItemId = ci.Id
    AND assigned.Semester = cis.Semester
WHERE 
    g.Id = @GroupId
    AND cis.Semester = @Semester
    AND (ci.Type IS NULL OR ci.Type <> N'Section')
ORDER BY ci.ItemIndex, ci.Name";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@GroupId" , groupId);
                    command .Parameters .AddWithValue("@Semester" , semester);

                    using ( SqlDataReader reader = command .ExecuteReader() )
                    {
                        while ( reader .Read() )
                        {
                            var item = new WorkloadSubjectItem
                            {
                                GroupId = Convert .ToInt32(reader["GroupId"]) ,
                                GroupName = reader["GroupName"] == DBNull .Value ? "" : reader["GroupName"] .ToString() ,

                                CurriculumItemId = Convert .ToInt32(reader["CurriculumItemId"]) ,
                                ItemIndex = reader["ItemIndex"] == DBNull .Value ? "" : reader["ItemIndex"] .ToString() ,
                                SubjectName = reader["SubjectName"] == DBNull .Value ? "" : reader["SubjectName"] .ToString() ,

                                Semester = Convert .ToInt32(reader["Semester"]) ,

                                PlanHours = reader["TotalHours"] == DBNull .Value ? 0 : Convert .ToDecimal(reader["TotalHours"]) ,
                                TeacherHours = reader["TeacherHours"] == DBNull .Value ? 0 : Convert .ToDecimal(reader["TeacherHours"]) ,
                                ConsultationHours = reader["ConsultationHours"] == DBNull .Value ? 0 : Convert .ToDecimal(reader["ConsultationHours"]) ,
                                ExamHours = reader["AttestationHours"] == DBNull .Value ? 0 : Convert .ToDecimal(reader["AttestationHours"]) ,

                                AssignedHours = reader["AssignedHours"] == DBNull .Value ? 0 : Convert .ToDecimal(reader["AssignedHours"])
                            };

                            item .UpdateStatus();
                            result .Add(item);
                        }
                    }
                }
            }

            return result;
        }

        public List<WorkloadAssignmentRow> GetAssignmentsForSubject (int groupId , int semester , int curriculumItemId)
        {
            var result = new List<WorkloadAssignmentRow>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT
    tsa.Id,
    tsa.GroupId,
    tsa.CurriculumItemId,
    tsa.Semester,
    tsa.TeacherId,
    tsa.RoomId,
    tsa.Hours,
    tsa.Comment,
    t.FullName AS TeacherName,
    r.Number AS RoomNumber
FROM TeacherSubjectAssignments tsa
INNER JOIN Teachers t ON t.Id = tsa.TeacherId
LEFT JOIN Rooms r ON r.Id = tsa.RoomId
WHERE 
    tsa.GroupId = @GroupId
    AND tsa.Semester = @Semester
    AND tsa.CurriculumItemId = @CurriculumItemId
ORDER BY t.FullName";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@GroupId" , groupId);
                    command .Parameters .AddWithValue("@Semester" , semester);
                    command .Parameters .AddWithValue("@CurriculumItemId" , curriculumItemId);

                    using ( SqlDataReader reader = command .ExecuteReader() )
                    {
                        while ( reader .Read() )
                        {
                            result .Add(new WorkloadAssignmentRow
                            {
                                AssignmentId = Convert .ToInt32(reader["Id"]) ,
                                GroupId = Convert .ToInt32(reader["GroupId"]) ,
                                CurriculumItemId = Convert .ToInt32(reader["CurriculumItemId"]) ,
                                Semester = Convert .ToInt32(reader["Semester"]) ,

                                SelectedTeacherId = reader["TeacherId"] == DBNull .Value ? (int?)null : Convert .ToInt32(reader["TeacherId"]) ,
                                SelectedRoomId = reader["RoomId"] == DBNull .Value ? (int?)null : Convert .ToInt32(reader["RoomId"]) ,

                                Hours = reader["Hours"] == DBNull .Value ? 0 : Convert .ToDecimal(reader["Hours"]) ,
                                Comment = reader["Comment"] == DBNull .Value ? "" : reader["Comment"] .ToString() ,

                                TeacherName = reader["TeacherName"] == DBNull .Value ? "" : reader["TeacherName"] .ToString() ,
                                RoomNumber = reader["RoomNumber"] == DBNull .Value ? "" : reader["RoomNumber"] .ToString()
                            });
                        }
                    }
                }
            }

            return result;
        }

        public void SaveAssignment (WorkloadAssignmentRow row)
        {
            if ( row == null )
                return;

            bool hasTeacher = row .SelectedTeacherId .HasValue && row .SelectedTeacherId .Value > 0;
            bool hasHours = row .Hours > 0;

            if ( row .AssignmentId > 0 && (!hasTeacher || !hasHours) )
            {
                DeleteAssignment(row .AssignmentId);
                return;
            }

            if ( !hasTeacher || !hasHours )
                return;

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                if ( row .AssignmentId > 0 )
                    UpdateAssignment(connection , row);
                else
                    InsertAssignment(connection , row);
            }
        }

        public void SaveAssignments (IEnumerable<WorkloadAssignmentRow> rows)
        {
            if ( rows == null )
                return;

            foreach ( var row in rows )
            {
                SaveAssignment(row);
            }
        }

        private void InsertAssignment (SqlConnection connection , WorkloadAssignmentRow row)
        {
            string query = @"
INSERT INTO TeacherSubjectAssignments
(
    TeacherId,
    GroupId,
    SubjectId,
    CurriculumItemId,
    Semester,
    Hours,
    RoomId,
    SourceType,
    Comment,
    CreatedAt
)
VALUES
(
    @TeacherId,
    @GroupId,
    NULL,
    @CurriculumItemId,
    @Semester,
    @Hours,
    @RoomId,
    @SourceType,
    @Comment,
    GETDATE()
)";

            using ( SqlCommand command = new SqlCommand(query , connection) )
            {
                command .Parameters .AddWithValue("@TeacherId" , row .SelectedTeacherId .Value);
                command .Parameters .AddWithValue("@GroupId" , row .GroupId);
                command .Parameters .AddWithValue("@CurriculumItemId" , row .CurriculumItemId);
                command .Parameters .AddWithValue("@Semester" , row .Semester);
                command .Parameters .AddWithValue("@Hours" , Convert .ToInt32(row .Hours));

                command .Parameters .AddWithValue(
                    "@RoomId" ,
                    row .SelectedRoomId .HasValue ? (object)row .SelectedRoomId .Value : DBNull .Value);

                command .Parameters .AddWithValue("@SourceType" , "Manual");

                command .Parameters .AddWithValue(
                    "@Comment" ,
                    string .IsNullOrWhiteSpace(row .Comment) ? (object)DBNull .Value : row .Comment .Trim());

                command .ExecuteNonQuery();
            }
        }

        private void UpdateAssignment (SqlConnection connection , WorkloadAssignmentRow row)
        {
            string query = @"
UPDATE TeacherSubjectAssignments
SET
    TeacherId = @TeacherId,
    GroupId = @GroupId,
    CurriculumItemId = @CurriculumItemId,
    Semester = @Semester,
    Hours = @Hours,
    RoomId = @RoomId,
    SourceType = @SourceType,
    Comment = @Comment
WHERE Id = @Id";

            using ( SqlCommand command = new SqlCommand(query , connection) )
            {
                command .Parameters .AddWithValue("@Id" , row .AssignmentId);
                command .Parameters .AddWithValue("@TeacherId" , row .SelectedTeacherId .Value);
                command .Parameters .AddWithValue("@GroupId" , row .GroupId);
                command .Parameters .AddWithValue("@CurriculumItemId" , row .CurriculumItemId);
                command .Parameters .AddWithValue("@Semester" , row .Semester);
                command .Parameters .AddWithValue("@Hours" , Convert .ToInt32(row .Hours));

                command .Parameters .AddWithValue(
                    "@RoomId" ,
                    row .SelectedRoomId .HasValue ? (object)row .SelectedRoomId .Value : DBNull .Value);

                command .Parameters .AddWithValue("@SourceType" , "Manual");

                command .Parameters .AddWithValue(
                    "@Comment" ,
                    string .IsNullOrWhiteSpace(row .Comment) ? (object)DBNull .Value : row .Comment .Trim());

                command .ExecuteNonQuery();
            }
        }

        public void DeleteAssignment (int assignmentId)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
DELETE FROM TeacherSubjectAssignments
WHERE Id = @Id";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@Id" , assignmentId);
                    command .ExecuteNonQuery();
                }
            }
        }

        public void DeleteAssignmentsByGroupAndSemester (int groupId , int semester)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
DELETE FROM TeacherSubjectAssignments
WHERE GroupId = @GroupId
  AND Semester = @Semester";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@GroupId" , groupId);
                    command .Parameters .AddWithValue("@Semester" , semester);
                    command .ExecuteNonQuery();
                }
            }
        }

        public void DeleteAssignmentsByTeacherGroupAndSemester (int teacherId , int groupId , int semester)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
DELETE FROM TeacherSubjectAssignments
WHERE TeacherId = @TeacherId
  AND GroupId = @GroupId
  AND Semester = @Semester";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@TeacherId" , teacherId);
                    command .Parameters .AddWithValue("@GroupId" , groupId);
                    command .Parameters .AddWithValue("@Semester" , semester);
                    command .ExecuteNonQuery();
                }
            }
        }

        public int? GetTeacherPriorityRoomId (int teacherId)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
SELECT PriorityRoomId
FROM Teachers
WHERE Id = @TeacherId";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@TeacherId" , teacherId);

                    object result = command .ExecuteScalar();

                    if ( result == null || result == DBNull .Value )
                        return null;

                    return Convert .ToInt32(result);
                }
            }
        }
    }
}