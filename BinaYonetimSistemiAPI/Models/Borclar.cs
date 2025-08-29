using System;
using System.Collections.Generic;

namespace BinaYonetimSistemiAPI.Models;

public partial class Borclar: IHasAktiflikDurumu
{
    public bool AktiflikDurumu { get; set; }
    public DateTime? UpdateDate { get; set; }
    public int BorcId { get; set; }

    public decimal BorcTutari { get; set; }

    public int TurId { get; set; }

    public int DaireId { get; set; }

    public DateOnly? SonOdemeTarihi { get; set; }

    public string? InsertUser { get; set; }

    public string? UpdateUser { get; set; }

    public DateTime? InsertDate { get; set; }

    public virtual Daire Daire { get; set; } = null!;

    public virtual ICollection<Odemeler> Odemelers { get; set; } = new List<Odemeler>();

    public virtual BorcTuru Tur { get; set; } = null!;
}
