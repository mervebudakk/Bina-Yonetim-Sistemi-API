using System;
using System.Collections.Generic;

namespace BinaYonetimSistemiAPI.Models;

public partial class Roller:IHasAktiflikDurumu
{
    public bool AktiflikDurumu { get; set; }
    public DateTime? UpdateDate { get; set; }
    public int RolId { get; set; }

    public string RolTuru { get; set; } = null!;

    public string? Aciklama { get; set; }

    public string? InsertUser { get; set; }

    public string? UpdateUser { get; set; }

    public DateTime? InsertDate { get; set; }

    public virtual ICollection<KullaniciRolleri> KullaniciRolleris { get; set; } = new List<KullaniciRolleri>();

    public virtual ICollection<RolYetkileri> RolYetkileris { get; set; } = new List<RolYetkileri>();
}
