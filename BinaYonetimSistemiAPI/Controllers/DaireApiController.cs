using BinaYonetimSistemiAPI.Authorization;
using BinaYonetimSistemiAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace BinaYonetimSistemiAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DaireApiController : ControllerBase
    {
        private readonly BinaYonetimContext _context;

        public DaireApiController(BinaYonetimContext context)
        {
            _context = context;
        }

        private int? GetUserId()
        {
            var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                      ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(sub, out var id) ? id : (int?)null;
        }

        [HttpGet("tum-daireler")]
        [Authorize(Policy = Permissions.TumDaireleriGoruntuleme)] 
        public async Task<IActionResult> GetAllApartments()
        {
            var callerId = GetUserId();
            if (callerId is null) return Unauthorized();

            var caller = await _context.Kullanicis
                .Include(k => k.KullaniciRolleris).ThenInclude(kr => kr.Rol)
                .Include(k => k.Daire)
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.KullaniciId == callerId);

            if (caller == null) return Forbid();

            var isCallerAdmin = caller.KullaniciRolleris.Any(kr => kr.Rol.RolTuru == "admin");

            var query = _context.Daires.Include(d => d.Kullanicis).AsNoTracking();

            if (!isCallerAdmin) 
            {
                if (caller.Daire == null) return BadRequest(new { error = "Yöneticinin apartman bilgisi bulunamadı." });
                var managerApartmentId = caller.Daire.ApartmanId;
                query = query.Where(d => d.ApartmanId == managerApartmentId);
            }

            var daireler = await query
                .Select(d => new
                {
                    d.DaireId,
                    d.DaireNo,
                    d.ApartmanId,
                    ApartmanNo = d.Apartman.ApartmanNo, 
                    d.DolulukDurumu,
                    AktifKullanici = d.Kullanicis
                        .Where(k => k.AktiflikDurumu == true)
                        .Select(k => $"{k.Ad} {k.Soyad}")
                        .FirstOrDefault()
                })
                .ToListAsync();

            return Ok(daireler);
        }

        [HttpGet("{id}/detay")]
        [Authorize(Policy = Permissions.DaireDetaylariniGoruntuleme)]
        public async Task<IActionResult> GetApartmentDetail(int id)
        {
            var daire = await _context.Daires
                .Include(d => d.Kullanicis)
                .Include(d => d.Borclars)
                    .ThenInclude(b => b.Odemelers)
                .FirstOrDefaultAsync(d => d.DaireId == id);

            if (daire == null)
                return NotFound(new { error = "Daire bulunamadı." });

            var detay = new
            {
                daire.DaireId,
                daire.DaireNo,
                daire.ApartmanId,
                daire.AktiflikDurumu,
                daire.DolulukDurumu,
                AktifKullanici = daire.Kullanicis
            .Where(k => k.AktiflikDurumu == true)
            .Select(k => new
            {
                k.KullaniciId,
                k.Ad,
                k.Soyad,
                k.Email,
                k.TelNo
            })
            .FirstOrDefault(),
                Borclar = daire.Borclars.Select(b => new
                {
                    b.BorcId,
                    b.BorcTutari, 
                    b.AktiflikDurumu,
                    OdemeDurumu = _context.Odemelers
                        .Any(o => o.BorcId == b.BorcId && o.OdemeDurumu.ToLower() == "ödendi")
                        ? "Ödendi"
                        : "Ödenmedi",
                    Odemeler = b.Odemelers.Select(o => new
                    {
                        o.OdemeId,
                        o.OdemeTutari,
                        o.OdemeDurumu,
                        Makbuzlar = o.Makbuzlars.Select(m => new
                        {
                            m.MakbuzId,
                            m.Aciklama,
                            m.DogrulamaDurumu,
                            m.InsertDate
                        })
                    })
                })
            };

            return Ok(detay);
        }

    }
}
