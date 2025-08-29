namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class BorcEkleRequest
    {
        public int DaireId { get; set; }
        public int BorcTipiId { get; set; }
        public int TurId { get; set; }      
        public decimal BorcTutari { get; set; }
        public DateOnly? SonOdemeTarihi { get; set; }
        public string? Aciklama { get; set; } 
    }   
}
