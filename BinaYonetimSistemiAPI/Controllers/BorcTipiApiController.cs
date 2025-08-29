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
    public class BorcTipiApiController : ControllerBase
    {
        private readonly BinaYonetimContext _context;

        public BorcTipiApiController(BinaYonetimContext context)
        {
            _context = context;
        }

        // GET: api/BorcTipiApi
        [HttpGet]
        [Authorize]
        public async Task<ActionResult<IEnumerable<BorcTipi>>> GetBorcTipis()
        {
            return await _context.BorcTipis.ToListAsync();
        }

        // GET: api/BorcTipiApi/5
        [HttpGet("{id}")]
        public async Task<ActionResult<BorcTipi>> GetBorcTipi(int id)
        {
            var borcTipi = await _context.BorcTipis.FindAsync(id);

            if (borcTipi == null)
            {
                return NotFound();
            }

            return borcTipi;
        }

        // PUT: api/BorcTipiApi/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutBorcTipi(int id, BorcTipi borcTipi)
        {
            if (id != borcTipi.BorcTipiId)
            {
                return BadRequest();
            }

            _context.Entry(borcTipi).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BorcTipiExists(id))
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

        // POST: api/BorcTipiApi
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<BorcTipi>> PostBorcTipi(BorcTipi borcTipi)
        {
            _context.BorcTipis.Add(borcTipi);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetBorcTipi", new { id = borcTipi.BorcTipiId }, borcTipi);
        }

        // DELETE: api/BorcTipiApi/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBorcTipi(int id)
        {
            var borcTipi = await _context.BorcTipis.FindAsync(id);
            if (borcTipi == null)
            {
                return NotFound();
            }

            _context.BorcTipis.Remove(borcTipi);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool BorcTipiExists(int id)
        {
            return _context.BorcTipis.Any(e => e.BorcTipiId == id);
        }
    }
}
