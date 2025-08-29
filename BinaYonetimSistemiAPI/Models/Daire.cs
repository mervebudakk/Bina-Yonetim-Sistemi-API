using System;
using System.Collections.Generic;

namespace BinaYonetimSistemiAPI.Models;

public partial class Daire :IHasAktiflikDurumu
{
    public bool AktiflikDurumu { get; set; }
    public DateTime? UpdateDate { get; set; }
    public int DaireId { get; set; }

    public string DaireNo { get; set; } = null!;

    public int ApartmanId { get; set; }

    public string? InsertUser { get; set; }

    public string? UpdateUser { get; set; }

    public DateTime? InsertDate { get; set; }

    public bool DolulukDurumu { get; set; }

    public virtual Apartman Apartman { get; set; } = null!;

    public virtual ICollection<Borclar> Borclars { get; set; } = new List<Borclar>();

    public virtual ICollection<Kullanici> Kullanicis { get; set; } = new List<Kullanici>();
}
