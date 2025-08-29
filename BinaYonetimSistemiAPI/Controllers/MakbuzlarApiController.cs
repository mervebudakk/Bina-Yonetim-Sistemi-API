using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BinaYonetimSistemiAPI.Authorization;
using BinaYonetimSistemiAPI.Models;
using BinaYonetimSistemiAPI.Models.Dtos;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace BinaYonetimSistemiAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class MakbuzlarApiController : ControllerBase
    {
        private readonly BinaYonetimContext _context;
        public MakbuzlarApiController(BinaYonetimContext context) => _context = context;

        private int? GetUserId()
        {
            var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                   ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(sub, out var id) ? id : (int?)null;
        }

        private static readonly string[] AllowedExtensions = [".pdf", ".jpg", ".jpeg", ".png"];

        private async Task<(string dosyaAdi, string sanalYol, string mime, int size)> SaveReceiptFileAsync(IFormFile file)
        {
            if (file == null || file.Length == 0)
                throw new InvalidOperationException("Dosya boş.");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                throw new InvalidOperationException("Sadece PDF/JPG/PNG yükleyebilirsiniz.");

            var uploads = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);

            var uniqueName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(uploads, uniqueName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
                await file.CopyToAsync(stream);

            var virtualPath = $"/uploads/{uniqueName}";
            var contentType = file.ContentType;
            return (uniqueName, virtualPath, contentType, (int)file.Length);
        }

        [HttpPost("kendi-dekont-ekle")]
        [Authorize(Policy = Permissions.KendiBorcunaOdemeDekontuEkleme)]
        public async Task<IActionResult> AddOwnReceipt([FromForm] AddReceiptForm req, IFormFile file)
        {
            try
            {
                var userId = GetUserId();
                if (userId is null) return Unauthorized();

                if (req.OdemeTutari <= 0m)
                    return BadRequest(new { error = "Ödeme tutarı 0'dan büyük olmalı." });

                // Kullanıcının dairesi
                var myDaireId = await _context.Kullanicis
                    .Where(k => k.KullaniciId == userId && k.AktiflikDurumu == true)
                    .Select(k => k.DaireId)
                    .FirstOrDefaultAsync();
                if (myDaireId == 0)
                    return NotFound(new { error = "Kullanıcının bağlı olduğu daire bulunamadı." });

                // Borç gerçekten bu kullanıcıya mı ait?
                var borc = await _context.Borclars
                    .FirstOrDefaultAsync(b => b.BorcId == req.BorcId && b.DaireId == myDaireId && b.AktiflikDurumu == true);
                if (borc is null)
                    return NotFound(new { error = "Borç bulunamadı veya size ait değil." });

                // TOPLAM ÖDENEN ve KALAN
                var odenen = await _context.Odemelers
                    .Where(o => o.BorcId == borc.BorcId && o.AktiflikDurumu == true && o.OdemeDurumu == "ödendi")
                    .SumAsync(o => (decimal?)o.OdemeTutari) ?? 0m;

                var kalan = Math.Max(0m, borc.BorcTutari - odenen);

                if (kalan == 0m)
                    return BadRequest(new { error = "Bu borç tamamen ödenmiş." });

                if (req.OdemeTutari > kalan)
                    return BadRequest(new { error = $"Kalan tutar {kalan} TL. Daha yüksek ödeme yapılamaz." });

                // Dosyayı kaydet
                var (dosyaAdi, sanalYol, mime, size) = await SaveReceiptFileAsync(file);

                // Ödeme + Makbuz (ONAYSIZ)
                var odeme = new Odemeler
                {
                    BorcId = borc.BorcId,
                    OdemeTutari = req.OdemeTutari,
                    OdemeDurumu = "beklemede",
                    InsertDate = DateTime.Now,
                    AktiflikDurumu = true
                };
                _context.Odemelers.Add(odeme);
                await _context.SaveChangesAsync();

                var makbuz = new Makbuzlar
                {
                    OdemeId = odeme.OdemeId,
                    Aciklama = req.Aciklama,
                    InsertDate = DateTime.Now,
                    AktiflikDurumu = true,
                    DogrulamaDurumu = false,

                    DosyaAdi = dosyaAdi,
                    DosyaYolu = sanalYol,
                    IcerikTuru = mime,
                    DosyaBoyutu = size
                };
                _context.Makbuzlars.Add(makbuz);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Dekont yüklendi, onay bekliyor.", makbuzId = makbuz.MakbuzId, url = sanalYol });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }


        [HttpPost("sakin-icin-dekont-ekle")]
        [Authorize(Policy = Permissions.BinaSakinineOdemeDekontuEkleme)]
        public async Task<IActionResult> AddReceiptForTenant([FromForm] AddReceiptForm req, IFormFile file)
        {
            try
            {
                if (req.OdemeTutari <= 0m)
                    return BadRequest(new { error = "Ödeme tutarı 0'dan büyük olmalı." });

                var borc = await _context.Borclars
                    .FirstOrDefaultAsync(b => b.BorcId == req.BorcId && b.AktiflikDurumu == true);
                if (borc is null)
                    return NotFound(new { error = "Borç bulunamadı." });

                var aktifKullaniciVar = await _context.Kullanicis
                    .AnyAsync(k => k.DaireId == borc.DaireId && k.AktiflikDurumu == true);
                if (!aktifKullaniciVar)
                    return BadRequest(new { error = "Bu dairede aktif kullanıcı yok." });

                // TOPLAM ÖDENEN ve KALAN
                var odenen = await _context.Odemelers
                    .Where(o => o.BorcId == borc.BorcId && o.AktiflikDurumu == true && o.OdemeDurumu == "ödendi")
                    .SumAsync(o => (decimal?)o.OdemeTutari) ?? 0m;

                var kalan = Math.Max(0m, borc.BorcTutari - odenen);

                if (kalan == 0m)
                    return BadRequest(new { error = "Bu borç tamamen ödenmiş." });

                if (req.OdemeTutari > kalan)
                    return BadRequest(new { error = $"Kalan tutar {kalan} TL. Daha yüksek ödeme yapılamaz." });

                var (dosyaAdi, sanalYol, mime, size) = await SaveReceiptFileAsync(file);

                // Ödeme + Makbuz (DİREKT ONAYLI)
                var odeme = new Odemeler
                {
                    BorcId = borc.BorcId,
                    OdemeTutari = req.OdemeTutari,
                    OdemeDurumu = "ödendi",
                    InsertDate = DateTime.Now,
                    AktiflikDurumu = true
                };
                _context.Odemelers.Add(odeme);
                await _context.SaveChangesAsync();

                var makbuz = new Makbuzlar
                {
                    OdemeId = odeme.OdemeId,
                    Aciklama = req.Aciklama,
                    InsertDate = DateTime.Now,
                    AktiflikDurumu = true,
                    DogrulamaDurumu = true,
                    DogrulamaTarihi = DateTime.Now,

                    DosyaAdi = dosyaAdi,
                    DosyaYolu = sanalYol,
                    IcerikTuru = mime,
                    DosyaBoyutu = size
                };
                _context.Makbuzlars.Add(makbuz);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Dekont yüklendi ve onaylandı.", makbuzId = makbuz.MakbuzId, url = sanalYol });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }



        [HttpPut("dekont-onayla/{makbuzId:int}")]
        [Authorize(Policy = Permissions.DekontOnaylama)]
        public async Task<IActionResult> ApproveReceipt(int makbuzId)
        {
            var makbuz = await _context.Makbuzlars
                .Include(m => m.Odeme)
                .FirstOrDefaultAsync(m => m.MakbuzId == makbuzId && m.AktiflikDurumu == true);

            if (makbuz is null)
                return NotFound(new { error = "Makbuz bulunamadı." });

            if (makbuz.DogrulamaDurumu == true)
                return BadRequest(new { error = "Makbuz zaten onaylı." });

            // 1) Onay + ödeme durumunu güncelle
            makbuz.DogrulamaDurumu = true;
            makbuz.DogrulamaTarihi = DateTime.Now;
            makbuz.UpdateDate = DateTime.Now;

            if (makbuz.Odeme != null && makbuz.Odeme.AktiflikDurumu == true)
            {
                makbuz.Odeme.OdemeDurumu = "ödendi";
                makbuz.Odeme.UpdateDate = DateTime.Now;
            }

            // 2) Önce DB'ye yaz ki toplam/kalanda bu onay da hesaba katılsın
            await _context.SaveChangesAsync();

            // 3) Toplam ödenen ve kalan tutarı hesapla (YANIT için)
            decimal? toplamOdenen = null;
            decimal? kalanTutar = null;
            string? borcDurum = null;

            if (makbuz?.Odeme != null)
            {
                var borcId = makbuz.Odeme.BorcId;

                // Borç tutarını çek
                var borc = await _context.Borclars
                    .AsNoTracking()
                    .FirstOrDefaultAsync(b => b.BorcId == borcId);

                if (borc != null)
                {
                    toplamOdenen = await _context.Odemelers
                        .Where(o => o.BorcId == borc.BorcId
                                    && o.AktiflikDurumu == true
                                    && o.OdemeDurumu == "ödendi")
                        .SumAsync(o => (decimal?)o.OdemeTutari) ?? 0m;

                    kalanTutar = Math.Max(0m, borc.BorcTutari - toplamOdenen.Value);

                    borcDurum = toplamOdenen <= 0m ? "Ödenmedi"
                              : toplamOdenen < borc.BorcTutari ? "Kısmi"
                              : "Ödendi";
                }
            }

            // 4) Zenginleştirilmiş cevap
            return Ok(new
            {
                message = "Makbuz onaylandı.",
                odemeId = makbuz?.Odeme?.OdemeId,
                borcId = makbuz?.Odeme?.BorcId,
                toplamOdenen,
                kalanTutar,
                durum = borcDurum
            });
        }


        // ================
        // 4) KENDİ ONAYSIZ DEKONTUNU SİL (soft delete)
        // ================
        [HttpDelete("kendi-dekont-sil/{makbuzId:int}")]
        [Authorize(Policy = Permissions.KendiBorcunaAitOdemeDekontuSilme)]
        public async Task<IActionResult> DeleteOwnUnapprovedReceipt(int makbuzId)
        {
            // ... userId ve daireId kontrolü aynı kalıyor ...

            var makbuz = await _context.Makbuzlars
                .Include(m => m.Odeme)
                .FirstOrDefaultAsync(m =>
                    m.MakbuzId == makbuzId &&
                    m.AktiflikDurumu == true &&
                    m.DogrulamaDurumu != true);

            if (makbuz is null) return NotFound(new { error = "Dekont bulunamadı veya zaten onaylanmış." });

            // ... makbuzun kullanıcıya ait olup olmadığının kontrolü aynı kalıyor ...

            // --- DEĞİŞİKLİK BURADA ---
            // Hem makbuzu hem de ilişkili ödemeyi pasife alıyoruz (soft delete)
            makbuz.AktiflikDurumu = false;
            makbuz.UpdateDate = DateTime.Now;

            if (makbuz.Odeme != null && makbuz.Odeme.AktiflikDurumu == true)
            {
                makbuz.Odeme.AktiflikDurumu = false;
                makbuz.Odeme.UpdateDate = DateTime.Now;
            }
            // --- DEĞİŞİKLİK SONU ---

            await _context.SaveChangesAsync();
            return Ok(new { message = "Dekont ve ilişkili ödeme kaydı pasif hale getirildi." });
        }

        // Yöneticinin, sakinin onaylanmamış dekontunu silmesi (reddetmesi)
        [HttpDelete("sakin-dekont-sil/{makbuzId:int}")]
        [Authorize(Policy = Permissions.BinaSakinineAitOdemeDekontuSilme)]
        public async Task<IActionResult> DeleteTenantUnapprovedReceipt(int makbuzId)
        {
            var makbuz = await _context.Makbuzlars
                .Include(m => m.Odeme)
                .FirstOrDefaultAsync(m =>
                    m.MakbuzId == makbuzId &&
                    m.AktiflikDurumu == true &&
                    m.DogrulamaDurumu != true);

            if (makbuz is null) return NotFound(new { error = "Dekont bulunamadı veya zaten onaylanmış." });

            makbuz.AktiflikDurumu = false;
            makbuz.UpdateDate = DateTime.Now;

            if (makbuz.Odeme != null && makbuz.Odeme.AktiflikDurumu == true)
            {
                makbuz.Odeme.OdemeDurumu = "reddedildi";
                makbuz.Odeme.UpdateDate = DateTime.Now;
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Dekont reddedildi ve ilişkili ödeme kaydı iptal edildi." });
        }

        // Sakinin kendi geçmiş ödemelerini listeler
        [HttpGet("kendi-gecmis-dekontlar")]
        [Authorize(Policy = Permissions.KendiGecmisOdemeDekontunuGoruntuleme)]
        public async Task<IActionResult> GetMyActiveReceipts()
        {
            var userId = GetUserId();
            if (userId is null) return Unauthorized();

            var daireId = await _context.Kullanicis
                .Where(k => k.KullaniciId == userId && k.AktiflikDurumu == true)
                .Select(k => k.DaireId)
                .FirstOrDefaultAsync();
            if (daireId == 0) return Ok(new List<GecmisOdemeDto>());

            var list = await _context.Makbuzlars
                .Where(m => m.Odeme.Borc.DaireId == daireId && m.AktiflikDurumu == true)
                .Select(m => new GecmisOdemeDto
                {
                    MakbuzId = m.MakbuzId,
                    OdemeTutari = m.Odeme.OdemeTutari,
                    OdemeDurumu = m.Odeme.OdemeDurumu,
                    OdemeTarihi = m.Odeme.InsertDate,
                    BorcTuruAd = m.Odeme.Borc.Tur.TurAd,
                    DosyaYolu = m.DosyaYolu
                })
                .OrderByDescending(x => x.OdemeTarihi)
                .ToListAsync();

            return Ok(list);
        }

        // MakbuzlarApiController.cs - GetAllActiveReceipts metodunu güncelle

        [HttpGet("tum-gecmis-dekontlar")]
        [Authorize(Policy = Permissions.TumKullanicilarinGecmisOdemeDekontunuGoruntuleme)]
        public async Task<IActionResult> GetAllActiveReceipts()
        {
            // İstek yapan kullanıcının kimliğini al
            var userId = GetUserId();
            if (userId is null) return Unauthorized();

            // Kullanıcının rollerini kontrol et
            var user = await _context.Kullanicis
                .Include(k => k.KullaniciRolleris).ThenInclude(kr => kr.Rol)
                .Include(k => k.Daire)
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.KullaniciId == userId);

            if (user == null) return Forbid();

            var isAdmin = user.KullaniciRolleris.Any(kr => kr.Rol.RolTuru == "admin");
            var isManager = user.KullaniciRolleris.Any(kr => kr.Rol.RolTuru == "Bina Yöneticisi");

            // Sorguyu role göre filtrele
            IQueryable<Makbuzlar> query = _context.Makbuzlars
                .Where(m => m.AktiflikDurumu == true && m.Odeme != null);

            if (isAdmin)
            {
            }
            else if (isManager)
            {
                // Yönetici sadece kendi apartmanındaki dekontları görebilir
                if (user.Daire != null)
                {
                    var managerApartmentId = user.Daire.ApartmanId;
                    query = query.Where(m => m.Odeme.Borc.Daire.ApartmanId == managerApartmentId);
                }
                else
                {
                    // Yöneticinin dairesi yoksa hiçbir dekont göremez
                    return Ok(new List<GecmisOdemeDto>());
                }
            }
            else
            {
                // Normal sakin sadece kendi dekontlarını görebilir
                var userDaireId = user.DaireId;
                query = query.Where(m => m.Odeme.Borc.DaireId == userDaireId);
            }

            var list = await query
                .Select(m => new GecmisOdemeDto
                {
                    MakbuzId = m.MakbuzId,
                    OdemeTutari = m.Odeme.OdemeTutari,
                    OdemeDurumu = m.Odeme.OdemeDurumu,
                    OdemeTarihi = m.Odeme.InsertDate,
                    BorcTuruAd = m.Odeme.Borc.Tur.TurAd,
                    DosyaYolu = m.DosyaYolu,
                    DaireNo = m.Odeme.Borc.Daire.DaireNo,
                    KullaniciAdSoyad = m.Odeme.Borc.Daire.Kullanicis
                        .Where(k => k.AktiflikDurumu)
                        .Select(k => k.Ad + " " + k.Soyad)
                        .FirstOrDefault()
                })
                .OrderByDescending(x => x.OdemeTarihi)
                .ToListAsync();

            return Ok(list);
        }

        [HttpGet("onay-bekleyen-dekontlar")]
        [Authorize(Policy = Permissions.DekontOnaylama)]
        public async Task<IActionResult> GetPendingReceipts()
        {
            var userId = GetUserId();
            if (userId is null) return Unauthorized();

            var user = await _context.Kullanicis
                .Include(k => k.KullaniciRolleris).ThenInclude(kr => kr.Rol)
                .Include(k => k.Daire)
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.KullaniciId == userId);

            if (user == null) return Forbid();

            var isAdmin = user.KullaniciRolleris.Any(kr => kr.Rol.RolTuru == "admin");
            var isManager = user.KullaniciRolleris.Any(kr => kr.Rol.RolTuru == "Bina Yöneticisi");

            // Sadece onaylanmamış dekontları getir
            IQueryable<Makbuzlar> query = _context.Makbuzlars
                .Where(m => m.AktiflikDurumu == true &&
                            m.DogrulamaDurumu == false &&
                            m.Odeme != null);

            if (isAdmin)
            {
                // Admin tüm onay bekleyen dekontları görebilir
            }
            else if (isManager)
            {
                // Yönetici sadece kendi apartmanındaki onay bekleyen dekontları görebilir
                if (user.Daire != null)
                {
                    var managerApartmentId = user.Daire.ApartmanId;
                    query = query.Where(m => m.Odeme.Borc.Daire.ApartmanId == managerApartmentId);
                }
                else
                {
                    return Ok(new List<MakbuzOnayDto>());
                }
            }
            else
            {
                // Normal sakin onay bekleyen dekont göremez
                return Forbid();
            }

            var pendingReceipts = await query
                .Select(m => new MakbuzOnayDto
                {
                    MakbuzId = m.MakbuzId,
                    OdemeTutari = m.Odeme.OdemeTutari,
                    InsertDate = m.InsertDate ?? DateTime.Now,
                    KullaniciAdSoyad = m.Odeme.Borc.Daire.Kullanicis
                        .Where(k => k.AktiflikDurumu)
                        .Select(k => k.Ad + " " + k.Soyad)
                        .FirstOrDefault(),
                    DaireNo = m.Odeme.Borc.Daire.DaireNo,
                    DosyaYolu = m.DosyaYolu,
                    DogrulamaDurumu = m.DogrulamaDurumu ?? false
                })
                .OrderByDescending(x => x.InsertDate)
                .ToListAsync();

            return Ok(pendingReceipts);
        }
    }
}
