using Microsoft.EntityFrameworkCore;
using PetProject.API.Models;

namespace PetProject.API.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
}