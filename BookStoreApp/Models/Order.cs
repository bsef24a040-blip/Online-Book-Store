namespace BookStoreApp.Models
{
    public class Order
    {
        public int Id { get; set; }
        public string UserId { get; set; } = "";
        public string CustomerName { get; set; } = "";
        public string ShippingAddress { get; set; } = "";
        public string Phone { get; set; } = "";
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime OrderDate { get; set; } = DateTime.Now;
        public List<OrderItem> OrderItems { get; set; } = new();
    }
}