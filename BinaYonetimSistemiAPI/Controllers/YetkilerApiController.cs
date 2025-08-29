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
using BinaYonetimSistemiAPI.Models.Dtos;

namespace BinaYonetimSistemiAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class YetkilerApiController : ControllerBase
    {
        private readonly BinaYonetimContext _context;
        public YetkilerApiController(BinaYonetimContext context)
        {
            _context = context;
        }

        // GET: api/YetkilerApi
        [HttpGet]
        [Authorize(Policy = Permissions.YetkiEkleme)]
        public async Task<ActionResult<IEnumerable<Yetkiler>>> GetYetkilers()
        {
            return await _context.Yetkilers.ToListAsync();
        }

        // GET: api/YetkilerApi/5
        [HttpGet("{id}")]
        [Authorize(Policy = Permissions.YetkiEkleme)]
        public async Task<ActionResult<Yetkiler>> GetYetkiler(int id)
        {
            var yetkiler = await _context.Yetkilers.FindAsync(id);
            if (yetkiler == null)
            {
                return NotFound();
            }
            return yetkiler;
        }

        // PUT: api/YetkilerApi/5
        [HttpPut("{id}")]
        [Authorize(Policy = Permissions.YetkiEkleme)]
        public async Task<IActionResult> PutYetkiler(int id, Yetkiler yetkiler)
        {
            if (id != yetkiler.YetkiId)
            {
                return BadRequest();
            }
            _context.Entry(yetkiler).State = EntityState.Modified;
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!YetkilerExists(id))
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

        [HttpPost]
        [Authorize(Policy = Permissions.YetkiEkleme)]
        public async Task<ActionResult<Yetkiler>> PostYetkiler([FromBody] YetkiEkleRequest request)
        {
            // DTO kullanarak güvenli ekleme
            var yetkiler = new Yetkiler
            {
                Ad = request.Ad,
                Aciklama = request.Aciklama,
                SistemId = request.SistemId,
                AktiflikDurumu = true,
                InsertDate = DateTime.UtcNow
            };
            _context.Yetkilers.Add(yetkiler);
            await _context.SaveChangesAsync();
            return CreatedAtAction("GetYetkiler", new { id = yetkiler.YetkiId }, yetkiler);
        }

        // Yetki durumu değiştirme endpoint'i
        [HttpPut("durum-guncelle/{id}")]
        [Authorize(Policy = Permissions.YetkiEkleme)]
        public async Task<IActionResult> TogglePermissionStatus(int id)
        {
            var yetkiler = await _context.Yetkilers.FindAsync(id);
            if (yetkiler == null)
            {
                return NotFound(new { error = "Yetki bulunamadı." });
            }

            // Eğer yetki aktiften pasife alınmak isteniyorsa, rol kontrolü yap
            if (yetkiler.AktiflikDurumu)
            {
                // Bu yetkiye sahip aktif rol sayısını kontrol et
                var roleCount = await _context.RolYetkileris
                    .Where(ry => ry.YetkiId == id && ry.AktiflikDurumu == true)
                    .CountAsync();

                if (roleCount > 0)
                {
                    return BadRequest(new
                    {
                        error = $"Bu yetkiye sahip {roleCount} aktif rol bulunmaktadır. Önce bu rollerin yetkilerini kaldırın.",
                        roleCount = roleCount
                    });
                }
            }

            // Durum değiştirme işlemi
            yetkiler.AktiflikDurumu = !yetkiler.AktiflikDurumu;
            yetkiler.UpdateDate = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new
                {
                    message = $"Yetki '{yetkiler.Ad}' {(yetkiler.AktiflikDurumu ? "aktif" : "pasif")} duruma getirildi.",
                    status = yetkiler.AktiflikDurumu ? "aktif" : "pasif"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Yetki durumu güncellenirken bir hata oluştu.", details = ex.Message });
            }
        }

        // DELETE: api/YetkilerApi/5
        [HttpDelete("{id}")]
        [Authorize(Policy = Permissions.YetkiSilme)]
        public async Task<IActionResult> DeleteYetkiler(int id)
        {
            var yetkiler = await _context.Yetkilers.FindAsync(id);
            if (yetkiler == null)
            {
                return NotFound(new { error = "Yetki bulunamadı." });
            }

            // Bu yetkiye sahip rol sayısını kontrol et (aktif veya pasif fark etmez)
            var roleCount = await _context.RolYetkileris
                .Where(ry => ry.YetkiId == id)
                .CountAsync();

            if (roleCount > 0)
            {
                return BadRequest(new
                {
                    error = $"Bu yetkiye sahip {roleCount} rol bulunmaktadır. Önce bu rollerin yetkilerini kaldırın.",
                    roleCount = roleCount
                });
            }

            try
            {
                _context.Yetkilers.Remove(yetkiler);
                await _context.SaveChangesAsync();
                return Ok(new { message = "Yetki başarıyla silindi." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Yetki silinirken bir hata oluştu.", details = ex.Message });
            }
        }

        // Yardımcı metod: Belirli bir yetkiye sahip rol sayısını döndürür
        [HttpGet("rol-sayisi/{id}")]
        [Authorize(Policy = Permissions.YetkiEkleme)]
        public async Task<ActionResult<int>> GetRoleCountByPermission(int id)
        {
            var count = await _context.RolYetkileris
                .Where(ry => ry.YetkiId == id && ry.AktiflikDurumu == true)
                .CountAsync();

            return Ok(new { permissionId = id, roleCount = count });
        }

        private bool YetkilerExists(int id)
        {
            return _context.Yetkilers.Any(e => e.YetkiId == id);
        }
    }
}