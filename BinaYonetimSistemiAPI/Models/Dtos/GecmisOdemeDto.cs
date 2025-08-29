using System;

namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class GecmisOdemeDto
    {
        public int MakbuzId { get; set; }
        public decimal OdemeTutari { get; set; }
        public string? OdemeDurumu { get; set; }
        public DateTime? OdemeTarihi { get; set; }
        public string? BorcTuruAd { get; set; }
        public string? DosyaYolu { get; set; }

        // Sadece yönetici görünümü için
        public string? KullaniciAdSoyad { get; set; }
        public string? DaireNo { get; set; }
    }
}