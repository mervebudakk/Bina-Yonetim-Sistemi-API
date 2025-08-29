using System;
using System.Collections.Generic;

namespace BinaYonetimSistemiAPI.Models;

public partial class BorcTipi :IHasAktiflikDurumu
{
    public bool AktiflikDurumu { get; set; }
    public DateTime? UpdateDate { get; set; }
    public int BorcTipiId { get; set; }

    public string BorcTipiAd { get; set; } = null!;

    public string? InsertUser { get; set; }

    public string? UpdateUser { get; set; }

    public DateTime? InsertDate { get; set; }

    public virtual ICollection<BorcTuru> BorcTurus { get; set; } = new List<BorcTuru>();
}
