namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class YetkiGuncelleRequest
    {
        public int YetkiId { get; set; }
        public string Ad { get; set; }
        public string? Aciklama { get; set; }
        public int SistemId { get; set; }
        public bool AktiflikDurumu { get; set; }
    }
}
