using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;



namespace ABC_Retail.Services
{
    public class SqlUserService
    {
        private readonly string _connectionString;

        public SqlUserService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("AbcRetailSql");
        }

        public UserInfo? ValidateUser(string username, string password)
        {
            const string sql = @"
                SELECT u.UserId, u.Username, r.RoleName
                FROM Users u
                JOIN Roles r ON u.RoleId = r.RoleId
                WHERE u.Username = @u AND u.PasswordHash = @p";

            using var conn = new SqlConnection(_connectionString);
            using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@u", username);
            cmd.Parameters.AddWithValue("@p", password);

            conn.Open();
            using var reader = cmd.ExecuteReader();

            if (!reader.Read())
                return null;

            return new UserInfo
            {
                UserId = (int)reader["UserId"],
                Username = (string)reader["Username"],
                RoleName = (string)reader["RoleName"]
            };
        }
    }

    public class UserInfo
    {
        public int UserId { get; set; }
        public string Username { get; set; } = "";
        public string RoleName { get; set; } = "";
    }
}
