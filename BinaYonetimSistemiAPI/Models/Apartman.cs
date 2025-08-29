using System;
using System.Collections.Generic;

namespace BinaYonetimSistemiAPI.Models;

public partial class Apartman : IHasAktiflikDurumu
{
    public bool AktiflikDurumu { get; set; }
    public DateTime? UpdateDate { get; set; }
    public int ApartmanId { get; set; }

    public int KatSayisi { get; set; }

    public int DaireSayisi { get; set; }

    public string? ApartmanNo { get; set; }

    public string? InsertUser { get; set; }

    public string? UpdateUser { get; set; }

    public DateTime? InsertDate { get; set; }

    public virtual ICollection<Daire> Daires { get; set; } = new List<Daire>();
}
