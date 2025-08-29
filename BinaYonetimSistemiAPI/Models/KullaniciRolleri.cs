using System;
using System.Collections.Generic;

namespace BinaYonetimSistemiAPI.Models;

public partial class KullaniciRolleri:IHasAktiflikDurumu
{
    public bool AktiflikDurumu { get; set; }
    public DateTime? UpdateDate { get; set; }
    public int RolId { get; set; }

    public int KullaniciId { get; set; }

    public string? InsertUser { get; set; }

    public string? UpdateUser { get; set; }

    public DateTime? InsertDate { get; set; }

    public virtual Kullanici Kullanici { get; set; } = null!;

    public virtual Roller Rol { get; set; } = null!;
}
