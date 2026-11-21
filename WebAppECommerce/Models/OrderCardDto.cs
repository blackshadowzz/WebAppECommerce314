namespace WebAppECommerce.Models
{
    public class OrderCardDto
    {
        public required Product Product { get; set; }
        public int Quantity { get; set; } = 0; // Quantity = 1,2,3,4,5
        // SubTotal = Quantity * Product.Price
        public int SubTotal { get; set; } = 0; //o=200,o2=300, 
    }
}
