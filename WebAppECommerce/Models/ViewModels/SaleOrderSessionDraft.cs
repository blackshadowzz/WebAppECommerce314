namespace WebAppECommerce.Models.ViewModels
{
    /// <summary>
    /// JSON-serializable checkout state stored in HttpContext.Session under "SaleOrderDraft".
    /// Preserves customer selection and sample payment options across Post-Redirect-Get cycles
    /// (AddToCart, RemoveFromCart, SelectPayment, ApplyPaymentPreset, etc.).
    /// </summary>
    public class SaleOrderSessionDraft
    {
        public Guid? CustomerId { get; set; }
        public string? ShippingAddress { get; set; }
        public string PaymentMethod { get; set; } = PaymentMethods.Cash;
        public bool PayNow { get; set; } = true;
        public decimal? CashTendered { get; set; }
        public string? PaymentReference { get; set; }
        public string SampleCardBrand { get; set; } = "VISA";
        public string SampleCardNumber { get; set; } = "4242 4242 4242 4242";
        public string SampleCardExpiry { get; set; } = "12/28";
        public string? Notes { get; set; }
    }
}
