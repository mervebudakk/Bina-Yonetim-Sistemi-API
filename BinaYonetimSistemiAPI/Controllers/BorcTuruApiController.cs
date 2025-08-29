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
    [Authorize]
    public class BorcTuruApiController : ControllerBase
    {
        private readonly BinaYonetimContext _context;

        public BorcTuruApiController(BinaYonetimContext context)
        {
            _context = context;
        }

        // GET: api/BorcTuruApi
        [HttpGet]
        [Authorize]
        public async Task<ActionResult<IEnumerable<BorcTuru>>> GetBorcTurus()
        {
            return await _context.BorcTurus.ToListAsync();
        }

        // GET: api/BorcTuruApi/5
        [HttpGet("{id}")]
        public async Task<ActionResult<BorcTuru>> GetBorcTuru(int id)
        {
            var borcTuru = await _context.BorcTurus.FindAsync(id);

            if (borcTuru == null)
            {
                return NotFound();
            }

            return borcTuru;
        }

        // PUT: api/BorcTuruApi/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutBorcTuru(int id, BorcTuru borcTuru)
        {
            if (id != borcTuru.TurId)
            {
                return BadRequest();
            }

            _context.Entry(borcTuru).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BorcTuruExists(id))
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

        // POST: api/BorcTuruApi
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<BorcTuru>> PostBorcTuru(BorcTuru borcTuru)
        {
            _context.BorcTurus.Add(borcTuru);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetBorcTuru", new { id = borcTuru.TurId }, borcTuru);
        }

        // DELETE: api/BorcTuruApi/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBorcTuru(int id)
        {
            var borcTuru = await _context.BorcTurus.FindAsync(id);
            if (borcTuru == null)
            {
                return NotFound();
            }

            _context.BorcTurus.Remove(borcTuru);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool BorcTuruExists(int id)
        {
            return _context.BorcTurus.Any(e => e.TurId == id);
        }
    }
}
