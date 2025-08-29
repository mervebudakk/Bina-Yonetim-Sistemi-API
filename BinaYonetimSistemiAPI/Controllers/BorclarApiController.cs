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
    public class BorclarApiController : ControllerBase
    {
        private readonly BinaYonetimContext _context;
        public BorclarApiController(BinaYonetimContext context) { _context = context; }

        private int? GetUserId()
        {
            var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                   ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(sub, out var id) ? id : (int?)null;
        }

        [HttpGet("kendi-borclarini-goruntuleme")]
        [Authorize(Policy = Permissions.KendiBorcBilgileriniGoruntuleme)]
        public async Task<IActionResult> GetMyDebts()
        {
            var userId = GetUserId();
            if (userId is null) return Unauthorized();

            var daireId = await _context.Kullanicis
                .Where(k => k.KullaniciId == userId && k.AktiflikDurumu == true)
                .Select(k => k.DaireId)
                .FirstOrDefaultAsync();
            if (daireId == 0 || daireId == null)
            {
                return Ok(new List<BorcDetayDto>()); // Boş liste döndür
            }

            var borclar = await _context.Borclars
                .Where(b => b.DaireId == daireId && b.AktiflikDurumu == true)
                .Include(b => b.Tur)
                .Include(b => b.Odemelers)
                .OrderByDescending(b => b.InsertDate)
                .ToListAsync();

            var sonuc = new List<BorcDetayDto>();
            foreach (var b in borclar)
            {
                var aktifOdemeler = b.Odemelers.Where(o => o.AktiflikDurumu).ToList();
                var odenenTutar = aktifOdemeler.Where(o => o.OdemeDurumu == "ödendi").Sum(o => (decimal?)o.OdemeTutari) ?? 0m;
                var onayBekleyenVarMi = aktifOdemeler.Any(o => o.OdemeDurumu == "beklemede");

                var dto = new BorcDetayDto
                {
                    BorcId = b.BorcId,
                    BorcTutari = b.BorcTutari,
                    BorcTuruAd = b.Tur.TurAd,
                    SonOdemeTarihi = b.SonOdemeTarihi,
                    OdenenTutar = odenenTutar,
                    KalanTutar = Math.Max(0m, b.BorcTutari - odenenTutar),
                    Durum = onayBekleyenVarMi ? "Onay Bekliyor"
                          : odenenTutar >= b.BorcTutari ? "Ödendi"
                          : odenenTutar > 0 ? "Kısmi Ödendi"
                          : "Ödenmedi",
                    Odemeler = aktifOdemeler.Select(o => new OdemeDetayDto
                    {
                        OdemeTutari = o.OdemeTutari,
                        OdemeDurumu = o.OdemeDurumu,
                        InsertDate = o.InsertDate
                    }).OrderByDescending(o => o.InsertDate).ToList()
                };
                sonuc.Add(dto);
            }

            return Ok(sonuc);
        }


        // 2) Tüm borçları gör (aktif olanlar)

        [HttpGet("tum-borclar")]
        [Authorize(Policy = Permissions.TumKullanicilarinBorcBilgileriniGoruntuleme)]
        public async Task<IActionResult> GetAllDebts()
        {
            var borclar = await _context.Borclars
                .Where(b => b.AktiflikDurumu == true)
                .Select(b => new {
                    Borc = b,
                    OdenenTutar = _context.Odemelers
                        .Where(o => o.BorcId == b.BorcId && o.AktiflikDurumu == true && o.OdemeDurumu == "ödendi")
                        .Sum(o => (decimal?)o.OdemeTutari) ?? 0m,
                    OnayBekleyenVarMi = _context.Odemelers.Any(o => o.BorcId == b.BorcId && o.AktiflikDurumu == true && o.OdemeDurumu == "beklemede")
                })
                .OrderByDescending(x => x.Borc.InsertDate)
                .Select(x => new BorcYonetimListeDto
                {
                    BorcId = x.Borc.BorcId,
                    BorcTutari = x.Borc.BorcTutari,
                    OdenenTutar = x.OdenenTutar,
                    KalanTutar = Math.Max(0m, x.Borc.BorcTutari - x.OdenenTutar),
                    SonOdemeTarihi = x.Borc.SonOdemeTarihi,
                    InsertDate = x.Borc.InsertDate,
                    DaireId = x.Borc.DaireId,
                    TurId = x.Borc.TurId,
                    DaireNo = x.Borc.Daire.DaireNo,
                    KullaniciAdSoyad = x.Borc.Daire.Kullanicis.Where(k => k.AktiflikDurumu).Select(k => k.Ad + " " + k.Soyad).FirstOrDefault(),
                    BorcTuruAd = x.Borc.Tur.TurAd,
                    Durum = x.OnayBekleyenVarMi ? "Onay Bekliyor"
                        : x.OdenenTutar >= x.Borc.BorcTutari ? "Ödendi"
                        : x.OdenenTutar > 0 ? "Kısmi Ödendi"
                        : "Ödenmedi",
                    Odemeler = x.Borc.Odemelers.Select(o => new OdemeDetayDto
                    {
                        OdemeTutari = o.OdemeTutari,
                        OdemeDurumu = o.OdemeDurumu,
                        InsertDate = o.InsertDate
                    }).OrderByDescending(o => o.InsertDate).ToList()
                })
                .ToListAsync();

            return Ok(borclar);
        }

        // 3) Borç ekle (dairede aktif kullanıcı şart)
        [HttpPost("borc-ekle")]
        [Authorize(Policy = Permissions.BorcEkleme)]
        public async Task<IActionResult> AddDebt([FromBody] BorcEkleRequest req)
        {
            if (req.BorcTutari <= 0)
                return BadRequest(new { error = "Borç tutarı 0'dan büyük olmalı." });

            // YENİ: Borç tipi kontrolü
            var borcTipi = await _context.BorcTipis
                .FirstOrDefaultAsync(bt => bt.BorcTipiId == req.BorcTipiId && bt.AktiflikDurumu == true);
            if (borcTipi == null)
                return BadRequest(new { error = "Geçersiz borç tipi." });

            // YENİ: Borç türü kontrolü
            var borcTuru = await _context.BorcTurus
                .FirstOrDefaultAsync(bt => bt.TurId == req.TurId &&
                                           bt.BorcTipiId == req.BorcTipiId &&
                                           bt.AktiflikDurumu == true);
            if (borcTuru == null)
                return BadRequest(new { error = "Geçersiz borç türü veya seçilen tipe ait değil." });

            // Daire kontrolü (mevcut kod)
            var daireVarMi = await _context.Daires
                .AnyAsync(d => d.DaireId == req.DaireId && d.AktiflikDurumu == true);
            if (!daireVarMi)
                return NotFound(new { error = "Daire bulunamadı." });

            var aktifKullaniciVarMi = await _context.Kullanicis
                .AnyAsync(k => k.DaireId == req.DaireId && k.AktiflikDurumu == true);
            if (!aktifKullaniciVarMi)
                return BadRequest(new { error = "Bu dairede aktif kullanıcı yok. Borç eklenemez." });

            var borc = new Borclar
            {
                DaireId = req.DaireId,
                TurId = req.TurId,
                BorcTutari = req.BorcTutari,
                SonOdemeTarihi = req.SonOdemeTarihi,
                AktiflikDurumu = true,
                InsertDate = DateTime.Now
            };

            _context.Borclars.Add(borc);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Borç başarıyla eklendi.",
                borcId = borc.BorcId,
                borcTipi = borcTipi.BorcTipiAd,
                borcTuru = borcTuru.TurAd
            });
        }

        // BorclarApiController.cs içine eklenecek yeni metot

        [HttpPost("genel-borc-ekle")]
        [Authorize(Policy = Permissions.BorcEkleme)]
        public async Task<IActionResult> AddGeneralDebt([FromBody] GenelBorcEkleRequest req)
        {
            if (req.ToplamTutar <= 0)
                return BadRequest(new { error = "Toplam Borç tutarı 0'dan büyük olmalı." });

            // Borç türünün geçerliliğini kontrol et
            var borcTuru = await _context.BorcTurus.FindAsync(req.TurId);
            if (borcTuru == null || borcTuru.AktiflikDurumu == false)
                return BadRequest(new { error = "Geçersiz borç türü." });

            // Hangi dairelere borç ekleneceğini belirle
            var userId = GetUserId();
            var user = await _context.Kullanicis
                .Include(k => k.KullaniciRolleris).ThenInclude(kr => kr.Rol)
                .Include(k => k.Daire)
                .FirstOrDefaultAsync(k => k.KullaniciId == userId);

            if (user == null) return Unauthorized();
            var isAdmin = user.KullaniciRolleris.Any(kr => kr.Rol.RolTuru == "admin");

            // 2. Hedef daireleri role göre filtrele
            IQueryable<Daire> hedefDairelerQuery = _context.Daires
                .Where(d => d.AktiflikDurumu == true && d.DolulukDurumu == true);

            if (isAdmin)
            {
                // Admin tüm apartmanları hedefleyebilir.
                // Eğer istekte spesifik bir apartman ID'si varsa, ona göre filtrele.
                if (req.ApartmanId.HasValue)
                {
                    hedefDairelerQuery = hedefDairelerQuery.Where(d => d.ApartmanId == req.ApartmanId.Value);
                }
            }
            else // Eğer admin değilse, YÖNETİCİDİR.
            {
                // Yöneticinin kendi apartmanı dışına borç eklemesini engelle!
                if (user.Daire == null)
                    return BadRequest(new { error = "Yöneticinin apartman bilgisi bulunamadı." });

                var managerApartmentId = user.Daire.ApartmanId;
                hedefDairelerQuery = hedefDairelerQuery.Where(d => d.ApartmanId == managerApartmentId);
            }

            var hedefDaireler = await hedefDairelerQuery.ToListAsync();
            if (!hedefDaireler.Any())
            {
                return BadRequest(new { error = "Borç eklenecek aktif ve dolu daire bulunamadı." });
            }

            var daireSayisi = hedefDaireler.Count;
            var kisiBasiTutar = req.ToplamTutar / daireSayisi;

            // Tüm borç ekleme işlemlerini tek bir transaction içinde yaparak veri bütünlüğünü garantile
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                foreach (var daire in hedefDaireler)
                {
                    var yeniBorc = new Borclar
                    {
                        DaireId = daire.DaireId,
                        TurId = req.TurId,
                        BorcTutari = kisiBasiTutar,
                        SonOdemeTarihi = req.SonOdemeTarihi,
                        AktiflikDurumu = true,
                        InsertDate = DateTime.Now
                    };
                    _context.Borclars.Add(yeniBorc);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new
                {
                    message = $"{daireSayisi} adet daireye, daire başı {kisiBasiTutar:C2} tutarında genel borç başarıyla eklendi."
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                // Hata loglaması yapılabilir
                return StatusCode(500, new { error = "Borçlar eklenirken bir sunucu hatası oluştu." });
            }
        }

        // 4) Borç sil (soft delete) – bu borç için 'ödendi' kaydı varsa izin verme
        // BorclarApiController.cs

        // 4) Borç sil (soft delete) – bu borç için herhangi bir ödeme kaydı varsa izin verme
        [HttpDelete("borc-sil/{id:int}")]
        [Authorize(Policy = Permissions.BorcSilme)]
        public async Task<IActionResult> DeleteDebt(int id)
        {
            try
            {
                var borc = await _context.Borclars.FirstOrDefaultAsync(b => b.BorcId == id);
                if (borc == null || !borc.AktiflikDurumu)
                {
                    return NotFound(new { error = "Silinecek borç bulunamadı." });
                }

                // Bu borca ait herhangi bir ödeme kaydı (beklemede, ödendi vb.) var mı?
                var odemeKaydiVarMi = await _context.Odemelers.AnyAsync(o => o.BorcId == borc.BorcId);

                if (odemeKaydiVarMi)
                {
                    return BadRequest(new { error = "Bu borca ait ödeme kayıtları (dekont vb.) olduğu için silinemez. Önce ilgili ödemeleri silmelisiniz." });
                }

                borc.AktiflikDurumu = false; // soft delete
                borc.UpdateDate = DateTime.Now;
                await _context.SaveChangesAsync();

                return Ok(new { message = "Borç başarıyla pasif hale getirildi." });
            }
            catch (Exception ex)
            {
                // Beklenmedik bir veritabanı hatası olursa diye loglama ve genel hata mesajı
                // Console.WriteLine(ex.ToString()); // Hata ayıklama için
                return StatusCode(500, new { error = "Borç silinirken bir sunucu hatası oluştu." });
            }
        }

        // BorclarApiController.cs içine eklenecek yeni metot

        // BorclarApiController.cs

        // 5) Borç güncelle – bu borç için 'ödendi' kaydı varsa izin verme
        [HttpPut("borc-guncelle/{id:int}")]
        [Authorize(Policy = Permissions.BorcGuncelleme)]
        public async Task<IActionResult> UpdateDebt(int id, [FromBody] BorcGuncelleRequest req)
        {
            if (req.BorcTutari <= 0)
                return BadRequest(new { error = "Borç tutarı 0'dan büyük olmalı." });

            var borc = await _context.Borclars.FirstOrDefaultAsync(b => b.BorcId == id);
            if (borc == null || borc.AktiflikDurumu == false)
                return NotFound(new { error = "Güncellenecek borç bulunamadı." });

            // Bu borca ait tam ödeme yapılmış mı kontrol et.
            var odenenTutar = await _context.Odemelers
                .Where(o => o.BorcId == borc.BorcId && o.OdemeDurumu == "ödendi" && o.AktiflikDurumu == true)
                .SumAsync(o => (decimal?)o.OdemeTutari) ?? 0m;

            if (odenenTutar >= borc.BorcTutari)
                return BadRequest(new { error = "Bu borç tamamen ödenmiş. Ödenmiş bir borç güncellenemez." });

            // Yeni borç türünün geçerli olup olmadığını kontrol et
            var borcTuru = await _context.BorcTurus
                .AsNoTracking()
                .FirstOrDefaultAsync(bt => bt.TurId == req.TurId && bt.AktiflikDurumu == true);
            if (borcTuru == null)
                return BadRequest(new { error = "Geçersiz borç türü." });

            // Alanları güncelle
            borc.TurId = req.TurId;
            borc.BorcTutari = req.BorcTutari;
            borc.SonOdemeTarihi = req.SonOdemeTarihi;
            borc.UpdateDate = DateTime.Now;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Borç başarıyla güncellendi." });
        }

        [HttpGet("borc-tipleri")]
        [Authorize(Policy = Permissions.BorcEkleme)]
        public async Task<IActionResult> GetBorcTipleri()
        {
            var tipler = await _context.BorcTipis
                .Where(bt => bt.AktiflikDurumu == true)
                .Select(bt => new {
                    bt.BorcTipiId,
                    bt.BorcTipiAd
                })
                .ToListAsync();

            return Ok(tipler);
        }

        [HttpGet("borc-turleri/{borcTipiId}")]
        [Authorize(Policy = Permissions.BorcEkleme)]
        public async Task<IActionResult> GetBorcTurleriByTip(int borcTipiId)
        {
            var turler = await _context.BorcTurus
                .Where(bt => bt.BorcTipiId == borcTipiId && bt.AktiflikDurumu == true)
                .Select(bt => new {
                    bt.TurId,
                    bt.TurAd,
                    bt.BorcTipiId
                })
                .ToListAsync();

            return Ok(turler);
        }
    }
}
