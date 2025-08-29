using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace BinaYonetimSistemiAPI.Models;

public partial class Makbuzlar: IHasAktiflikDurumu
{
    public bool AktiflikDurumu { get; set; }
    public DateTime? UpdateDate { get; set; }
    public int MakbuzId { get; set; }

    public int OdemeId { get; set; }

    public string? Aciklama { get; set; }

    public string? InsertUser { get; set; }

    public string? UpdateUser { get; set; }

    public DateTime? InsertDate { get; set; }

    public bool? DogrulamaDurumu { get; set; }

    public DateTime? DogrulamaTarihi { get; set; }


    [Column("dosya_adi")]
    public string? DosyaAdi { get; set; }

    [Column("dosya_yolu")]
    public string? DosyaYolu { get; set; }

    [Column("icerik_turu")]
    public string? IcerikTuru { get; set; }

    [Column("dosya_boyutu")]
    public int? DosyaBoyutu { get; set; }

    public virtual Odemeler Odeme { get; set; } = null!;
}
