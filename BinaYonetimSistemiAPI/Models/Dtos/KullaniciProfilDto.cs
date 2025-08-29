namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class KullaniciProfilDto
    {
        public int KullaniciId { get; set; }
        public string Tc { get; set; } = "";
        public string Ad { get; set; } = "";
        public string Soyad { get; set; } = "";
        public string? Email { get; set; }
        public string? TelNo { get; set; }
        public int DaireId { get; set; }
        public DateTime? InsertDate { get; set; }
    }
}
