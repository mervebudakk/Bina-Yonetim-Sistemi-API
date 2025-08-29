using BinaYonetimSistemiAPI.Models.Dtos;
using BinaYonetimSistemiAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BinaYonetimSistemiAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _auth;
        public AuthController(AuthService auth) => _auth = auth;


        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginTcRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.Tc) || string.IsNullOrWhiteSpace(req.Sifre))
                return BadRequest(new { error = "TC ve şifre zorunludur." });

            var token = await _auth.LoginAsync(req.Tc, req.Sifre);
            if (token == null)
                return Unauthorized(new { error = "Kimlik bilgileri hatalı." });

            return Ok(new { token });
        }
    }

    public record LoginRequest(string Email, string Sifre);
}
