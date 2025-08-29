// Models/Dtos/KullaniciEkleRequest.cs
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class KullaniciEkleRequest
    {
        [Required]
        public string Tc { get; set; } = "";
        [Required]
        public string Ad { get; set; } = "";
        [Required]
        public string Soyad { get; set; } = "";
        public string? Email { get; set; }
        public string? TelNo { get; set; }
        [Required]
        public string Sifre { get; set; } = "";
        [Required]
        public int DaireId { get; set; }

        // Sadece Admin tarafından kullanılacak
        public List<int>? RolIds { get; set; }
    }
}