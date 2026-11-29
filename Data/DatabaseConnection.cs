using Microsoft.Data.SqlClient;

namespace WinFormsApp2.Data
{
    public static class DatabaseConnection
    {
        private static readonly string connectionString =
            @"Server=(localdb)\MSSQLLocalDB;
              Database=SmartHomeDB;
              Integrated Security=True;
              Encrypt=False;";

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(connectionString);
        }
    }
}