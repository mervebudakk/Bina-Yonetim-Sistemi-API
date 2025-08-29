using System;

namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class MakbuzOnayDto
    {
        public int MakbuzId { get; set; }
        public decimal OdemeTutari { get; set; }
        public DateTime InsertDate { get; set; }
        public string? KullaniciAdSoyad { get; set; }
        public string? DaireNo { get; set; }
        public string? DosyaYolu { get; set; }
        public bool DogrulamaDurumu { get; set; }
    }
}