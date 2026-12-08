using System.Text.RegularExpressions;
using Xunit;

namespace QPS.ArchitectureTests;

/// <summary>
/// 学员端（MallMember）安全边界回归约束：移动端订单/退货类命令必须携带 MemberId 以便做归属校验。
/// </summary>
public class MallSecurityTests
{
    private static string WebApiRoot =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(CurrentFile())!, "..", ".."));

    private static global::System.Reflection.Assembly MallAssembly => typeof(QPS.Mall.Controllers.Mobile.MallReturnExternalController).Assembly;

    [Fact]
    public void MobileOrderAndReturnCommands_ShouldCarryMemberId()
    {
        var mobileRoot = Path.Combine(WebApiRoot, "src", "QPS.Mall", "Controllers", "Mobile");
        Assert.True(Directory.Exists(mobileRoot), $"未找到移动端控制器目录：{mobileRoot}");

        var commandNames = new HashSet<string>(StringComparer.Ordinal);
        var initializers = new List<(string File, string Command, string Body)>();

        foreach (var file in Directory.EnumerateFiles(mobileRoot, "*.cs", SearchOption.AllDirectories))
        {
            var content = File.ReadAllText(file);

            foreach (Match match in Regex.Matches(content, @"new\s+(\w+Command)\s*\{(?<body>[^}]*)\}", RegexOptions.Singleline))
            {
                commandNames.Add(match.Groups[1].Value);
                initializers.Add((file, match.Groups[1].Value, match.Groups["body"].Value));
            }
        }

        Assert.NotEmpty(commandNames);
        Assert.NotEmpty(initializers);

        var protectedCommands = MallAssembly.GetTypes()
            .Where(type => type.IsClass && type.IsPublic
                && commandNames.Contains(type.Name)
                && HasIdentifierProperty(type))
            .ToList();

        Assert.NotEmpty(protectedCommands);

        var violations = protectedCommands
            .Where(type => NoProperty(type, "MemberId"))
            .Select(type => $"{type.Name} 缺少 MemberId 属性")
            .ToList();

        foreach (var (file, command, body) in initializers)
        {
            if (!protectedCommands.Any(type => type.Name == command)) continue;
            if (Regex.IsMatch(body, @"MemberId\s*=")) continue;

            violations.Add($"{Path.GetRelativePath(WebApiRoot, file)} 中 new {command} 未传入 MemberId");
        }

        Assert.Empty(violations);
    }

    private static bool HasIdentifierProperty(Type type) =>
        new[] { "OrderId", "OrderNo", "ReturnNo", "RefundNo", "PaymentNo" }
            .Any(name => type.GetProperty(name) is not null);

    private static bool NoProperty(Type type, string name) => type.GetProperty(name) is null;

    private static string CurrentFile([global::System.Runtime.CompilerServices.CallerFilePath] string path = "") => path;
}
