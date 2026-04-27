using Schedule_Generator .Data .Db;
using Schedule_Generator .Models;
using System .Collections .Generic;
using System .Data .SqlClient;

namespace Schedule_Generator .Services
{
    public class TeacherService
    {
        public List<Teacher> GetAll ( )
        {
            var teachers = new List<Teacher>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
                    SELECT 
                        T.Id,
                        T.FullName,
                        R.Number AS Cabinet,
                        T.Status
                    FROM Teachers T
                    LEFT JOIN Rooms R ON T.PriorityRoomId = R.Id
                    ORDER BY T.FullName";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                using ( SqlDataReader reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        teachers .Add(new Teacher
                        {
                            Id = (int)reader["Id"] ,
                            FullName = reader["FullName"] .ToString() ,
                            Cabinet = reader["Cabinet"] == System .DBNull .Value ? "" : reader["Cabinet"] .ToString() ,
                            Status = reader["Status"] == System .DBNull .Value ? "" : reader["Status"] .ToString()
                        });
                    }
                }
            }

            return teachers;
        }

        public bool ExistsByFullName (string fullName , int? excludeId = null)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = "SELECT COUNT(*) FROM Teachers WHERE FullName = @FullName";

                if ( excludeId .HasValue )
                    query += " AND Id <> @Id";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@FullName" , fullName);

                    if ( excludeId .HasValue )
                        command .Parameters .AddWithValue("@Id" , excludeId .Value);

                    int count = (int)command .ExecuteScalar();
                    return count > 0;
                }
            }
        }

        public void Add (Teacher teacher)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                int? roomId = GetRoomIdByNumber(connection , teacher .Cabinet);

                string query = @"
                    INSERT INTO Teachers (FullName, Status, PriorityRoomId)
                    VALUES (@FullName, @Status, @PriorityRoomId)";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@FullName" , teacher .FullName);
                    command .Parameters .AddWithValue("@Status" , string .IsNullOrWhiteSpace(teacher .Status) ? (object)System .DBNull .Value : teacher .Status);
                    command .Parameters .AddWithValue("@PriorityRoomId" , roomId .HasValue ? (object)roomId .Value : System .DBNull .Value);

                    command .ExecuteNonQuery();
                }
            }
        }

        public void Update (Teacher teacher)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                int? roomId = GetRoomIdByNumber(connection , teacher .Cabinet);

                string query = @"
                    UPDATE Teachers
                    SET FullName = @FullName,
                        Status = @Status,
                        PriorityRoomId = @PriorityRoomId
                    WHERE Id = @Id";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@Id" , teacher .Id);
                    command .Parameters .AddWithValue("@FullName" , teacher .FullName);
                    command .Parameters .AddWithValue("@Status" , string .IsNullOrWhiteSpace(teacher .Status) ? (object)System .DBNull .Value : teacher .Status);
                    command .Parameters .AddWithValue("@PriorityRoomId" , roomId .HasValue ? (object)roomId .Value : System .DBNull .Value);

                    command .ExecuteNonQuery();
                }
            }
        }

        public void Delete (int teacherId)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string checkQuery = "SELECT COUNT(*) FROM TeacherWorkloads WHERE TeacherId = @TeacherId";

                using ( SqlCommand checkCommand = new SqlCommand(checkQuery , connection) )
                {
                    checkCommand .Parameters .AddWithValue("@TeacherId" , teacherId);
                    int count = (int)checkCommand .ExecuteScalar();

                    if ( count > 0 )
                    {
                        throw new System .Exception("Нельзя удалить преподавателя, так как у него есть связанные записи нагрузки.");
                    }
                }

                string deleteQuery = "DELETE FROM Teachers WHERE Id = @Id";

                using ( SqlCommand deleteCommand = new SqlCommand(deleteQuery , connection) )
                {
                    deleteCommand .Parameters .AddWithValue("@Id" , teacherId);
                    deleteCommand .ExecuteNonQuery();
                }
            }
        }

        private int? GetRoomIdByNumber (SqlConnection connection , string roomNumber)
        {
            if ( string .IsNullOrWhiteSpace(roomNumber) )
                return null;

            using ( SqlCommand command = new SqlCommand("SELECT Id FROM Rooms WHERE Number = @Number" , connection) )
            {
                command .Parameters .AddWithValue("@Number" , roomNumber .Trim());
                object result = command .ExecuteScalar();

                if ( result == null || result == System .DBNull .Value )
                    return null;

                return (int)result;
            }
        }
    }
}