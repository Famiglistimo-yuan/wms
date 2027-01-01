using WmsClient.Contracts;

namespace WmsClient.Tests;

public class RegexPatternsTests
{
    [Theory]
    [InlineData("admin", true)]
    [InlineData("a_b9", true)]
    [InlineData("abcdefghijabcdefghijabcdefghij", true)]   // 28 位
    [InlineData("1abc", false)]                            // 数字开头
    [InlineData("abc", false)]                             // 3 位太短
    [InlineData("abcdefghijabcdefghijabcdefghijk", false)] // 31 位太长
    [InlineData("ab-cd", false)]                           // 非法字符
    public void Username_Rules(string input, bool expected)
        => Assert.Equal(expected, RegexPatterns.Matches(input, RegexPatterns.Username));

    [Theory]
    [InlineData("admin123", true)]
    [InlineData("A1b2C3", true)]
    [InlineData("abcdefghijklmnopqrst", true)]             // 20 位
    [InlineData("abc", false)]                             // 太短
    [InlineData("abcdef1!", false)]                        // 含符号
    [InlineData("abcdefghijklmnopqrstu", false)]           // 21 位
    public void Password_Rules(string input, bool expected)
        => Assert.Equal(expected, RegexPatterns.Matches(input, RegexPatterns.Password));

    [Theory]
    [InlineData("110101199001011234", true)]
    [InlineData("11010119900101123X", true)]
    [InlineData("11010119900101123x", true)]
    [InlineData("11010119900101123", false)]               // 17 位
    [InlineData("11010119900101123Y", false)]              // 末位非数字/X
    [InlineData("1101011990010112345", false)]             // 19 位
    public void IdCard_Rules(string input, bool expected)
        => Assert.Equal(expected, RegexPatterns.Matches(input, RegexPatterns.IdCard));

    /// <summary>Java 的 String.matches() 不接受末尾换行；.NET 的 $ 接受，必须由 \z 锚定补齐。</summary>
    [Fact]
    public void Matches_RejectsTrailingNewline_LikeJava()
    {
        Assert.False(RegexPatterns.Matches("admin\n", RegexPatterns.Username));
        Assert.False(RegexPatterns.Matches("admin123\r\n", RegexPatterns.Password));
        Assert.False(RegexPatterns.Matches(null, RegexPatterns.IdCard));
    }
}
