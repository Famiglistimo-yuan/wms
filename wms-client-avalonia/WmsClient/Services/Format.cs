using System.Globalization;

namespace WmsClient.Services;

/// <summary>展示用格式化与异常文案。</summary>
public static class Format
{
    /// <summary>去尾零的十进制（123.4500 → 123.45，0.0000 → 0），不出现科学计数法。</summary>
    public static string Decimal(decimal value) =>
        value.ToString("0.############################", CultureInfo.InvariantCulture);

    /// <summary>
    /// 异常 → 用户可读文案：ApiException 直显服务端文案，其余视为网络问题。
    /// 与 JavaFX 版各 Controller 的分流一致。
    /// </summary>
    public static string Error(Exception ex) => ex is ApiException ? ex.Message : "网络异常：" + ex.Message;
}
