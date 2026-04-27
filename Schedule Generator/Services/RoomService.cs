using Schedule_Generator .Data .Db;
using Schedule_Generator .Models;
using System;
using System .Collections .Generic;
using System .Data .SqlClient;

namespace Schedule_Generator .Services
{
    public class RoomService
    {
        public List<Room> GetAll ( )
        {
            var rooms = new List<Room>();

            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
                    SELECT Id, Number, Name, RoomType, IsComputerRoom, IsSpecialized, Notes
                    FROM Rooms
                    ORDER BY Number";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                using ( SqlDataReader reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        rooms .Add(new Room
                        {
                            Id = (int)reader["Id"] ,
                            Number = reader["Number"]?.ToString() ,
                            Name = reader["Name"]?.ToString() ,
                            RoomType = reader["RoomType"]?.ToString() ,
                            IsComputerRoom = reader["IsComputerRoom"] != DBNull .Value && (bool)reader["IsComputerRoom"] ,
                            IsSpecialized = reader["IsSpecialized"] != DBNull .Value && (bool)reader["IsSpecialized"] ,
                            Notes = reader["Notes"]?.ToString()
                        });
                    }
                }
            }

            return rooms;
        }

        public bool ExistsByNumber (string roomNumber , int? excludeId = null)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = "SELECT COUNT(*) FROM Rooms WHERE Number = @Number";
                if ( excludeId .HasValue )
                    query += " AND Id <> @Id";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@Number" , roomNumber);

                    if ( excludeId .HasValue )
                        command .Parameters .AddWithValue("@Id" , excludeId .Value);

                    int count = (int)command .ExecuteScalar();
                    return count > 0;
                }
            }
        }

        public void Add (Room room)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
                    INSERT INTO Rooms (Number, Name, RoomType, IsComputerRoom, IsSpecialized, Notes)
                    VALUES (@Number, @Name, @RoomType, @IsComputerRoom, @IsSpecialized, @Notes)";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@Number" , room .Number);
                    command .Parameters .AddWithValue("@Name" , string .IsNullOrWhiteSpace(room .Name) ? (object)DBNull .Value : room .Name);
                    command .Parameters .AddWithValue("@RoomType" , string .IsNullOrWhiteSpace(room .RoomType) ? (object)DBNull .Value : room .RoomType);
                    command .Parameters .AddWithValue("@IsComputerRoom" , room .IsComputerRoom);
                    command .Parameters .AddWithValue("@IsSpecialized" , room .IsSpecialized);
                    command .Parameters .AddWithValue("@Notes" , string .IsNullOrWhiteSpace(room .Notes) ? (object)DBNull .Value : room .Notes);

                    command .ExecuteNonQuery();
                }
            }
        }

        public void Update (Room room)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string query = @"
                    UPDATE Rooms
                    SET Number = @Number,
                        Name = @Name,
                        RoomType = @RoomType,
                        IsComputerRoom = @IsComputerRoom,
                        IsSpecialized = @IsSpecialized,
                        Notes = @Notes
                    WHERE Id = @Id";

                using ( SqlCommand command = new SqlCommand(query , connection) )
                {
                    command .Parameters .AddWithValue("@Id" , room .Id);
                    command .Parameters .AddWithValue("@Number" , room .Number);
                    command .Parameters .AddWithValue("@Name" , string .IsNullOrWhiteSpace(room .Name) ? (object)DBNull .Value : room .Name);
                    command .Parameters .AddWithValue("@RoomType" , string .IsNullOrWhiteSpace(room .RoomType) ? (object)DBNull .Value : room .RoomType);
                    command .Parameters .AddWithValue("@IsComputerRoom" , room .IsComputerRoom);
                    command .Parameters .AddWithValue("@IsSpecialized" , room .IsSpecialized);
                    command .Parameters .AddWithValue("@Notes" , string .IsNullOrWhiteSpace(room .Notes) ? (object)DBNull .Value : room .Notes);

                    command .ExecuteNonQuery();
                }
            }
        }

        public void Delete (int roomId)
        {
            using ( SqlConnection connection = DatabaseHelper .GetConnection() )
            {
                connection .Open();

                string checkTeachers = "SELECT COUNT(*) FROM Teachers WHERE PriorityRoomId = @RoomId";
                using ( SqlCommand command = new SqlCommand(checkTeachers , connection) )
                {
                    command .Parameters .AddWithValue("@RoomId" , roomId);
                    int count = (int)command .ExecuteScalar();
                    if ( count > 0 )
                        throw new Exception("Нельзя удалить кабинет, так как он назначен преподавателю как приоритетный.");
                }

                string checkSubjects = "SELECT COUNT(*) FROM Subjects WHERE FixedRoomId = @RoomId";
                using ( SqlCommand command = new SqlCommand(checkSubjects , connection) )
                {
                    command .Parameters .AddWithValue("@RoomId" , roomId);
                    int count = (int)command .ExecuteScalar();
                    if ( count > 0 )
                        throw new Exception("Нельзя удалить кабинет, так как он закреплён за предметом.");
                }

                string checkSchedule = "SELECT COUNT(*) FROM ScheduleEntries WHERE RoomId = @RoomId";
                using ( SqlCommand command = new SqlCommand(checkSchedule , connection) )
                {
                    command .Parameters .AddWithValue("@RoomId" , roomId);
                    int count = (int)command .ExecuteScalar();
                    if ( count > 0 )
                        throw new Exception("Нельзя удалить кабинет, так как он используется в расписании.");
                }

                string deleteQuery = "DELETE FROM Rooms WHERE Id = @Id";
                using ( SqlCommand command = new SqlCommand(deleteQuery , connection) )
                {
                    command .Parameters .AddWithValue("@Id" , roomId);
                    command .ExecuteNonQuery();
                }
            }
        }
    }
}