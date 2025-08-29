using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BinaYonetimSistemiAPI.Authorization;
using BinaYonetimSistemiAPI.Models;

namespace BinaYonetimSistemiAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ApartmanApiController : ControllerBase
    {
        private readonly BinaYonetimContext _context;
        public ApartmanApiController(BinaYonetimContext context) => _context = context;

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Apartman>>> GetAll()
            => await _context.Apartmen.AsNoTracking().ToListAsync();

        [HttpGet("{id:int}")]
        public async Task<ActionResult<Apartman>> Get(int id)
        {
            var entity = await _context.Apartmen
                                       .AsNoTracking()
                                       .FirstOrDefaultAsync(a => a.ApartmanId == id);
            return entity is null ? NotFound() : entity;
        }

        [HttpPost]
        [Authorize(Policy = Permissions.ApartmanEkleme)]
        public async Task<ActionResult<Apartman>> Create([FromBody] Apartman model)
        {
            model.AktiflikDurumu = true;
            model.InsertDate = DateTime.UtcNow;

            _context.Apartmen.Add(model);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(Get), new { id = model.ApartmanId }, model);
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = Permissions.ApartmanGuncelleme)]
        public async Task<IActionResult> Update(int id, [FromBody] Apartman dto)
        {
            if (id != dto.ApartmanId) return BadRequest(new { error = "ID uyuşmuyor." });

            var existing = await _context.Apartmen.FirstOrDefaultAsync(a => a.ApartmanId == id);
            if (existing is null) return NotFound();

            // Overposting'e karşı sadece izinli alanlar
            existing.ApartmanNo = dto.ApartmanNo;
            existing.KatSayisi = dto.KatSayisi;
            existing.DaireSayisi = dto.DaireSayisi;
            existing.UpdateDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // === SADECE ADMIN === (soft delete tetiklenir)
        [HttpDelete("{id:int}")]
        [Authorize(Policy = Permissions.ApartmanSilme)]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _context.Apartmen.FirstOrDefaultAsync(a => a.ApartmanId == id);
            if (entity is null) return NotFound();

            if (!entity.AktiflikDurumu) return NoContent(); 

            entity.AktiflikDurumu = false;
            entity.UpdateDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
