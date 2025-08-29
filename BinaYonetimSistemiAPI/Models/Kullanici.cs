using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace BinaYonetimSistemiAPI.Models;

public partial class Kullanici:IHasAktiflikDurumu
{
    public bool AktiflikDurumu { get; set; }
    public DateTime? UpdateDate { get; set; }
    public int KullaniciId { get; set; }

    public string Tc { get; set; } = null!;

    public string Ad { get; set; } = null!;

    public string Soyad { get; set; } = null!;

    public string? Email { get; set; }

    public string? TelNo { get; set; }

    public string? Sifre { get; set; } = null!;

    public int DaireId { get; set; }

    public string? InsertUser { get; set; }

    public string? UpdateUser { get; set; }

    public DateTime? InsertDate { get; set; }

    public virtual Daire? Daire { get; set; }

    [Column("password_hash")]
    public byte[]? PasswordHash { get; set; }

    [Column("password_salt")]
    public byte[]? PasswordSalt { get; set; }

    [Column("password_iter")]
    public int? PasswordIter { get; set; }

    public virtual ICollection<KullaniciRolleri> KullaniciRolleris { get; set; } = new List<KullaniciRolleri>();



}


