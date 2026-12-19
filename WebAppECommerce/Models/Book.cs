using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebAppECommerce.Models
{
    public class Book
    {
        public int BookId { get; set; }
        public string BookTitle { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int? AuthorId { get; set; }
        public string? BookISBN { get; set; }

        public DateTime? ReleaseDated { get; set; } = DateTime.Now;
        public bool IsActive { get; set; } = true;

        public DateTime? CreatedDate { get; set; }

        public DateTime? ModifiedDate { get; set; }
    }
}
