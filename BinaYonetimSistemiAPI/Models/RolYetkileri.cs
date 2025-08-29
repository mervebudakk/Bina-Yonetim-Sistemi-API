using System;
using System.Collections.Generic;

namespace BinaYonetimSistemiAPI.Models;

public partial class RolYetkileri:IHasAktiflikDurumu
{
    public bool AktiflikDurumu { get; set; }
    public DateTime? UpdateDate { get; set; }
    public int YetkiId { get; set; }

    public int RolId { get; set; }

    public string? InsertUser { get; set; }

    public string? UpdateUser { get; set; }

    public DateTime? InsertDate { get; set; }

    public virtual Roller Rol { get; set; } = null!;

    public virtual Yetkiler Yetki { get; set; } = null!;
}
