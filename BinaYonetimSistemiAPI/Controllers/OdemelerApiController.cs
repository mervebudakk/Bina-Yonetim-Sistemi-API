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
    public class OdemelerApiController : ControllerBase
    {
        private readonly BinaYonetimContext _context;

        public OdemelerApiController(BinaYonetimContext context)
        {
            _context = context;
        }

        // GET: api/OdemelerApi
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Odemeler>>> GetOdemelers()
        {
            return await _context.Odemelers.ToListAsync();
        }

        // GET: api/OdemelerApi/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Odemeler>> GetOdemeler(int id)
        {
            var odemeler = await _context.Odemelers.FindAsync(id);

            if (odemeler == null)
            {
                return NotFound();
            }

            return odemeler;
        }

        // PUT: api/OdemelerApi/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutOdemeler(int id, Odemeler odemeler)
        {
            if (id != odemeler.OdemeId)
            {
                return BadRequest();
            }

            _context.Entry(odemeler).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!OdemelerExists(id))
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

        // POST: api/OdemelerApi
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<Odemeler>> PostOdemeler(Odemeler odemeler)
        {
            _context.Odemelers.Add(odemeler);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetOdemeler", new { id = odemeler.OdemeId }, odemeler);
        }

        // DELETE: api/OdemelerApi/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOdemeler(int id)
        {
            var odemeler = await _context.Odemelers.FindAsync(id);
            if (odemeler == null)
            {
                return NotFound();
            }

            _context.Odemelers.Remove(odemeler);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool OdemelerExists(int id)
        {
            return _context.Odemelers.Any(e => e.OdemeId == id);
        }
    }
}
