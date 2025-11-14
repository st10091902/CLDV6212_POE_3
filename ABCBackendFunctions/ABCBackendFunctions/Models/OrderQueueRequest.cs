namespace ABCBackendFunctions.Models
{
    public class OrderQueueRequest
    {
        public string? OrderId { get; set; }
        public string? CustomerName { get; set; }
        public double TotalAmount { get; set; }
    }
}
