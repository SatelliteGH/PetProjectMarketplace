using Microsoft.EntityFrameworkCore;
using PetProject.API.Domain.Products;
using PetProject.API.Domain.Users;

namespace PetProject.API.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
      public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
      {
      }


      public DbSet<User> Users => Set<User>();

      public DbSet<SellerProfile> SellerProfiles => Set<SellerProfile>();

      public DbSet<Category> Categories => Set<Category>();

      public DbSet<Product> Products => Set<Product>();


      protected override void OnModelCreating(ModelBuilder modelBuilder)
      {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
      }
}