using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BinaYonetimSistemiAPI.Authorization;
using BinaYonetimSistemiAPI.Helpers;
using BinaYonetimSistemiAPI.Models;
using BinaYonetimSistemiAPI.Models.Dtos;

namespace BinaYonetimSistemiAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class KullaniciApiController : ControllerBase
    {
        private readonly BinaYonetimContext _context;
        public KullaniciApiController(BinaYonetimContext context) => _context = context;

        // GET: api/KullaniciApi
        // KullaniciApiController.cs

        [HttpGet]
        [Authorize(Policy = Permissions.YeniKullaniciEkleme)]
        public async Task<IActionResult> GetAll()
        {
            // 1. İstek yapan kullanıcının kimliğini al
            var callerId = GetUserId();
            if (callerId is null)
            {
                return Unauthorized();
            }

            // 2. İstek yapan kullanıcının rollerini ve apartmanını öğren
            var caller = await _context.Kullanicis
                .Include(k => k.KullaniciRolleris)
                .ThenInclude(kr => kr.Rol)
                .Include(k => k.Daire)
                .FirstOrDefaultAsync(k => k.KullaniciId == callerId);

            if (caller == null)
            {
                return Forbid();
            }

            var callerRoleNames = caller.KullaniciRolleris.Select(kr => kr.Rol.RolTuru).ToList();
            var isCallerAdmin = callerRoleNames.Contains("admin");

            // 3. Sorguyu rollerine göre filtrele
            // --- DEĞİŞİKLİK BURADA ---
            // Sorguya başlarken SADECE AKTİF KULLANICILARI alıyoruz.
            IQueryable<Kullanici> query = _context.Kullanicis.AsNoTracking().Where(k => k.AktiflikDurumu);

            if (isCallerAdmin)
            {
                // Admin ise ek bir filtreye gerek yok (zaten sadece aktifler geliyor)
            }
            else // Admin değilse, Bina Yöneticisidir
            {
                if (caller.Daire == null)
                {
                    return BadRequest(new { error = "Yöneticinin apartman bilgisi bulunamadı." });
                }

                var managerApartmanId = caller.Daire.ApartmanId;

                // Sadece yöneticinin kendi apartmanındaki ve 'Apartman Sakini' rolüne sahip kullanıcıları getir.
                query = query.Where(u => u.Daire.ApartmanId == managerApartmanId &&
                                         u.KullaniciRolleris.Any(kr => kr.Rol.RolTuru == "Apartman Sakini"));
            }

            // 4. Sonucu istenen formatta seç ve gönder
            var users = await query
                .Select(x => new
                {
                    x.KullaniciId,
                    x.Ad,
                    x.Soyad,
                    x.Tc,
                    x.Email,
                    x.TelNo,
                    x.DaireId,
                    x.InsertDate
                })
                .ToListAsync();

            return Ok(users);
        }

        // PUT: api/KullaniciApi/KullaniciGuncelle/5
        [HttpPut("KullaniciGuncelle/{id:int}")]
        [Authorize(Policy = Permissions.KullaniciGuncelleme)]
        public async Task<IActionResult> PutKullanici(int id, [FromBody] Kullanici kullanici)
        {
            if (id != kullanici.KullaniciId)
                return BadRequest(new { error = "ID uyuşmuyor." });

            var existing = await _context.Kullanicis
                .FirstOrDefaultAsync(u => u.KullaniciId == id);

            if (existing == null)
                return NotFound(new { error = "Kullanıcı bulunamadı." });

            if (existing.DaireId != kullanici.DaireId && kullanici.DaireId != null)
            {
                var isYeniDaireOccupied = await _context.Kullanicis.AnyAsync(k => k.DaireId == kullanici.DaireId && k.AktiflikDurumu);
                if (isYeniDaireOccupied)
                {
                    return BadRequest(new { error = "Atanmak istenen yeni daire zaten başka bir kullanıcıya atanmış." });
                }
            }

            // Sadece izinli alanları güncelle (overposting önlemi)
            existing.Ad = kullanici.Ad;
            existing.Soyad = kullanici.Soyad;
            existing.Tc = kullanici.Tc;
            existing.Email = kullanici.Email;
            existing.TelNo = kullanici.TelNo;
            existing.DaireId = kullanici.DaireId; 
            existing.UpdateDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("KullaniciSil/{id:int}")]
        [Authorize(Policy = Permissions.KullaniciSilme)]
        public async Task<IActionResult> KullaniciSil(int id)
        {
            var kullanici = await _context.Kullanicis
                .FirstOrDefaultAsync(k => k.KullaniciId == id);

            if (kullanici == null)
                return NotFound(new { error = "Kullanıcı bulunamadı." });

            var daireId = kullanici.DaireId;

            // Bu daireye ait ÖDENMEMİŞ borç var mı?
            var odenmemisBorcVarmi = await _context.Borclars
                .Where(b => b.DaireId == daireId)
                .AnyAsync(b => !_context.Odemelers
                    .Any(o => o.BorcId == b.BorcId &&
                              o.OdemeDurumu != null &&
                              o.OdemeDurumu.ToLower() == "ödendi"));

            if (odenmemisBorcVarmi)
                return BadRequest(new { error = "Bu kullanıcının oturduğu dairede ödenmemiş borçlar var. Kullanıcı silinemez." });

            await using var tx = await _context.Database.BeginTransactionAsync();

            // 1) Kullanıcının aktif rol bağlarını pasife al
#if NET7_0_OR_GREATER
            // EF Core 7+ toplu güncelleme (daha performanslı)
            await _context.KullaniciRolleris
                .Where(kr => kr.KullaniciId == id && kr.AktiflikDurumu == true)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.AktiflikDurumu, false)
                    .SetProperty(p => p.UpdateDate, _ => DateTime.UtcNow)
                );
#else
    // EF Core 6 ve öncesi için
    var aktifRoller = await _context.KullaniciRolleris
        .Where(kr => kr.KullaniciId == id && kr.AktiflikDurumu == true)
        .ToListAsync();

    foreach (var kr in aktifRoller)
    {
        kr.AktiflikDurumu = false;
        kr.UpdateDate = DateTime.UtcNow;
    }
    await _context.SaveChangesAsync();
#endif


            // 2) Kullanıcıyı pasife al (soft delete)
            kullanici.AktiflikDurumu = false;
            kullanici.UpdateDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // 3) Daire doluluk durumunu güncelle
            var daire = await _context.Daires.FirstOrDefaultAsync(d => d.DaireId == daireId);
            if (daire != null)
            {
                var halaAktifKalanVarMi = await _context.Kullanicis
                    .Where(k => k.DaireId == daireId)
                    .AnyAsync(k => k.AktiflikDurumu == true);

                daire.DolulukDurumu = halaAktifKalanVarMi;
                daire.UpdateDate = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            await tx.CommitAsync();
            return Ok(new { message = "Kullanıcının rol bağlantıları pasife alındı, kullanıcı pasif hale getirildi ve daire durumu güncellendi." });
        }


        // KullaniciApiController.cs

        // KullaniciApiController.cs

        [HttpPost("KullaniciEkle")]
        [Authorize(Policy = Permissions.YeniKullaniciEkleme)]
        public async Task<IActionResult> KullaniciEkle([FromBody] KullaniciEkleRequest req)
        {
            await using var tx = await _context.Database.BeginTransactionAsync();

            var existingUser = await _context.Kullanicis
                .Include(k => k.Daire)
                .FirstOrDefaultAsync(k => k.Tc == req.Tc);


            if (existingUser != null)
            {
                if (existingUser.AktiflikDurumu)
                {
                    return BadRequest(new { error = "Bu TC kimlik numarası zaten aktif bir kullanıcı tarafından kullanılıyor." });
                }
                else
                {
                    var yeniDaire = await _context.Daires.FirstOrDefaultAsync(d => d.DaireId == req.DaireId);
                    if (yeniDaire == null) return NotFound(new { error = "Atanmak istenen yeni daire bulunamadı." });
                    if (yeniDaire.DolulukDurumu && existingUser.DaireId != req.DaireId)
                    {
                        return BadRequest(new { error = "Atanmak istenen yeni daire dolu." });
                    }

                    if (existingUser.DaireId != null && existingUser.DaireId != yeniDaire.DaireId)
                    {
                        var eskiDaire = await _context.Daires.FindAsync(existingUser.DaireId);
                        if (eskiDaire != null)
                        {
                            var baskaKullaniciVarMi = await _context.Kullanicis.AnyAsync(k => k.DaireId == eskiDaire.DaireId && k.AktiflikDurumu && k.KullaniciId != existingUser.KullaniciId);
                            if (!baskaKullaniciVarMi)
                            {
                                eskiDaire.DolulukDurumu = false;
                            }
                        }
                    }

                    existingUser.Ad = req.Ad;
                    existingUser.Soyad = req.Soyad;
                    existingUser.Email = req.Email;
                    existingUser.TelNo = req.TelNo;
                    existingUser.DaireId = req.DaireId;

                    var (hash, salt, iter) = PasswordHasher.Hash(req.Sifre);
                    existingUser.PasswordHash = hash;
                    existingUser.PasswordSalt = salt;
                    existingUser.PasswordIter = iter;

                    existingUser.AktiflikDurumu = true;
                    existingUser.UpdateDate = DateTime.UtcNow;

                    // --- ROL ATAMA MANTIĞI DÜZELTMESİ ---
                    var callerId = GetUserId();
                    var caller = await _context.Kullanicis.Include(k => k.KullaniciRolleris).ThenInclude(kr => kr.Rol).AsNoTracking().FirstOrDefaultAsync(k => k.KullaniciId == callerId);
                    var isCallerAdmin = caller.KullaniciRolleris.Any(kr => kr.Rol.RolTuru == "admin");

                    List<int> yeniRolIdleri;
                    if (isCallerAdmin)
                    {
                        if (req.RolIds == null || !req.RolIds.Any()) return BadRequest(new { error = "Admin en az bir rol seçmelidir." });
                        yeniRolIdleri = req.RolIds;
                    }
                    else
                    {
                        var sakinRole = await _context.Rollers.AsNoTracking().FirstOrDefaultAsync(r => r.RolTuru == "Apartman Sakini");
                        yeniRolIdleri = new List<int> { sakinRole.RolId };
                    }

                    // Kullanıcının veritabanındaki tüm rollerini (aktif/pasif) bul.
                    var mevcutRoller = await _context.KullaniciRolleris
                        .Where(kr => kr.KullaniciId == existingUser.KullaniciId)
                        .ToListAsync();

                    // Artık atanmayacak olanları pasife al.
                    foreach (var rol in mevcutRoller.Where(r => !yeniRolIdleri.Contains(r.RolId)))
                    {
                        rol.AktiflikDurumu = false;
                    }

                    // Yeni atanacak olanları ekle veya aktife çek.
                    foreach (var rolId in yeniRolIdleri)
                    {
                        var mevcutRol = mevcutRoller.FirstOrDefault(r => r.RolId == rolId);
                        if (mevcutRol != null) // Rol zaten varsa
                        {
                            mevcutRol.AktiflikDurumu = true; // Sadece aktife çek
                        }
                        else // Rol daha önce hiç atanmamışsa
                        {
                            _context.KullaniciRolleris.Add(new KullaniciRolleri
                            {
                                KullaniciId = existingUser.KullaniciId,
                                RolId = rolId,
                                AktiflikDurumu = true
                            });

                        }
                    }
                    // --- ROL ATAMA MANTIĞI DÜZELTMESİ SONU ---

                    yeniDaire.DolulukDurumu = true;

                    await _context.SaveChangesAsync();
                    await tx.CommitAsync();

                    return Ok(new { message = "Pasif kullanıcı güncellenerek yeniden aktifleştirildi.", id = existingUser.KullaniciId });
                }
            }
            else
            {
                // ... Bu blok aynı kalıyor, değişiklik yok ...
                var daire = await _context.Daires.FirstOrDefaultAsync(d => d.DaireId == req.DaireId);
                if (daire == null) return NotFound(new { error = "Daire bulunamadı." });
                if (daire.DolulukDurumu == true) return BadRequest(new { error = "Bu daire dolu, yeni kullanıcı eklenemez." });
                var callerId = GetUserId();
                if (callerId == null) return Unauthorized();
                var caller = await _context.Kullanicis.Include(k => k.KullaniciRolleris).ThenInclude(kr => kr.Rol).AsNoTracking().FirstOrDefaultAsync(k => k.KullaniciId == callerId);
                if (caller == null) return Forbid();
                var isCallerAdmin = caller.KullaniciRolleris.Any(kr => kr.Rol.RolTuru == "admin");
                var (hash, salt, iter) = PasswordHasher.Hash(req.Sifre);
                var yeniKullanici = new Kullanici { Ad = req.Ad, Soyad = req.Soyad, Tc = req.Tc, Email = req.Email, TelNo = req.TelNo, DaireId = req.DaireId, PasswordHash = hash, PasswordSalt = salt, PasswordIter = iter, Sifre = null, InsertDate = DateTime.UtcNow, AktiflikDurumu = true };
                _context.Kullanicis.Add(yeniKullanici);
                await _context.SaveChangesAsync();
                daire.DolulukDurumu = true;
                daire.UpdateDate = DateTime.UtcNow;
                if (isCallerAdmin)
                {
                    if (req.RolIds == null || !req.RolIds.Any()) return BadRequest(new { error = "Admin en az bir rol seçmelidir." });
                    foreach (var rolId in req.RolIds)
                    {
                        _context.KullaniciRolleris.Add(new KullaniciRolleri
                        {
                            KullaniciId = yeniKullanici.KullaniciId,
                            RolId = rolId,
                            AktiflikDurumu = true 
                        });
                    }
                }
                else
                {
                    var sakinRole = await _context.Rollers.FirstOrDefaultAsync(r => r.RolTuru == "Apartman Sakini");
                    if (sakinRole != null)
                    {
                        _context.KullaniciRolleris.Add(new KullaniciRolleri
                        {
                            KullaniciId = yeniKullanici.KullaniciId,
                            RolId = sakinRole.RolId,
                            AktiflikDurumu = true 
                        });
                    }
                }
                await _context.SaveChangesAsync();
                await tx.CommitAsync();
                return Ok(new { message = "Kullanıcı başarıyla eklendi.", id = yeniKullanici.KullaniciId });
            }
        }

        // === Profil İşlemleri ===

        private int? GetUserId()
        {
            var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                      ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(sub, out var id) ? id : (int?)null;
        }

        [HttpGet("ProfilGoruntule")]
        [Authorize(Policy = Permissions.ProfilGoruntuleGuncelle)]
        public async Task<IActionResult> ProfilGoruntule()
        {
            var userId = GetUserId();
            if (userId is null) return Unauthorized();

            var profil = await _context.Kullanicis
                .AsNoTracking()
                .Where(x => x.KullaniciId == userId)
                .Select(x => new KullaniciProfilDto
                {
                    KullaniciId = x.KullaniciId,
                    Ad = x.Ad,
                    Soyad = x.Soyad,
                    Tc = x.Tc,
                    Email = x.Email,
                    TelNo = x.TelNo,
                    DaireId = x.DaireId,
                    InsertDate = x.InsertDate
                })
                .FirstOrDefaultAsync();

            return profil is null ? NotFound() : Ok(profil);
        }

        [HttpPut("ProfilGuncelle/{id:int}")]
        [Authorize(Policy = Permissions.ProfilGoruntuleGuncelle)]
        public async Task<IActionResult> ProfilGuncelle(int id, [FromBody] KullaniciProfilGuncelleRequest request)
        {
            var user = await _context.Kullanicis.FirstOrDefaultAsync(u => u.KullaniciId == id);
            if (user == null)
                return NotFound(new { error = "Kullanıcı bulunamadı." });

            var currentUserId = GetUserId();
            if (currentUserId is null) return Unauthorized();

            var isAdminOrManager = User.HasClaim("perm", Permissions.KullaniciGuncelleme);

            if (currentUserId != id && !isAdminOrManager)
                return Forbid();

            // Kendi profili ve şifre değişecekse mevcut şifreyi doğrula
            if (!string.IsNullOrWhiteSpace(request.YeniSifre) && currentUserId == id && !isAdminOrManager)
            {
                if (string.IsNullOrWhiteSpace(request.MevcutSifre))
                    return BadRequest(new { error = "Mevcut şifre gerekli." });

                if (user.PasswordHash == null || user.PasswordSalt == null || user.PasswordIter == null)
                    return BadRequest(new { error = "Kullanıcının şifre bilgisi eksik." });

                if (!PasswordHasher.Verify(request.MevcutSifre, user.PasswordSalt, user.PasswordHash, user.PasswordIter.Value))
                    return BadRequest(new { error = "Mevcut şifre yanlış." });
            }

            user.Ad = request.Ad;
            user.Soyad = request.Soyad;
            user.Email = request.Email;
            user.Tc = request.Tc;
            user.TelNo = request.TelNo;


            if (!string.IsNullOrWhiteSpace(request.YeniSifre))
            {
                var (hash, salt, iter) = PasswordHasher.Hash(request.YeniSifre);
                user.PasswordHash = hash;
                user.PasswordSalt = salt;
                user.PasswordIter = iter;
            }

            user.UpdateDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Profil güncellendi." });
        }
    }
}
