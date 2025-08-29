using BinaYonetimSistemiAPI.Models.Dtos;

public class BorcYonetimListeDto
{
    public int BorcId { get; set; }
    public decimal BorcTutari { get; set; }
    public DateOnly? SonOdemeTarihi { get; set; }
    public DateTime? InsertDate { get; set; }
    public int DaireId { get; set; }
    public int TurId { get; set; } 
    public string? DaireNo { get; set; }
    public string? KullaniciAdSoyad { get; set; }
    public string? BorcTuruAd { get; set; }
    public string Durum { get; set; } = "Ödenmedi";
    public decimal OdenenTutar { get; set; }
    public decimal KalanTutar { get; set; }
    public List<OdemeDetayDto> Odemeler { get; set; } = new List<OdemeDetayDto>();
}