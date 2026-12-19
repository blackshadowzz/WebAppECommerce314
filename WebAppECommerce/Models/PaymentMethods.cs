namespace WebAppECommerce.Models
{
    /// <summary>
    /// Centralized string constants for supported sample payment methods.
    /// Using constants keeps controllers, services, and Razor views in sync.
    /// </summary>
    public static class PaymentMethods
    {
        public const string Cash = "Cash";
        public const string CreditCard = "Credit Card";
        public const string QrPay = "KHQR / QR Pay";
        public const string BankTransfer = "Bank Transfer";

        /// <summary>All valid payment method names (used for validation and UI dropdowns/loops).</summary>
        public static readonly string[] All =
        [
            Cash,
            CreditCard,
            QrPay,
            BankTransfer
        ];
    }
}
