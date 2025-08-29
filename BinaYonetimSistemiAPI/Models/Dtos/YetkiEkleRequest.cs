namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class YetkiEkleRequest
    {
        public string Ad { get; set; } = "";
        public string? Aciklama { get; set; }
        public int SistemId { get; set; }
    }
}
