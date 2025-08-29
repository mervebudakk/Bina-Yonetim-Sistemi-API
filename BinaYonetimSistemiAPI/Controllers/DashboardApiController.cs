using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BinaYonetimSistemiAPI.Models;
using BinaYonetimSistemiAPI.Models.Dtos;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace BinaYonetimSistemiAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DashboardApiController : ControllerBase
    {
        private readonly BinaYonetimContext _context;
        public DashboardApiController(BinaYonetimContext context) => _context = context;

        private int? GetUserId()
        {
            var sub = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(sub, out var id) ? id : null;
        }


        [HttpGet]
        public async Task<IActionResult> GetDashboardData()
        {
            var userId = GetUserId();
            if (userId is null) return Unauthorized();

            var user = await _context.Kullanicis
                .Include(k => k.KullaniciRolleris).ThenInclude(kr => kr.Rol)
                .Include(k => k.Daire)
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.KullaniciId == userId);

            if (user == null) return Forbid();

            var roles = user.KullaniciRolleris.Select(kr => kr.Rol.RolTuru).ToList();
            var isAdmin = roles.Contains("admin");
            var isManager = roles.Contains("Bina Yöneticisi");

            var today = DateTime.UtcNow; 
            var ayinBasi = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var ayinSonu = ayinBasi.AddMonths(1).AddDays(-1);

            var dashboardData = new DashboardDto();

            if (isAdmin)
            {
                // ADMİN İÇİN ÖZEL DASHBOARD - Sadece sistem geneli bilgiler

                // Tüm sistemdeki aktif kullanıcı sayısı
                dashboardData.ToplamAktifSakin = await _context.Kullanicis
                    .Where(k => k.AktiflikDurumu == true)
                    .CountAsync();

                // Tüm sistemdeki onay bekleyen dekont sayısı
                dashboardData.OnaylanacakToplamDekont = await _context.Makbuzlars
                    .CountAsync(m => m.DogrulamaDurumu == false && m.AktiflikDurumu == true);

                // Sistem geneli mali durum (tüm apartmanlar)
                var aylikBorclar = _context.Borclars
                    .Where(b => b.AktiflikDurumu == true &&
                                b.InsertDate >= ayinBasi && b.InsertDate <= ayinSonu);

                dashboardData.YonetimdekiToplamBorc = await aylikBorclar.SumAsync(b => (decimal?)b.BorcTutari) ?? 0;

                dashboardData.YonetimdekiOdenenTutar = await _context.Odemelers
                    .Where(o => aylikBorclar.Any(b => b.BorcId == o.BorcId) &&
                               o.AktiflikDurumu == true && o.OdemeDurumu == "ödendi")
                    .SumAsync(o => (decimal?)o.OdemeTutari) ?? 0;

                dashboardData.YonetimdekiKalanTutar = dashboardData.YonetimdekiToplamBorc - dashboardData.YonetimdekiOdenenTutar;

                // Admin'in kişisel borç bilgileri YOK!
                dashboardData.AylikToplamBorc = null;
                dashboardData.AylikOdenenTutar = null;
                dashboardData.AylikKalanBorc = null;
                dashboardData.OnayBekleyenDekontSayisi = 0; // Admin'in kendi dekontu yok
            }

            else if (isManager)
            {
                var dairelerQuery = _context.Daires.AsQueryable();
                if (!roles.Contains("admin"))
                {
                    if (user.Daire != null)
                    {
                        dairelerQuery = dairelerQuery.Where(d => d.ApartmanId == user.Daire.ApartmanId);
                    }
                }

                var daireIdleri = await dairelerQuery.Select(d => d.DaireId).ToListAsync();

                var aylikBorclar = _context.Borclars
            .Where(b => daireIdleri.Contains(b.DaireId) &&
                        b.AktiflikDurumu == true &&
                        b.InsertDate >= ayinBasi && b.InsertDate <= ayinSonu);

                dashboardData.YonetimdekiToplamBorc = await aylikBorclar.SumAsync(b => (decimal?)b.BorcTutari) ?? 0;

                dashboardData.YonetimdekiOdenenTutar = await _context.Odemelers
                    .Where(o => aylikBorclar.Any(b => b.BorcId == o.BorcId) && o.AktiflikDurumu == true && o.OdemeDurumu == "ödendi")
                    .SumAsync(o => (decimal?)o.OdemeTutari) ?? 0;

                dashboardData.YonetimdekiKalanTutar = dashboardData.YonetimdekiToplamBorc - dashboardData.YonetimdekiOdenenTutar;

                dashboardData.OnaylanacakToplamDekont = await _context.Makbuzlars
                    .CountAsync(m => daireIdleri.Contains(m.Odeme.Borc.DaireId) && m.DogrulamaDurumu == false && m.AktiflikDurumu == true);

                dashboardData.ToplamAktifSakin = await _context.Kullanicis
                    .CountAsync(k => daireIdleri.Contains(k.DaireId) && k.AktiflikDurumu);

            }
            else // Sakin ise
            {
                if (user.DaireId == null) return BadRequest(new { error = "Sakinin daire bilgisi bulunamadı." });
                var userDaireId = user.DaireId;

                dashboardData.AylikToplamBorc = await _context.Borclars
                    .Where(b => b.DaireId == userDaireId && b.AktiflikDurumu == true && b.InsertDate >= ayinBasi && b.InsertDate <= ayinSonu)
                    .SumAsync(b => (decimal?)b.BorcTutari) ?? 0;

                dashboardData.AylikOdenenTutar = await _context.Odemelers
                    .Where(o => o.Borc.DaireId == userDaireId && o.AktiflikDurumu == true && o.OdemeDurumu == "ödendi" && o.InsertDate >= ayinBasi && o.InsertDate <= ayinSonu)
                    .SumAsync(o => (decimal?)o.OdemeTutari) ?? 0;

                dashboardData.AylikKalanBorc = dashboardData.AylikToplamBorc - dashboardData.AylikOdenenTutar;

                dashboardData.OnayBekleyenDekontSayisi = await _context.Odemelers
                    .CountAsync(o => o.Borc.DaireId == userDaireId && o.AktiflikDurumu && o.OdemeDurumu == "beklemede");
            }

            return Ok(dashboardData);
        }
    }
}   