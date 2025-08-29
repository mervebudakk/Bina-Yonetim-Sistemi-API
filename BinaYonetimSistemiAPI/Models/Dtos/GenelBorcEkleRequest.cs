using System;

namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class GenelBorcEkleRequest
    {
        public int TurId { get; set; }
        public decimal ToplamTutar { get; set; }
        public DateOnly? SonOdemeTarihi { get; set; }
        public int? ApartmanId { get; set; } 
    }
}