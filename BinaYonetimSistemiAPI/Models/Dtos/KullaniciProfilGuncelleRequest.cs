namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class KullaniciProfilGuncelleRequest
    {
        public string? Ad { get; set; }
        public string? Soyad { get; set; }
        public string? Email { get; set; }
        public string? TelNo { get; set; }
        public string? Tc { get; set; }
        public string? MevcutSifre { get; set; }
        public string? YeniSifre { get; set; }
    }
}
