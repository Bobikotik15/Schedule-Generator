using System .Data .SqlClient;

namespace Schedule_Generator .Data .Db
{
    public static class DatabaseHelper
    {
        private static readonly string connectionString =
            @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CollegeScheduleBD;Integrated Security=True;";

        public static SqlConnection GetConnection ( )
        {
            return new SqlConnection(connectionString);
        }
    }
}

