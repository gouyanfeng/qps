using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using QPS.Shared.Common;
using QPS.Shared.Contracts;

namespace QPS.Persistence.Identity;

public class JwtGenerator : IJwtGenerator
{
    private readonly string _secretKey;

    public JwtGenerator(JwtOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _secretKey = string.IsNullOrWhiteSpace(options.SecretKey)
            ? throw new ArgumentException("Jwt SecretKey 不能为空。", nameof(options))
            : options.SecretKey;
    }

    /// <summary>后台令牌：userId / username / role（来自 SystemRoles）/ scope=admin。</summary>
    public string GenerateAdminToken(Guid userId, string username, string role) =>
        CreateToken(userId, username,
            new Claim("role", role),
            new Claim("scope", "admin"));

    /// <summary>会员令牌：userId / username（手机号）/ scope=member，不带 role。</summary>
    public string GenerateMemberToken(Guid memberId, string phone) =>
        CreateToken(memberId, phone,
            new Claim("scope", "member"));

    private string CreateToken(Guid userId, string username, params Claim[] extraClaims)
    {
        var claims = new List<Claim>
        {
            new("userId", userId.ToString()),
            new("username", username)
        };
        claims.AddRange(extraClaims);

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // 单系统自签自验，不写 iss/aud 声明；安全性完全由签名密钥保证。
        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddDays(10),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
