namespace WebAppECommerce.Models
{
    /// <summary>
    /// Supported payment states for a Sale Order.
    /// </summary>
    public enum PaymentStatus
    {
        Unpaid,
        Paid,
        Partial,
        Refunded
    }
}
