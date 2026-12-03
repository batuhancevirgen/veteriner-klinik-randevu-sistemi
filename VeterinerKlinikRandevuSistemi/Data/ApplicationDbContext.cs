using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
    {
        public DbSet<Uzmanlik> Uzmanliklar { get; set; } = null!;
        public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; } = null!;
        public DbSet<AsiKayit> AsiKayitlar { get; set; } = null!;
        public DbSet<Hizmetler> Hizmetler { get; set; } = null!;
        public DbSet<VeterinerHekim> VeterinerHekimler { get; set; } = null!;
        public DbSet<HekimHizmet> HekimHizmetler { get; set; } = null!;
        public DbSet<HekimMusaitlik> HekimMusaitlikler { get; set; } = null!;
        public DbSet<KlinikCalismaSaat> KlinikCalismaSaatler { get; set; } = null!;
        public DbSet<Randevu> Randevular { get; set; } = null!;
        public DbSet<HekimlikUzmanlikAlani> HekimlikUzmanlikAlanlari { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<HekimHizmet>()
                .HasKey(x => new { x.VeterinerHekimId, x.HizmetId });

            modelBuilder.Entity<HekimlikUzmanlikAlani>()
                .HasKey(x => new { x.VeterinerHekimId, x.UzmanlikId });
        }

    }
}
