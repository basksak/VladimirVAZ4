using Microsoft.EntityFrameworkCore;
using VladimirVAZ3.Scripts;

namespace VladimirVAZ3.Data
{

    class AppDbContext : DbContext
    {
        public DbSet<Client>? Client {  get; set; }
        public DbSet<Users>? Users { get; set; }
        public DbSet<TypesVehicles>? TypesVehicles { get; set; }
        public DbSet<Vehicles>? Vehicles { get; set; }
        public DbSet<ImagesVehicles>? ImagesVehicles { get; set; }
        public DbSet<Prices>? Prices { get; set; }
        public DbSet<Rents>? Rents { get; set; }
        
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.UseSqlServer(StaticValues.Instance.Path);
        
        
    }
}
