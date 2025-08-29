namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class RolYetkiGuncelleRequest
    {
        public int RolId { get; set; }
        public int YetkiId { get; set; }
        public bool AktiflikDurumu { get; set; }
    }
}
