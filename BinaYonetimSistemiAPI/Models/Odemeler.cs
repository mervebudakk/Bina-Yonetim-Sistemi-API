using System;
using System.Collections.Generic;

namespace BinaYonetimSistemiAPI.Models;

public partial class Odemeler:IHasAktiflikDurumu
{
    public bool AktiflikDurumu { get; set; }
    public DateTime? UpdateDate { get; set; }
    public int OdemeId { get; set; }

    public int BorcId { get; set; }

    public decimal OdemeTutari { get; set; }

    public string? OdemeDurumu { get; set; }

    public string? InsertUser { get; set; }

    public string? UpdateUser { get; set; }

    public DateTime? InsertDate { get; set; }

    public virtual Borclar Borc { get; set; } = null!;

    public virtual ICollection<Makbuzlar> Makbuzlars { get; set; } = new List<Makbuzlar>();
}
