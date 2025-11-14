namespace ABC_Retail.Models
{
    public class OrderSummary
    {
        public int OrderId { get; set; }
        public string CustomerUsername { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public string Status { get; set; } = "";
        public decimal TotalAmount { get; set; }
    }
}
