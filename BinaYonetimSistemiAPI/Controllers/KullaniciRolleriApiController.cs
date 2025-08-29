using BinaYonetimSistemiAPI.Authorization;
using BinaYonetimSistemiAPI.Models;
using BinaYonetimSistemiAPI.Models.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace BinaYonetimSistemiAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // tüm uçlar JWT ister
    public class KullaniciRolleriApiController : ControllerBase
    {
        private readonly BinaYonetimContext _context;
        public KullaniciRolleriApiController(BinaYonetimContext context) => _context = context;

        // KullaniciRolleriApiController.cs içinde en üstteki sabitler
        private const string Role_Admin = "admin";
        private const string Role_Yonetici = "Bina Yöneticisi";
        private const string Role_Sakin = "Apartman Sakini";


        // JWT'den userId çek
        private int? GetUserId()
        {
            var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                      ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(sub, out var id) ? id : (int?)null;
        }

        // Kullanıcının aktif rol adlarını çek
        private async Task<List<string>> GetActiveRoleNamesAsync(int kullaniciId)
        {
            return await _context.KullaniciRolleris
                .Where(x => x.KullaniciId == kullaniciId && x.AktiflikDurumu == true)
                .Select(x => x.Rol.RolTuru)
                .ToListAsync();
        }

        // Yardımcı: RolId bul
        private async Task<Roller?> FindRoleByNameAsync(string rolTuru)
        {
            return await _context.Rollers.FirstOrDefaultAsync(r =>
                r.AktiflikDurumu == true && r.RolTuru == rolTuru);
        }

        // Yardımcı: İki kullanıcının aynı apartmanda olup olmadığını kontrol et
        private async Task<bool> SameApartmentAsync(int userAId, int userBId)
        {
            var pair = await _context.Kullanicis
                .Where(k => k.KullaniciId == userAId || k.KullaniciId == userBId)
                .Select(k => new { k.KullaniciId, k.Daire.ApartmanId })
                .ToListAsync();

            var a = pair.FirstOrDefault(p => p.KullaniciId == userAId)?.ApartmanId;
            var b = pair.FirstOrDefault(p => p.KullaniciId == userBId)?.ApartmanId;

            return a.HasValue && b.HasValue && a.Value == b.Value;
        }

        // ---------------------------
        // 1) Listeleme (opsiyonel)
        // ---------------------------
        [HttpGet("kullanici/{kullaniciId:int}")]
        public async Task<IActionResult> ListUserRoles(int kullaniciId)
        {
            var list = await _context.KullaniciRolleris
                .Where(kr => kr.KullaniciId == kullaniciId && kr.AktiflikDurumu == true)
                .Select(kr => new
                {
                    kr.KullaniciId,
                    kr.RolId,
                    Rol = kr.Rol.RolTuru,
                    kr.InsertDate,
                    kr.UpdateDate
                })
                .ToListAsync();

            return Ok(list);
        }

        // ---------------------------
        // 2) Rol Atama
        // ---------------------------
        public class AssignRoleRequest
        {
            public int KullaniciId { get; set; }
            public string RolTuru { get; set; } = "";
        }

        [HttpPost("rol-ata")]
        [Authorize(Policy = Permissions.KullaniciyaRolAtama)]
        public async Task<IActionResult> AssignRole([FromBody] AssignRoleRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.RolTuru))
                return BadRequest(new { error = "RolTuru boş olamaz." });

            var callerId = GetUserId();
            if (callerId is null) return Unauthorized();

            // Arayanın rolleri (sadece isimleri al)
            var callerRoles = await _context.KullaniciRolleris
                .Where(kr => kr.KullaniciId == callerId && kr.AktiflikDurumu == true)
                .Join(_context.Rollers, kr => kr.RolId, r => r.RolId, (kr, r) => r.RolTuru)
                .ToListAsync();

            bool isAdmin = callerRoles.Contains("admin") || callerRoles.Contains("Admin");
            bool isManager = callerRoles.Contains("Bina Yöneticisi");

            // Atanacak rol (yalnızca gerekli alanlar)
            var role = await _context.Rollers
                .Where(r => r.AktiflikDurumu == true && r.RolTuru == req.RolTuru)
                .Select(r => new { r.RolId, r.RolTuru })
                .FirstOrDefaultAsync();

            if (role is null)
                return NotFound(new { error = "Rol bulunamadı." });

            // Hedef kullanıcı (yalnızca gerekli alanlar)
            var target = await _context.Kullanicis
                .Where(k => k.KullaniciId == req.KullaniciId && k.AktiflikDurumu == true)
                .Select(k => new { k.KullaniciId, AptId = k.Daire.ApartmanId })
                .FirstOrDefaultAsync();

            if (target is null)
                return NotFound(new { error = "Hedef kullanıcı bulunamadı." });

            // Arayan kullanıcı (yalnızca gerekli alanlar)
            var callerInfo = await _context.Kullanicis
                .Where(k => k.KullaniciId == callerId && k.AktiflikDurumu == true)
                .Select(k => new { k.KullaniciId, AptId = k.Daire.ApartmanId })
                .FirstOrDefaultAsync();

            if (callerInfo is null) return Unauthorized();

            // --- İş kuralları ---
            if (!isAdmin)
            {
                if (!isManager)
                    return Forbid();

                // Yönetici yalnızca "Bina Yöneticisi" atayabilir
                if (role.RolTuru != "Bina Yöneticisi")
                    return BadRequest(new { error = "Yönetici yalnızca 'Bina Yöneticisi' rolünü atayabilir." });

                // Yönetici yalnızca kendi apartmanındaki kullanıcıya atayabilir
                if (callerInfo.AptId != target.AptId)
                    return BadRequest(new { error = "Kendi apartmanınız dışındaki kullanıcıya rol atayamazsınız." });
            }

            // Zaten bu rol var mı (aktif)?
            var already = await _context.KullaniciRolleris
                .AnyAsync(x => x.KullaniciId == target.KullaniciId &&
                               x.RolId == role.RolId &&
                               x.AktiflikDurumu == true);
            if (already)
                return BadRequest(new { error = "Kullanıcıda bu rol zaten mevcut." });

            // Ekle
            _context.KullaniciRolleris.Add(new KullaniciRolleri
            {
                KullaniciId = target.KullaniciId,
                RolId = role.RolId,
                AktiflikDurumu = true,
                InsertDate = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return Ok(new { message = "Rol atandı." });
        }




        // ---------------------------
        // 3) Rol Silme (soft)
        // ---------------------------
        public class RemoveRoleRequest
        {
            public int KullaniciId { get; set; }
            public string RolTuru { get; set; } = "";
        }

        [HttpDelete("rol-sil")]
        [Authorize(Policy = Permissions.KullanicidanRolSilme)]
        public async Task<IActionResult> RemoveRole([FromBody] RemoveRoleRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.RolTuru))
                return BadRequest(new { error = "RolTuru boş olamaz." });

            var callerId = GetUserId();
            if (callerId is null) return Unauthorized();

            var callerRoles = await GetActiveRoleNamesAsync(callerId.Value);
            bool isAdmin = callerRoles.Contains(Role_Admin);
            bool isManager = callerRoles.Contains(Role_Yonetici);

            var target = await _context.Kullanicis
                .FirstOrDefaultAsync(k => k.KullaniciId == req.KullaniciId && k.AktiflikDurumu == true);
            if (target is null)
                return NotFound(new { error = "Hedef kullanıcı bulunamadı." });

            var role = await FindRoleByNameAsync(req.RolTuru);
            if (role is null)
                return NotFound(new { error = "Rol bulunamadı." });

            // Silinecek kayıt
            var link = await _context.KullaniciRolleris
                .FirstOrDefaultAsync(x => x.KullaniciId == target.KullaniciId &&
                                          x.RolId == role.RolId &&
                                          x.AktiflikDurumu == true);
            if (link is null)
                return NotFound(new { error = "Kullanıcıda bu rol aktif değil." });

            // --- İş kuralları ---
            if (!isAdmin)
            {
                if (!isManager)
                    return Forbid();

                // Yönetici yalnızca KENDİSİNDEN "Yönetici" rolünü kaldırabilir
                if (!(callerId.Value == target.KullaniciId && req.RolTuru == Role_Yonetici))
                    return BadRequest(new { error = "Yönetici, yalnızca kendi 'Yönetici' rolünü kaldırabilir." });
            }

            // Soft delete
            link.AktiflikDurumu = false;
            link.UpdateDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Rol kaldırıldı." });
        }

        // ---------------------------
        // 4) Yöneticilik Devret (Atomik)
        // ---------------------------
        public class YoneticilikDevretRequest
        {
            public int HedefKullaniciId { get; set; }
        }

        [HttpPost("yoneticilik-devret")]
        [Authorize(Policy = Permissions.KullaniciyaRolAtama)] // kapı: rol atama yetkisi
        public async Task<IActionResult> DevretYonetici([FromBody] YoneticilikDevretRequest req)
        {
            var callerId = GetUserId();
            if (callerId is null) return Unauthorized();

            var callerRoles = await GetActiveRoleNamesAsync(callerId.Value);
            bool isAdmin = callerRoles.Contains(Role_Admin);
            bool isManager = callerRoles.Contains(Role_Yonetici);

            // Hedef kullanıcı
            var target = await _context.Kullanicis
                .FirstOrDefaultAsync(k => k.KullaniciId == req.HedefKullaniciId && k.AktiflikDurumu == true);
            if (target is null)
                return NotFound(new { error = "Hedef kullanıcı bulunamadı." });

            // Rol nesnesi
            var managerRole = await FindRoleByNameAsync(Role_Yonetici);
            if (managerRole is null)
                return BadRequest(new { error = "'Yönetici' rolü sistemde bulunamadı." });

            // İş kuralları (Admin dışındaki yöneticiler için)
            if (!isAdmin)
            {
                if (!isManager)
                    return Forbid();

                // Yalnızca aynı apartmandaki sakine devredebilir
                var sameApt = await SameApartmentAsync(callerId.Value, target.KullaniciId);
                if (!sameApt)
                    return BadRequest(new { error = "Yöneticilik yalnızca aynı apartmandaki sakine devredilebilir." });
            }

            // Hedef zaten yönetici mi?
            var targetIsManager = await _context.KullaniciRolleris
                .AnyAsync(x => x.KullaniciId == target.KullaniciId &&
                               x.RolId == managerRole.RolId &&
                               x.AktiflikDurumu == true);
            if (targetIsManager)
                return BadRequest(new { error = "Hedef kullanıcı zaten yönetici." });

            await using var tx = await _context.Database.BeginTransactionAsync();

            // 1) Hedefe 'Yönetici' rolünü ekle
            _context.KullaniciRolleris.Add(new KullaniciRolleri
            {
                KullaniciId = target.KullaniciId,
                RolId = managerRole.RolId,
                AktiflikDurumu = true,
                InsertDate = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            // 2) Yönetici devri yapan kişi admin değilse, kendisinden 'Yönetici' rolünü kaldır
            if (!isAdmin)
            {
                var callerLink = await _context.KullaniciRolleris
                    .FirstOrDefaultAsync(x => x.KullaniciId == callerId.Value &&
                                              x.RolId == managerRole.RolId &&
                                              x.AktiflikDurumu == true);
                if (callerLink != null)
                {
                    callerLink.AktiflikDurumu = false; // soft
                    callerLink.UpdateDate = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }
            }

            await tx.CommitAsync();
            return Ok(new { message = "Yöneticilik devredildi." });
        }

        // ---------------------------
        // 4) Rol Güncelleme (Toplu)
        // ---------------------------
        [HttpPut("rolleri-guncelle")]
        [Authorize(Policy = Permissions.KullaniciyaRolAtama)] // Rol atama ile aynı yetkiyi kullanabiliriz.
        public async Task<IActionResult> UpdateRoles([FromBody] UpdateUserRolesRequest req)
        {
            // --- Doğrulama Adımları ---
            var callerId = GetUserId();
            if (callerId is null) return Unauthorized();

            // Hedef kullanıcı var mı ve aktif mi?
            var targetUser = await _context.Kullanicis
                .FirstOrDefaultAsync(u => u.KullaniciId == req.KullaniciId && u.AktiflikDurumu);

            if (targetUser == null)
                return NotFound(new { error = "Güncellenecek kullanıcı bulunamadı veya aktif değil." });

            // Admin mi? (Admin her şeyi yapabilir)
            var isCallerAdmin = User.IsInRole(Role_Admin);

            // Admin değilse, ek iş kuralları (isteğe bağlı, yöneticiler için)
            if (!isCallerAdmin)
            {
                // Örnek: Yönetici sadece kendi apartmanındaki sakinlerin rolünü değiştirebilir.
                var isManager = User.IsInRole(Role_Yonetici);
                if (!isManager) return Forbid(); // Yönetici değilse yasakla

                var sameApt = await SameApartmentAsync(callerId.Value, targetUser.KullaniciId);
                if (!sameApt)
                    return BadRequest(new { error = "Yalnızca kendi apartmanınızdaki kullanıcıların rollerini güncelleyebilirsiniz." });
            }

            // --- Güncelleme Mantığı ---
            await using var tx = await _context.Database.BeginTransactionAsync();

            // 1. Kullanıcının veritabanındaki TÜM rollerini (aktif/pasif fark etmez) bul.
            var mevcutRoller = await _context.KullaniciRolleris
                .Where(kr => kr.KullaniciId == req.KullaniciId)
                .ToListAsync();

            // 2. Artık atanmayacak olanları pasife al.
            // Veritabanında var ama yeni listede YOK ise, pasif yap.
            foreach (var rol in mevcutRoller.Where(r => !req.RolIds.Contains(r.RolId)))
            {
                if (rol.AktiflikDurumu) // Sadece zaten aktif olanları güncelle
                {
                    rol.AktiflikDurumu = false;
                    rol.UpdateDate = DateTime.UtcNow;
                }
            }

            // 3. Yeni atanacak olanları ekle veya mevcutsa aktife çek.
            // Yeni listede VAR ise, aktif olduğundan emin ol.
            foreach (var rolId in req.RolIds)
            {
                var mevcutRol = mevcutRoller.FirstOrDefault(r => r.RolId == rolId);
                if (mevcutRol != null) // Rol zaten varsa
                {
                    if (!mevcutRol.AktiflikDurumu) // Pasif ise aktife çek
                    {
                        mevcutRol.AktiflikDurumu = true;
                        mevcutRol.UpdateDate = DateTime.UtcNow;
                    }
                }
                else // Rol daha önce hiç atanmamışsa, yeni kayıt oluştur.
                {
                    _context.KullaniciRolleris.Add(new KullaniciRolleri
                    {
                        KullaniciId = req.KullaniciId,
                        RolId = rolId,
                        AktiflikDurumu = true,
                        InsertDate = DateTime.UtcNow
                    });
                }
            }

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            return Ok(new { message = "Kullanıcı rolleri başarıyla güncellendi." });
        }
    }
}
