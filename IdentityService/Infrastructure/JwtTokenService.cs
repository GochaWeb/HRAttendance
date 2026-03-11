using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using IdentityService.Domain;
using Microsoft.IdentityModel.Tokens;

namespace IdentityService.Infrastructure;

// ─────────────────────────────────────────
// JwtTokenService — builds and signs JWT tokens
//
// WHAT IS A JWT?
// A JWT is 3 Base64 parts separated by dots:
//   Header.Payload.Signature
//
//   Header:    { "alg": "HS256", "typ": "JWT" }
//   Payload:   { "sub": "employee-id", "role": "Manager", "exp": 1234567 }
//   Signature: HMAC-SHA256(Header + "." + Payload, SecretKey)
//
// The client sends this token in every request:
//   Authorization: Bearer eyJhbGci...
//
// The server verifies the SIGNATURE — if valid,
// it trusts the claims inside (no DB lookup needed).
// That's why JWT is stateless.
//
// WHY HS256 (symmetric)?
// Simple — same key signs and verifies.
// Good for single-service auth.
// RS256 (asymmetric) is better for multi-service but more complex.
// ─────────────────────────────────────────
public class JwtTokenService
{
    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string GenerateToken(Employee employee)
    {
        // ─────────────────────────────────────────
        // CLAIMS — what we embed in the token payload
        //
        // Sub (Subject) = the employee's unique ID
        //   → Used to identify WHO is making the request
        //
        // Email = convenient, no extra DB lookup needed
        //
        // Role = drives [Authorize(Roles = "Manager")]
        //   → ASP.NET Core reads this claim automatically
        //     when you use [Authorize(Roles = "...")]
        //
        // JwtRegisteredClaimNames.Jti = unique token ID
        //   → Useful if you ever want to blacklist a token
        // ─────────────────────────────────────────
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub,   employee.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, employee.Email),
            new Claim(JwtRegisteredClaimNames.Jti,   Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role,               employee.Role.ToString()),
            new Claim("department",                  employee.Department)
        };

        // ─────────────────────────────────────────
        // Secret Key — NEVER hardcode in production.
        // Must be at least 32 characters for HS256.
        // Store in environment variable or Azure Key Vault.
        // ─────────────────────────────────────────
        var secret = _configuration["Jwt:Secret"]!;
        var key    = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds  = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer:             _configuration["Jwt:Issuer"],
            audience:           _configuration["Jwt:Audience"],
            claims:             claims,
            // Token expires in 8 hours — employee works a shift
            expires:            DateTime.UtcNow.AddHours(8),
            signingCredentials: creds
        );

        // Serializes the token to the "eyJ..." string
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
