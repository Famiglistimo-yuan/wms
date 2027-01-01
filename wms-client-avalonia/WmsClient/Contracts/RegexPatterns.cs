using System.Text.RegularExpressions;

namespace WmsClient.Contracts;

/// <summary>校验正则，与 wms-common RegexPatterns 同源，模式原样搬自 Java。</summary>
public static class RegexPatterns
{
    /// <summary>登录用户名：字母开头，字母/数字/下划线，4-30 字符。</summary>
    public const string Username = "^[a-zA-Z][a-zA-Z0-9_]{3,29}$";

    /// <summary>登录口令：字母/数字，6-20 字符。</summary>
    public const string Password = "^[a-zA-Z0-9]{6,20}$";

    /// <summary>身份证号：17 位数字 + 数字或 X（FR-1-2-5）。</summary>
    public const string IdCard = "^[0-9]{17}[0-9Xx]$";

    /// <summary>
    /// 整串匹配，语义对齐 Java 的 String.matches()：用 \A…\z 锚定。
    /// .NET 的 $ 允许末尾换行通过（"abc\n" 能匹配 ^…$），Java 不允许，这里以 Java 为准。
    /// </summary>
    public static bool Matches(string? input, string pattern)
        => input is not null && Regex.IsMatch(input, @"\A(?:" + pattern + @")\z");
}
