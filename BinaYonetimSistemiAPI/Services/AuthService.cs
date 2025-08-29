// AuthService.cs (başlarda)
using BinaYonetimSistemiAPI.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Linq; // ← EKLE
using System.Security.Claims;
using System.Text;
using static Azure.Core.HttpHeader;

namespace BinaYonetimSistemiAPI.Services
{
    public class AuthService
    {
        private readonly BinaYonetimContext _context;
        private readonly IConfiguration _config;

        public AuthService(BinaYonetimContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        public async Task<string?> LoginAsync(string tc, string sifre)
        {
            if (string.IsNullOrWhiteSpace(tc) || string.IsNullOrWhiteSpace(sifre))
                return null;

            tc = new string(tc.Where(char.IsDigit).ToArray());
            if (tc.Length != 11) return null;

            var user = await _context.Kullanicis
                .Include(k => k.KullaniciRolleris)
                .ThenInclude(kr => kr.Rol)
                .FirstOrDefaultAsync(x => x.Tc == tc && x.AktiflikDurumu == true);

            if (user == null) return null;

            bool ok;
            if (user.PasswordHash != null && user.PasswordSalt != null && user.PasswordIter != null)
            {
                ok = Helpers.PasswordHasher.Verify(sifre, user.PasswordSalt, user.PasswordHash, user.PasswordIter.Value);
            }
            else
            {
                ok = user.Sifre == sifre;
                if (ok)
                {
                    var (hash, salt, iter) = Helpers.PasswordHasher.Hash(sifre);
                    user.PasswordHash = hash;
                    user.PasswordSalt = salt;
                    user.PasswordIter = iter;
                    user.Sifre = string.Empty; 
                    await _context.SaveChangesAsync();
                }
            }

            if (!ok) return null;

            var permissions = await GetUserPermissionsAsync(user.KullaniciId);
            
            return CreateJwtToken(user, permissions);
        }

        private async Task<List<string>> GetUserPermissionsAsync(int kullaniciId)
        {
            try
            {
                var user = await _context.Kullanicis
                    .FirstOrDefaultAsync(k => k.KullaniciId == kullaniciId);
                if (user == null) return new List<string>();

                var userRoles = await _context.KullaniciRolleris
                    .Where(kr => kr.KullaniciId == kullaniciId && kr.AktiflikDurumu == true)
                    .ToListAsync();

                if (!userRoles.Any()) return new List<string>();

                var allPermissions = new List<string>();

                foreach (var userRole in userRoles)
                {
                    var rolePermissions = await _context.RolYetkileris
                        .Where(ry => ry.RolId == userRole.RolId && ry.AktiflikDurumu == true)
                        .Join(_context.Yetkilers,
                              ry => ry.YetkiId,
                              y => y.YetkiId,
                              (ry, y) => y.Ad)
                        .Where(ad => !string.IsNullOrEmpty(ad))
                        .ToListAsync();

                    allPermissions.AddRange(rolePermissions);
                }

                return allPermissions.Distinct().ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetUserPermissionsAsync Error: {ex.Message}");
                return new List<string>();
            }
        }

        private string CreateJwtToken(Kullanici user, List<string> permissions)
        {
            var jwtSection = _config.GetRequiredSection("Jwt");
            var issuer = jwtSection["Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer eksik");
            var audience = jwtSection["Audience"] ?? throw new InvalidOperationException("Jwt:Audience eksik");
            var secret = jwtSection["Secret"] ?? throw new InvalidOperationException("Jwt:Secret eksik");
            var expiryHours = int.TryParse(jwtSection["ExpiryHours"], out var h) ? h : 8;

            var now = DateTime.UtcNow;

            var claims = new List<Claim>
    {
        new Claim(JwtRegisteredClaimNames.Sub, user.KullaniciId.ToString()),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        new Claim(JwtRegisteredClaimNames.Iat, new DateTimeOffset(now).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
        new Claim(ClaimTypes.NameIdentifier, user.KullaniciId.ToString()),
        new Claim(ClaimTypes.Name, $"{user.Ad} {user.Soyad}".Trim())
    };

            if (!string.IsNullOrWhiteSpace(user.Tc))
                claims.Add(new Claim("tc", user.Tc));

            if (user.KullaniciRolleris != null)
            {
                foreach (var userRole in user.KullaniciRolleris)
                {
                    if (userRole.AktiflikDurumu && userRole.Rol != null)
                    {
                        claims.Add(new Claim(ClaimTypes.Role, userRole.Rol.RolTuru));
                    }
                }
            }
            foreach (var p in permissions.Distinct())
                claims.Add(new Claim("perm", p));

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: now,
                expires: now.AddHours(expiryHours),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

    }
}
