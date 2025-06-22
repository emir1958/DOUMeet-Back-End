using Data.Model;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace Data
{
    public class DatabaseContext : DbContext
    {
        public DatabaseContext(DbContextOptions<DatabaseContext> options) : base(options)
        {
            // Database migration işlemini manuel kontrol edin.
            // Database.Migrate(); yalnızca belirli bir yerde çağırmayı düşünün.
        }

        public DbSet<Kullanici> Kullanici { get; set; }
        public DbSet<GeciciKullanici> GeciciKullanici { get; set; }
        public DbSet<Kanal> Kanal { get; set; }
        public DbSet<Mesaj> Mesaj { get; set; }
        public DbSet<KatildigimizKanallar> KatildigimizKanallar { get; set; }
        public DbSet<Arkadaslar> Arkadaslar { get; set; }
        public DbSet<KanalMesaj> KanalMesajlari { get; set; }
        public DbSet<Engellenenler> Engellenenler { get; set; }
        public class KanalMesajGonderModel
        {
            public int KanalId { get; set; }
            public string Icerik { get; set; }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<KatildigimizKanallar>()
       .HasOne(kc => kc.Kullanicis)
       .WithMany(k => k.KatildigimizKanallars)
       .HasForeignKey(kc => kc.KullaniciID);

            // KatildigimizKanallar ile Kanal ilişkisi
            modelBuilder.Entity<KatildigimizKanallar>()
                .HasOne(kc => kc.Kanals)
                .WithMany(c => c.KatildigimizKanallar)
                .HasForeignKey(kc => kc.KanalID);
            // İlgili model konfigürasyonları buraya eklenebilir.
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Engellenenler>()
        .HasOne(e => e.EngellenenKullanici)
        .WithMany()
        .HasForeignKey(e => e.EngellenenKullaniciId)
        .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Engellenenler>()
                .HasOne(e => e.EngelleyenKullanici)
                .WithMany()
                .HasForeignKey(e => e.EngelleyenKullaniciId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
