using Microsoft.Data.SqlClient;

namespace QuickCommerceApp.Util
{
    public static class DbConnectionUtil
    {
        public static SqlConnection GetConnection()
        {
            string connectionString = DbPropertyReader.GetConnectionString();
            SqlConnection connection = new SqlConnection(connectionString);
            connection.Open();
            return connection;
        }
    }
}
