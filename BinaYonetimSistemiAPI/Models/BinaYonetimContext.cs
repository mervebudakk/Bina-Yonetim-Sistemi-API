using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;


namespace BinaYonetimSistemiAPI.Models;

public partial class BinaYonetimContext : DbContext
{
    public BinaYonetimContext()
    {
    }

    public BinaYonetimContext(DbContextOptions<BinaYonetimContext> options)
        : base(options)
    {
    }
    public override int SaveChanges()
    {
        ApplySoftDelete();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplySoftDelete();
        return base.SaveChangesAsync(cancellationToken);
    }


    public virtual DbSet<Apartman> Apartmen { get; set; }

    public virtual DbSet<BorcTipi> BorcTipis { get; set; }

    public virtual DbSet<BorcTuru> BorcTurus { get; set; }

    public virtual DbSet<Borclar> Borclars { get; set; }

    public virtual DbSet<Daire> Daires { get; set; }

    public virtual DbSet<Kullanici> Kullanicis { get; set; }

    public virtual DbSet<KullaniciRolleri> KullaniciRolleris { get; set; }

    public virtual DbSet<Makbuzlar> Makbuzlars { get; set; }

    public virtual DbSet<Odemeler> Odemelers { get; set; }

    public virtual DbSet<RolYetkileri> RolYetkileris { get; set; }

    public virtual DbSet<Roller> Rollers { get; set; }

    public virtual DbSet<Sistem> Sistems { get; set; }

    public virtual DbSet<Yetkiler> Yetkilers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Apartman>(entity =>
        {
            entity.HasKey(e => e.ApartmanId).HasName("PK__Apartman__7AA12754C22837D3");

            entity.ToTable("Apartman");

            entity.Property(e => e.ApartmanId).HasColumnName("apartman_id");
            entity.Property(e => e.AktiflikDurumu)
                .HasDefaultValue(true)
                .HasColumnName("aktiflik_durumu");
            entity.Property(e => e.ApartmanNo)
                .HasMaxLength(50)
                .HasColumnName("apartman_no");
            entity.Property(e => e.DaireSayisi).HasColumnName("daire_sayisi");
            entity.Property(e => e.InsertDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("insert_date");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(50)
                .HasColumnName("insert_user");
            entity.Property(e => e.KatSayisi).HasColumnName("kat_sayisi");
            entity.Property(e => e.UpdateDate)
                .HasColumnType("datetime")
                .HasColumnName("update_date");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(50)
                .HasColumnName("update_user");
        });

        modelBuilder.Entity<BorcTipi>(entity =>
        {
            entity.HasKey(e => e.BorcTipiId).HasName("PK__Borc_Tip__BC14BAFA449FE291");

            entity.ToTable("Borc_Tipi");

            entity.Property(e => e.BorcTipiId).HasColumnName("borc_tipi_id");
            entity.Property(e => e.AktiflikDurumu)
                .HasDefaultValue(true)
                .HasColumnName("aktiflik_durumu");
            entity.Property(e => e.BorcTipiAd)
                .HasMaxLength(50)
                .HasColumnName("borc_tipi_ad");
            entity.Property(e => e.InsertDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("insert_date");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(50)
                .HasColumnName("insert_user");
            entity.Property(e => e.UpdateDate)
                .HasColumnType("datetime")
                .HasColumnName("update_date");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(50)
                .HasColumnName("update_user");
        });

        modelBuilder.Entity<BorcTuru>(entity =>
        {
            entity.HasKey(e => e.TurId).HasName("PK__Borc_Tur__DC915F62A4A9476B");

            entity.ToTable("Borc_Turu");

            entity.Property(e => e.TurId).HasColumnName("tur_id");
            entity.Property(e => e.AktiflikDurumu)
                .HasDefaultValue(true)
                .HasColumnName("aktiflik_durumu");
            entity.Property(e => e.BorcTipiId).HasColumnName("borc_tipi_id");
            entity.Property(e => e.InsertDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("insert_date");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(50)
                .HasColumnName("insert_user");
            entity.Property(e => e.TurAd)
                .HasMaxLength(50)
                .HasColumnName("tur_ad");
            entity.Property(e => e.UpdateDate)
                .HasColumnType("datetime")
                .HasColumnName("update_date");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(50)
                .HasColumnName("update_user");

            entity.HasOne(d => d.BorcTipi).WithMany(p => p.BorcTurus)
                .HasForeignKey(d => d.BorcTipiId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BorcTuru_BorcTipi");
        });

        modelBuilder.Entity<Borclar>(entity =>
        {
            entity.HasKey(e => e.BorcId).HasName("PK__Borclar__715334CD69CF3631");

            entity.ToTable("Borclar");

            entity.Property(e => e.BorcId).HasColumnName("borc_id");
            entity.Property(e => e.AktiflikDurumu)
                .HasDefaultValue(true)
                .HasColumnName("aktiflik_durumu");
            entity.Property(e => e.BorcTutari)
                .HasColumnType("decimal(10, 2)")
                .HasColumnName("borc_tutari");
            entity.Property(e => e.DaireId).HasColumnName("daire_id");
            entity.Property(e => e.InsertDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("insert_date");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(50)
                .HasColumnName("insert_user");
            entity.Property(e => e.SonOdemeTarihi).HasColumnName("son_odeme_tarihi");
            entity.Property(e => e.TurId).HasColumnName("tur_id");
            entity.Property(e => e.UpdateDate)
                .HasColumnType("datetime")
                .HasColumnName("update_date");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(50)
                .HasColumnName("update_user");

            entity.HasOne(d => d.Daire).WithMany(p => p.Borclars)
                .HasForeignKey(d => d.DaireId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Borclar_Daire");

            entity.HasOne(d => d.Tur).WithMany(p => p.Borclars)
                .HasForeignKey(d => d.TurId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Borclar_BorcTuru");
            entity.Property(e => e.SonOdemeTarihi)
          .HasColumnName("son_odeme_tarihi")
          .HasConversion(
              v => v.HasValue ? v.Value.ToDateTime(TimeOnly.MinValue) : (DateTime?)null,
              v => v.HasValue ? DateOnly.FromDateTime(v.Value) : (DateOnly?)null)
          .HasColumnType("date");
        });

        modelBuilder.Entity<Daire>(entity =>
        {
            entity.HasKey(e => e.DaireId).HasName("PK__Daire__EBE67DA566C841E9");

            entity.ToTable("Daire");

            entity.Property(e => e.DaireId).HasColumnName("daire_id");
            entity.Property(e => e.AktiflikDurumu)
                .HasDefaultValue(true)
                .HasColumnName("aktiflik_durumu");
            entity.Property(e => e.ApartmanId).HasColumnName("apartman_id");
            entity.Property(e => e.DaireNo)
                .HasMaxLength(50)
                .HasColumnName("daire_no");
            entity.Property(e => e.DolulukDurumu).HasColumnName("doluluk_durumu");
            entity.Property(e => e.InsertDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("insert_date");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(50)
                .HasColumnName("insert_user");
            entity.Property(e => e.UpdateDate)
                .HasColumnType("datetime")
                .HasColumnName("update_date");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(50)
                .HasColumnName("update_user");

            entity.HasOne(d => d.Apartman).WithMany(p => p.Daires)
                .HasForeignKey(d => d.ApartmanId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Daire_Apartman");
        });

        modelBuilder.Entity<Kullanici>(entity =>
        {
            entity.HasKey(e => e.KullaniciId).HasName("PK__Kullanic__9F0EC3027BC32F0B");

            entity.ToTable("Kullanici", tb => tb.HasTrigger("TRG_UpdateDaireDoluluk"));

            entity.Property(e => e.KullaniciId).HasColumnName("kullanici_id");
            entity.Property(e => e.Ad)
                .HasMaxLength(50)
                .HasColumnName("ad");
            entity.Property(e => e.AktiflikDurumu)
                .HasDefaultValue(true)
                .HasColumnName("aktiflik_durumu");
            entity.Property(e => e.DaireId).HasColumnName("daire_id");
            entity.Property(e => e.Email)
                .HasMaxLength(100)
                .HasColumnName("email");
            entity.Property(e => e.InsertDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("insert_date");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(50)
                .HasColumnName("insert_user");
            entity.Property(e => e.Sifre)
                .HasMaxLength(255)
                .HasColumnName("sifre");
            entity.Property(e => e.Soyad)
                .HasMaxLength(50)
                .HasColumnName("soyad");
            entity.Property(e => e.Tc)
                .HasMaxLength(11)
                .HasColumnName("tc");
            entity.Property(e => e.TelNo)
                .HasMaxLength(20)
                .HasColumnName("tel_no");
            entity.Property(e => e.UpdateDate)
                .HasColumnType("datetime")
                .HasColumnName("update_date");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(50)
                .HasColumnName("update_user");

            entity.HasOne(d => d.Daire).WithMany(p => p.Kullanicis)
                .HasForeignKey(d => d.DaireId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Kullanici_Daire");
        });

        modelBuilder.Entity<KullaniciRolleri>(entity =>
        {
            entity.HasKey(e => new { e.RolId, e.KullaniciId }).HasName("PK__Kullanic__F6C208732280A10B");

            entity.ToTable("Kullanici_Rolleri");

            entity.Property(e => e.RolId).HasColumnName("rol_id");
            entity.Property(e => e.KullaniciId).HasColumnName("kullanici_id");
            entity.Property(e => e.AktiflikDurumu)
                .HasDefaultValue(true)
                .HasColumnName("aktiflik_durumu");
            entity.Property(e => e.InsertDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("insert_date");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(50)
                .HasColumnName("insert_user");
            entity.Property(e => e.UpdateDate)
                .HasColumnType("datetime")
                .HasColumnName("update_date");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(50)
                .HasColumnName("update_user");

            entity.HasOne(d => d.Kullanici).WithMany(p => p.KullaniciRolleris)
                .HasForeignKey(d => d.KullaniciId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_KullaniciRolleri_Kullanici");

            entity.HasOne(d => d.Rol).WithMany(p => p.KullaniciRolleris)
                .HasForeignKey(d => d.RolId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_KullaniciRolleri_Roller");
        });

        modelBuilder.Entity<Makbuzlar>(entity =>
        {
            entity.HasKey(e => e.MakbuzId).HasName("PK__Makbuzla__11E988F9AFBF4974");

            entity.ToTable("Makbuzlar");

            entity.Property(e => e.MakbuzId).HasColumnName("makbuz_id");
            entity.Property(e => e.Aciklama)
                .HasMaxLength(255)
                .HasColumnName("aciklama");
            entity.Property(e => e.AktiflikDurumu)
                .HasDefaultValue(true)
                .HasColumnName("aktiflik_durumu");
            entity.Property(e => e.DogrulamaDurumu)
                .HasDefaultValue(false)
                .HasColumnName("dogrulama_durumu");
            entity.Property(e => e.DogrulamaTarihi)
                .HasColumnType("datetime")
                .HasColumnName("dogrulama_tarihi");
            entity.Property(e => e.InsertDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("insert_date");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(50)
                .HasColumnName("insert_user");
            entity.Property(e => e.OdemeId).HasColumnName("odeme_id");
            entity.Property(e => e.UpdateDate)
                .HasColumnType("datetime")
                .HasColumnName("update_date");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(50)
                .HasColumnName("update_user");

            entity.HasOne(d => d.Odeme).WithMany(p => p.Makbuzlars)
                .HasForeignKey(d => d.OdemeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Makbuzlar_Odemeler");
        });

        modelBuilder.Entity<Odemeler>(entity =>
        {
            entity.HasKey(e => e.OdemeId).HasName("PK__Odemeler__30746959D85643F1");

            entity.ToTable("Odemeler");

            entity.Property(e => e.OdemeId).HasColumnName("odeme_id");
            entity.Property(e => e.AktiflikDurumu)
                .HasDefaultValue(true)
                .HasColumnName("aktiflik_durumu");
            entity.Property(e => e.BorcId).HasColumnName("borc_id");
            entity.Property(e => e.InsertDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("insert_date");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(50)
                .HasColumnName("insert_user");
            entity.Property(e => e.OdemeDurumu)
                .HasMaxLength(50)
                .HasColumnName("odeme_durumu");
            entity.Property(e => e.OdemeTutari)
                .HasColumnType("decimal(10, 2)")
                .HasColumnName("odeme_tutari");
            entity.Property(e => e.UpdateDate)
                .HasColumnType("datetime")
                .HasColumnName("update_date");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(50)
                .HasColumnName("update_user");

            entity.HasOne(d => d.Borc).WithMany(p => p.Odemelers)
                .HasForeignKey(d => d.BorcId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Odemeler_Borclar");
        });

        modelBuilder.Entity<RolYetkileri>(entity =>
        {
            entity.HasKey(e => new { e.YetkiId, e.RolId }).HasName("PK__Rol_Yetk__11B90E559DEF6F2C");

            entity.ToTable("Rol_Yetkileri");

            entity.Property(e => e.YetkiId).HasColumnName("yetki_id");
            entity.Property(e => e.RolId).HasColumnName("rol_id");
            entity.Property(e => e.AktiflikDurumu)
                .HasDefaultValue(true)
                .HasColumnName("aktiflik_durumu");
            entity.Property(e => e.InsertDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("insert_date");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(50)
                .HasColumnName("insert_user");
            entity.Property(e => e.UpdateDate)
                .HasColumnType("datetime")
                .HasColumnName("update_date");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(50)
                .HasColumnName("update_user");

            entity.HasOne(d => d.Rol).WithMany(p => p.RolYetkileris)
                .HasForeignKey(d => d.RolId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RolYetkileri_Roller");

            entity.HasOne(d => d.Yetki).WithMany(p => p.RolYetkileris)
                .HasForeignKey(d => d.YetkiId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RolYetkileri_Yetkiler");
        });

        modelBuilder.Entity<Roller>(entity =>
        {
            entity.HasKey(e => e.RolId).HasName("PK__Roller__CF32E44328B631A3");

            entity.ToTable("Roller");

            entity.Property(e => e.RolId).HasColumnName("rol_id");
            entity.Property(e => e.Aciklama)
                .HasMaxLength(255)
                .HasColumnName("aciklama");
            entity.Property(e => e.AktiflikDurumu)
                .HasDefaultValue(true)
                .HasColumnName("aktiflik_durumu");
            entity.Property(e => e.InsertDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("insert_date");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(50)
                .HasColumnName("insert_user");
            entity.Property(e => e.RolTuru)
                .HasMaxLength(50)
                .HasColumnName("rol_turu");
            entity.Property(e => e.UpdateDate)
                .HasColumnType("datetime")
                .HasColumnName("update_date");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(50)
                .HasColumnName("update_user");
        });

        modelBuilder.Entity<Sistem>(entity =>
        {
            entity.HasKey(e => e.SistemId).HasName("PK__Sistem__83C11A7D47EC3DFA");

            entity.ToTable("Sistem");

            entity.Property(e => e.SistemId).HasColumnName("sistem_id");
            entity.Property(e => e.Aciklama)
                .HasMaxLength(255)
                .HasColumnName("aciklama");
            entity.Property(e => e.Ad)
                .HasMaxLength(50)
                .HasColumnName("ad");
            entity.Property(e => e.AktiflikDurumu)
                .HasDefaultValue(true)
                .HasColumnName("aktiflik_durumu");
            entity.Property(e => e.InsertDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("insert_date");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(50)
                .HasColumnName("insert_user");
            entity.Property(e => e.UpdateDate)
                .HasColumnType("datetime")
                .HasColumnName("update_date");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(50)
                .HasColumnName("update_user");
        });

        modelBuilder.Entity<Yetkiler>(entity =>
        {
            entity.HasKey(e => e.YetkiId).HasName("PK__Yetkiler__3D4A20110D959615");

            entity.ToTable("Yetkiler");

            entity.Property(e => e.YetkiId).HasColumnName("yetki_id");
            entity.Property(e => e.Aciklama)
                .HasMaxLength(300)
                .HasColumnName("aciklama");
            entity.Property(e => e.Ad)
                .HasMaxLength(100)
                .HasColumnName("ad");
            entity.Property(e => e.AktiflikDurumu)
                .HasDefaultValue(true)
                .HasColumnName("aktiflik_durumu");
            entity.Property(e => e.InsertDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("insert_date");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(50)
                .HasColumnName("insert_user");
            entity.Property(e => e.SistemId).HasColumnName("sistem_id");
            entity.Property(e => e.UpdateDate)
                .HasColumnType("datetime")
                .HasColumnName("update_date");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(50)
                .HasColumnName("update_user");

            entity.HasOne(d => d.Sistem).WithMany(p => p.Yetkilers)
                .HasForeignKey(d => d.SistemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Yetkiler_Sistem");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
    private void ApplySoftDelete()
    {
        var deleted = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Deleted &&
                        e.Entity.GetType().GetProperty("AktiflikDurumu") != null);

        foreach (var entry in deleted)
        {
            entry.State = EntityState.Modified;
            entry.CurrentValues["AktiflikDurumu"] = false;
            if (entry.Entity.GetType().GetProperty("UpdateDate") != null)
                entry.CurrentValues["UpdateDate"] = DateTime.UtcNow;
        }
    }
}
