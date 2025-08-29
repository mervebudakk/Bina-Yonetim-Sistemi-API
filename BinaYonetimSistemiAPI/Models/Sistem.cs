using System;
using System.Collections.Generic;

namespace BinaYonetimSistemiAPI.Models;

public partial class Sistem:IHasAktiflikDurumu
{
    public bool AktiflikDurumu { get; set; }
    public DateTime? UpdateDate { get; set; }
    public int SistemId { get; set; }

    public string Ad { get; set; } = null!;

    public string? Aciklama { get; set; }

    public string? InsertUser { get; set; }

    public string? UpdateUser { get; set; }

    public DateTime? InsertDate { get; set; }


    public virtual ICollection<Yetkiler> Yetkilers { get; set; } = new List<Yetkiler>();
}
