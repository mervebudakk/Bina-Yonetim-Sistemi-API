namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class AddReceiptForm
    {
        public int BorcId { get; set; }
        public decimal OdemeTutari { get; set; }
        public string? Aciklama { get; set; }
    }
}
