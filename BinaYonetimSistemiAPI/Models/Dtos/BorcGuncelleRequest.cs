using System;

namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class BorcGuncelleRequest
    {
        public int TurId { get; set; }
        public decimal BorcTutari { get; set; }
        public DateOnly? SonOdemeTarihi { get; set; }
    }
}