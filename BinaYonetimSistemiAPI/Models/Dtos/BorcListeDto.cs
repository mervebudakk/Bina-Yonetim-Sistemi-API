namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class BorcListeDto
    {
        public int BorcId { get; set; }
        public int DaireId { get; set; }
        public decimal BorcTutari { get; set; }
        public decimal OdenenTutar { get; set; }
        public decimal KalanTutar { get; set; }
        public string Durum { get; set; }
    }

}
