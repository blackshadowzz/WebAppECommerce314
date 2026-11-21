using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebAppECommerce.Models
{
    public class Product
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ProductId { get; set; }

        [MaxLength(150)] // nvarchar(150),(max)
        public string ProductName { get; set; } = "";

        [MaxLength(250)]
        public string? Description { get; set; }

        [Precision(18, 2)] // 123.00
        public decimal? Price { get; set; }

        //[Column(TypeName ="int")]
        public int StockQty { get; set; }

        // /wwwroot/product/image1.jpg
        public string? ImageUrl { get; set; }

        [NotMapped]
        public IFormFile? ImageFile { get; set; }

        [ForeignKey(nameof(Category))]
        public int? CategoryId { get; set; }

        // bit: 1/0
        public bool IsActive { get; set; } = true;
        public DateTime? CreatedDT { get; set; } = DateTime.Now;

        public Category? Category { get; set; }

    }
}
