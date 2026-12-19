using Microsoft.EntityFrameworkCore;
using WebAppECommerce.Models;

namespace WebAppECommerce.Data
{
    public class BookDbContext : DbContext
    {
        // DdSet for Book
        public DbSet<Book> Books => Set<Book>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Config Book entity
            modelBuilder.Entity<Book>()
                .ToTable("TbBooks");

            // Config Book entity
            modelBuilder.Entity<Book>()
                .HasKey(b => b.BookId);
            modelBuilder.Entity<Book>()
                .Property(b => b.BookTitle)
                .HasColumnName("BookTitle").IsRequired(true);

            modelBuilder.Entity<Book>()
                .Property(b => b.IsActive)
                .HasColumnName("IsActive").IsRequired(true)
                .HasDefaultValueSql("1");


            base.OnModelCreating(modelBuilder);

        }
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // SQL Server Authentication
            string conString = @"Server=localhost;
                                Database=WebBookDb;
                                User Id=sa;
                                Password=12345;
                                TrustServerCertificate=true;
                                MultipleActiveResultSets=true;";
            // Window Authentication
            string conString2 = @"Server=localhost;
                                Database=WebBookDb;
                                Integrated Security=true;
                                TrustServerCertificate=true;
                                MultipleActiveResultSets=true;";

            optionsBuilder.UseSqlServer(conString);
            base.OnConfiguring(optionsBuilder);
        }
    }
}
