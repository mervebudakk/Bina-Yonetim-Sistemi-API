using BinaYonetimSistemiAPI.Authorization;
using BinaYonetimSistemiAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BinaYonetimSistemiAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RollerApiController : ControllerBase
    {
        private readonly BinaYonetimContext _context;

        public RollerApiController(BinaYonetimContext context)
        {
            _context = context;
        }

        // GET: api/RollerApi
        [HttpGet]
        [Authorize(Policy = Permissions.RolEkleme)]
        public async Task<ActionResult<IEnumerable<Roller>>> GetRollers()
        {
            return await _context.Rollers.ToListAsync();
        }

        // GET: api/RollerApi/5
        [HttpGet("{id}")]
        [Authorize(Policy = Permissions.RolEkleme)]
        public async Task<ActionResult<Roller>> GetRoller(int id)
        {
            var roller = await _context.Rollers.FindAsync(id);

            if (roller == null)
            {
                return NotFound();
            }

            return roller;
        }

        // PUT: api/RollerApi/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        [Authorize(Policy = Permissions.RolEkleme)]
        public async Task<IActionResult> PutRoller(int id, Roller roller)
        {
            if (id != roller.RolId)
            {
                return BadRequest();
            }

            _context.Entry(roller).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!RollerExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        // POST: api/RollerApi
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        [Authorize(Policy = Permissions.RolEkleme)]
        public async Task<ActionResult<Roller>> PostRoller(Roller roller)
        {
            _context.Rollers.Add(roller);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetRoller", new { id = roller.RolId }, roller);
        }

        [HttpPut("durum-guncelle/{id}")]
        [Authorize(Policy = Permissions.RolSilme)]
        public async Task<IActionResult> ToggleRoleStatus(int id)
        {
            var roller = await _context.Rollers.FindAsync(id);
            if (roller == null)
            {
                return NotFound(new { error = "Rol bulunamadı." });
            }

            // Eğer rol aktiften pasife alınmak isteniyorsa, kullanıcı kontrolü yap
            if (roller.AktiflikDurumu) // Aktiften pasife geçiş kontrolü
            {
                // KullaniciRolleri tablosu üzerinden bu role sahip aktif kullanıcı sayısını kontrol et
                var userCount = await _context.KullaniciRolleris // KullaniciRolleri tablo adınız
                    .Join(_context.Kullanicis, // Kullanici tablo adınız
                        kr => kr.KullaniciId, // KullaniciRolleri tablosundaki KullaniciId
                        k => k.KullaniciId,   // Kullanici tablosundaki KullaniciId
                        (kr, k) => new { KullaniciRol = kr, Kullanici = k })
                    .Where(joined => joined.KullaniciRol.RolId == id &&
                                   joined.Kullanici.AktiflikDurumu == true &&
                                   joined.KullaniciRol.AktiflikDurumu == true) // Her iki tabloda da aktif olanlar
                    .CountAsync();

                if (userCount > 0)
                {
                    return BadRequest(new
                    {
                        error = $"Bu role sahip {userCount} aktif kullanıcı bulunmaktadır. Önce bu kullanıcıların rollerini değiştirin veya kullanıcıları pasif yapın.",
                        userCount = userCount
                    });
                }
            }

            // Durum değiştirme işlemi
            roller.AktiflikDurumu = !roller.AktiflikDurumu;
            roller.UpdateDate = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new
                {
                    message = $"Rol '{roller.RolTuru}' {(roller.AktiflikDurumu ? "aktif" : "pasif")} duruma getirildi.",
                    status = roller.AktiflikDurumu ? "aktif" : "pasif"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Rol durumu güncellenirken bir hata oluştu.", details = ex.Message });
            }
        }



        [HttpGet("kullanici-sayisi/{id}")]
        [Authorize(Policy = Permissions.RolEkleme)]
        public async Task<ActionResult<int>> GetUserCountByRole(int id)
        {
            var count = await _context.KullaniciRolleris // KullaniciRolleri tablo adınız
                .Join(_context.Kullanicis, // Kullanici tablo adınız
                    kr => kr.KullaniciId,
                    k => k.KullaniciId,
                    (kr, k) => new { KullaniciRol = kr, Kullanici = k })
                .Where(joined => joined.KullaniciRol.RolId == id &&
                               joined.Kullanici.AktiflikDurumu == true &&
                               joined.KullaniciRol.AktiflikDurumu == true)
                .CountAsync();

            return Ok(new { roleId = id, userCount = count });
        }

        private bool RollerExists(int id)
        {
            return _context.Rollers.Any(e => e.RolId == id);
        }
    }
}
