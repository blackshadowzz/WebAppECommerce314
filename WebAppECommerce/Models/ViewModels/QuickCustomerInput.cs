using System.ComponentModel.DataAnnotations;

namespace WebAppECommerce.Models.ViewModels
{
    /// <summary>
    /// Input model for the inline "Quick Add New Customer" form on Order/Create.
    /// Password is omitted here because OrderController generates a random placeholder password.
    /// </summary>
    public class QuickCustomerInput
    {
        [Required(ErrorMessage = "Customer name is required.")]
        [MaxLength(100)]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email address.")]
        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Invalid phone number.")]
        [MaxLength(20)]
        public string? Phone { get; set; }

        [MaxLength(255)]
        public string? Address { get; set; }
    }
}
