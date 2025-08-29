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
    public class RolYetkileriApiController : ControllerBase
    {
        private readonly BinaYonetimContext _context;

        public RolYetkileriApiController(BinaYonetimContext context)
        {
            _context = context;
        }

        // GET: api/RolYetkileriApi
        [HttpGet]
        [Authorize(Policy = Permissions.RolYetkiAtama)]
        public async Task<ActionResult<IEnumerable<RolYetkileri>>> GetRolYetkileris()
        {
            return await _context.RolYetkileris.ToListAsync();
        }

        // GET: api/RolYetkileriApi/5
        [HttpGet("{id}")]
        [Authorize(Policy = Permissions.RolYetkiAtama)]
        public async Task<ActionResult<RolYetkileri>> GetRolYetkileri(int id)
        {
            var rolYetkileri = await _context.RolYetkileris.FindAsync(id);

            if (rolYetkileri == null)
            {
                return NotFound();
            }

            return rolYetkileri;
        }

        [HttpPut("{yetkiId}/{rolId}")]
        [Authorize(Policy = Permissions.RolYetkiAtama)]
        public async Task<IActionResult> PutRolYetkileri(int yetkiId, int rolId, [FromBody] RolYetkiGuncelleRequest request)
        {
            if (yetkiId != request.YetkiId || rolId != request.RolId)
            {
                return BadRequest(new { error = "ID'ler eşleşmiyor." });
            }

            var rolYetkileri = await _context.RolYetkileris
                .FirstOrDefaultAsync(ry => ry.YetkiId == yetkiId && ry.RolId == rolId);

            if (rolYetkileri == null)
            {
                return NotFound(new { error = "Rol-yetki bağlantısı bulunamadı." });
            }

            rolYetkileri.AktiflikDurumu = request.AktiflikDurumu;
            rolYetkileri.UpdateDate = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new { message = "Rol-yetki bağlantısı güncellendi." });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!RolYetkileriExists(yetkiId, rolId))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
        }

        private bool RolYetkileriExists(int yetkiId, int rolId)
        {
            return _context.RolYetkileris.Any(e => e.YetkiId == yetkiId && e.RolId == rolId);
        }

        [HttpPost]
        [Authorize(Policy = Permissions.RolYetkiAtama)]
        public async Task<ActionResult<RolYetkileri>> PostRolYetkileri([FromBody] RolYetkiAtamaRequest request)
        {
            try
            {
                // Rol ve Yetki var mı kontrol et
                var rol = await _context.Rollers.FindAsync(request.RolId);
                if (rol == null || !rol.AktiflikDurumu)
                {
                    return BadRequest(new { error = "Geçersiz rol ID'si." });
                }

                var yetki = await _context.Yetkilers.FindAsync(request.YetkiId);
                if (yetki == null || !yetki.AktiflikDurumu)
                {
                    return BadRequest(new { error = "Geçersiz yetki ID'si." });
                }

                // Önce mevcut bağlantıyı kontrol et (aktif veya pasif)
                var mevcutBaglanti = await _context.RolYetkileris
                    .FirstOrDefaultAsync(ry => ry.RolId == request.RolId && ry.YetkiId == request.YetkiId);

                if (mevcutBaglanti != null)
                {
                    if (mevcutBaglanti.AktiflikDurumu == true)
                    {
                        // Zaten aktif
                        return BadRequest(new { error = "Bu rol-yetki bağlantısı zaten aktif durumda." });
                    }
                    else
                    {
                        // Pasif kayıt var, aktif yap
                        mevcutBaglanti.AktiflikDurumu = true;
                        mevcutBaglanti.UpdateDate = DateTime.UtcNow;
                        // UpdateUser da eklenebilir

                        await _context.SaveChangesAsync();

                        return Ok(new
                        {
                            message = "Rol-yetki bağlantısı aktif duruma getirildi.",
                            rolId = request.RolId,
                            yetkiId = request.YetkiId,
                            rolAdi = rol.RolTuru,
                            yetkiAdi = yetki.Ad,
                            isReactivated = true
                        });
                    }
                }
                else
                {
                    // Hiç kayıt yok, yeni oluştur
                    var rolYetkileri = new RolYetkileri
                    {
                        RolId = request.RolId,
                        YetkiId = request.YetkiId,
                        AktiflikDurumu = true,
                        InsertDate = DateTime.UtcNow
                    };

                    _context.RolYetkileris.Add(rolYetkileri);
                    await _context.SaveChangesAsync();

                    return Ok(new
                    {
                        message = "Rol-yetki bağlantısı başarıyla oluşturuldu.",
                        rolId = request.RolId,
                        yetkiId = request.YetkiId,
                        rolAdi = rol.RolTuru,
                        yetkiAdi = yetki.Ad,
                        isReactivated = false
                    });
                }
            }
            catch (DbUpdateException ex)
            {
                return StatusCode(500, new { error = "Veritabanı hatası: " + ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Beklenmeyen hata: " + ex.Message });
            }
        }


        [HttpDelete("rol/{rolId}/yetki/{yetkiId}")]
        [Authorize(Policy = Permissions.RolYetkiSilme)]
        public async Task<IActionResult> DeleteRolYetkiByCompositeKey(int rolId, int yetkiId)
        {
            try
            {
                var rolYetkileri = await _context.RolYetkileris
                    .FirstOrDefaultAsync(ry => ry.RolId == rolId && ry.YetkiId == yetkiId);

                if (rolYetkileri == null)
                {
                    return NotFound(new { error = "Rol-yetki bağlantısı bulunamadı." });
                }

                _context.RolYetkileris.Remove(rolYetkileri);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Rol-yetki bağlantısı başarıyla kaldırıldı." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Silme işlemi sırasında hata oluştu: " + ex.Message });
            }
        }

        private bool RolYetkileriExists(int id)
        {
            return _context.RolYetkileris.Any(e => e.YetkiId == id);
        }
    }
}
