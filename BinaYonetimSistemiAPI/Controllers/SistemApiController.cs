using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BinaYonetimSistemiAPI.Models;

namespace BinaYonetimSistemiAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SistemApiController : ControllerBase
    {
        private readonly BinaYonetimContext _context;

        public SistemApiController(BinaYonetimContext context)
        {
            _context = context;
        }

        // GET: api/SistemApi
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Sistem>>> GetSistems()
        {
            return await _context.Sistems.ToListAsync();
        }

        // GET: api/SistemApi/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Sistem>> GetSistem(int id)
        {
            var sistem = await _context.Sistems.FindAsync(id);

            if (sistem == null)
            {
                return NotFound();
            }

            return sistem;
        }

        // PUT: api/SistemApi/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutSistem(int id, Sistem sistem)
        {
            if (id != sistem.SistemId)
            {
                return BadRequest();
            }

            _context.Entry(sistem).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!SistemExists(id))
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

        // POST: api/SistemApi
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<Sistem>> PostSistem(Sistem sistem)
        {
            _context.Sistems.Add(sistem);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetSistem", new { id = sistem.SistemId }, sistem);
        }

        // DELETE: api/SistemApi/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSistem(int id)
        {
            var sistem = await _context.Sistems.FindAsync(id);
            if (sistem == null)
            {
                return NotFound();
            }

            _context.Sistems.Remove(sistem);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool SistemExists(int id)
        {
            return _context.Sistems.Any(e => e.SistemId == id);
        }
    }
}
