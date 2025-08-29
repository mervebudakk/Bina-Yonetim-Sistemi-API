using System;
using System.Collections.Generic;

namespace BinaYonetimSistemiAPI.Models;

public partial class BorcTuru :IHasAktiflikDurumu
{
    public bool AktiflikDurumu { get; set; }
    public DateTime? UpdateDate { get; set; }
    public int TurId { get; set; }

    public string TurAd { get; set; } = null!;

    public int BorcTipiId { get; set; }

    public string? InsertUser { get; set; }

    public string? UpdateUser { get; set; }

    public DateTime? InsertDate { get; set; }

    public virtual BorcTipi BorcTipi { get; set; } = null!;

    public virtual ICollection<Borclar> Borclars { get; set; } = new List<Borclar>();
}
