using Microsoft.EntityFrameworkCore;
using EReceipts.Models;

namespace EReceipts.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Receipt> Receipts { get; set; }
    }
}
