using System.Text.Json;
using WmsClient.Contracts;

namespace WmsClient.Services;

/// <summary>
/// 登录态落盘：session.json（LoginResponse 原样），默认放在用户应用数据目录的 WMS/ 下。
/// IO 失败一律静默降级为「未保存」，不影响登录主流程（与 JavaFX 版 TokenStore 一致）。
/// </summary>
public sealed class TokenStore
{
    private readonly string _file;

    public TokenStore() : this(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WMS"))
    {
    }

    /// <summary>指定目录（测试用临时目录，避免碰真实存档）。</summary>
    public TokenStore(string directory)
    {
        _dir = directory;
        _file = Path.Combine(directory, "session.json");
    }

    private readonly string _dir;

    public void Save(LoginResponse session)
    {
        try
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(_file, JsonSerializer.Serialize(session, ApiJson.Options));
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
            return File.Exists(_file)
                ? JsonSerializer.Deserialize<LoginResponse>(File.ReadAllText(_file), ApiJson.Options)
                : null;
        }
        catch
        {
            return null;
        }
    }

    public void Clear()
    {
        try { File.Delete(_file); } catch { }
    }
}
