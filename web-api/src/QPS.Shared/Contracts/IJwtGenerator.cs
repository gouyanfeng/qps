namespace QPS.Shared.Contracts;

public interface IJwtGenerator
{
    /// <summary>后台用户令牌：带真实角色（role）与端标识（scope=admin）。</summary>
    string GenerateAdminToken(Guid userId, string username, string role);

    /// <summary>会员令牌：会员体系无角色概念，只带端标识（scope=member）。</summary>
    string GenerateMemberToken(Guid memberId, string phone);
}
