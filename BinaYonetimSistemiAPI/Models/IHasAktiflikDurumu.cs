namespace BinaYonetimSistemiAPI.Models
{
    public interface IHasAktiflikDurumu
    {
        bool AktiflikDurumu { get; set; }
        DateTime? UpdateDate { get; set; }
    }
}
