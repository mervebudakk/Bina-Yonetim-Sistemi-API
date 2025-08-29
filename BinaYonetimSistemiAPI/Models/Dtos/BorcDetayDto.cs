namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class BorcDetayDto
    {
        public int BorcId { get; set; }
        public decimal BorcTutari { get; set; }
        public string BorcTuruAd { get; set; }
        public DateOnly? SonOdemeTarihi { get; set; }
        public decimal OdenenTutar { get; set; }
        public decimal KalanTutar { get; set; }
        public string Durum { get; set; }
        public List<OdemeDetayDto> Odemeler { get; set; } = new List<OdemeDetayDto>();
    }
}
