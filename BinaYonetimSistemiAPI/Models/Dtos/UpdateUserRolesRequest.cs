namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class UpdateUserRolesRequest
    {
        public int KullaniciId { get; set; }
        public List<int> RolIds { get; set; } = new List<int>();
    }
}
