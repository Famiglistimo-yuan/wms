using System.Text.Json;
using WmsClient.Contracts;

namespace WmsClient.Services;

/// <summary>
/// 登录态落盘：session.json（LoginResponse 原样），放在用户应用数据目录的 WMS/ 下。
/// IO 失败一律静默降级为「未保存」，不影响登录主流程（与 JavaFX 版 TokenStore 一致）。
/// </summary>
public sealed class TokenStore
{
    private static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WMS");
    private static readonly string File = Path.Combine(Dir, "session.json");

    public void Save(LoginResponse session)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            System.IO.File.WriteAllText(File, JsonSerializer.Serialize(session, ApiJson.Options));
        }
        catch
        {
            // 落盘失败不影响本次登录，仅下次启动需重登
        }
    }

    public LoginResponse? Load()
    {
        try
        {
            return System.IO.File.Exists(File)
                ? JsonSerializer.Deserialize<LoginResponse>(System.IO.File.ReadAllText(File), ApiJson.Options)
                : null;
        }
        catch
        {
            return null;
        }
    }

    public void Clear()
    {
        try { System.IO.File.Delete(File); } catch { }
    }
}
