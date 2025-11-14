using System.Data.SqlClient;
using ABC_Retail.Models;

namespace ABC_Retail.Services
{
    public class OrdersService
    {
        private readonly string _connectionString;

        public OrdersService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("AbcRetailSql")
                ?? throw new InvalidOperationException("Connection string 'AbcRetailSql' not found.");
        }

        public int CreateOrder(string customerUsername, List<CartItem> items)
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            using var tx = conn.BeginTransaction();

            // Insert order
            var orderCmd = new SqlCommand(
                "INSERT INTO Orders (CustomerUsername, Status) OUTPUT INSERTED.OrderId VALUES (@u, @status)",
                conn, tx);

            orderCmd.Parameters.AddWithValue("@u", customerUsername);
            orderCmd.Parameters.AddWithValue("@status", "PENDING");

            int orderId = (int)orderCmd.ExecuteScalar();

            // Insert items
            foreach (var item in items)
            {
                var itemCmd = new SqlCommand(
                    @"INSERT INTO OrderItems (OrderId, ProductName, Quantity, UnitPrice)
                      VALUES (@orderId, @name, @qty, @price)",
                    conn, tx);

                itemCmd.Parameters.AddWithValue("@orderId", orderId);
                itemCmd.Parameters.AddWithValue("@name", item.ProductName);
                itemCmd.Parameters.AddWithValue("@qty", item.Quantity);
                itemCmd.Parameters.AddWithValue("@price", item.UnitPrice);

                itemCmd.ExecuteNonQuery();
            }

            tx.Commit();
            return orderId;
        }

        public List<OrderSummary> GetAllOrders()
        {
            var result = new List<OrderSummary>();

            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            var cmd = new SqlCommand(
                @"SELECT o.OrderId,
                         o.CustomerUsername,
                         o.CreatedAt,
                         o.Status,
                         SUM(oi.Quantity * oi.UnitPrice) AS TotalAmount
                  FROM Orders o
                  LEFT JOIN OrderItems oi ON oi.OrderId = o.OrderId
                  GROUP BY o.OrderId, o.CustomerUsername, o.CreatedAt, o.Status
                  ORDER BY o.CreatedAt DESC",
                conn);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new OrderSummary
                {
                    OrderId = reader.GetInt32(0),
                    CustomerUsername = reader.GetString(1),
                    CreatedAt = reader.GetDateTime(2),
                    Status = reader.GetString(3),
                    TotalAmount = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4)
                });
            }

            return result;
        }

        public void UpdateStatus(int orderId, string status)
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            var cmd = new SqlCommand(
                "UPDATE Orders SET Status = @status WHERE OrderId = @id",
                conn);

            cmd.Parameters.AddWithValue("@status", status);
            cmd.Parameters.AddWithValue("@id", orderId);

            cmd.ExecuteNonQuery();
        }
    }
}
