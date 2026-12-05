namespace UniPortal.Infrastructure;

/// <summary>
/// Аватарларды тексеру және дискіге сақтау.
/// Файлдар wwwroot-қа емес, App_Data/uploads/avatars бумасына сақталады және тек /media/avatars жолымен,
/// тек сурет түрлері ретінде беріледі (Program.cs). Сондықтан бумаға .html/.js түсіп кетсе де, ол ашылмайды.
/// </summary>
public interface IAvatarStore
{
    /// <returns>Қате мәтіні немесе null (файл дұрыс).</returns>
    string? Validate(IFormFile file);
    Task<string> SaveAsync(IFormFile file, CancellationToken ct = default);
    void Remove(string? publicPath);
}

public sealed class DiskAvatarStore : IAvatarStore
{
    public const long MaxBytes = 2 * 1024 * 1024; // 2 МБ
    public const string PublicPrefix = "/media/avatars";

    // Рұқсат етілген кеңейтім → күтілетін MIME түрі және файл басындағы байттар (сигнатура)
    private static readonly Dictionary<string, (string Mime, byte[] Signature)> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = ("image/jpeg", new byte[] { 0xFF, 0xD8, 0xFF }),
        [".jpeg"] = ("image/jpeg", new byte[] { 0xFF, 0xD8, 0xFF }),
        [".png"] = ("image/png", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
    };

    public static IReadOnlyCollection<string> AllowedExtensions => Allowed.Keys;

    private readonly string _folder;
    private readonly ILogger<DiskAvatarStore> _log;

    public DiskAvatarStore(IWebHostEnvironment env, ILogger<DiskAvatarStore> log)
    {
        _folder = FolderFor(env);
        _log = log;
    }

    public static string FolderFor(IWebHostEnvironment env) =>
        Path.Combine(env.ContentRootPath, "App_Data", "uploads", "avatars");

    public string? Validate(IFormFile file)
    {
        if (file.Length == 0)
            return "Таңдалған файл бос.";
        if (file.Length > MaxBytes)
            return $"Сурет 2 МБ-тан үлкен болмауы тиіс (жіберілгені: {file.Length / 1024.0 / 1024.0:0.0} МБ).";

        var ext = Path.GetExtension(file.FileName);
        if (!Allowed.TryGetValue(ext, out var rule))
            return "Бұл файл түріне рұқсат жоқ. Тек JPG, JPEG немесе PNG сурет жүктеңіз.";

        if (!string.Equals(file.ContentType, rule.Mime, StringComparison.OrdinalIgnoreCase))
            return "Файлдың MIME түрі кеңейтіміне сәйкес емес.";

        var head = new byte[rule.Signature.Length];
        using (var s = file.OpenReadStream())
        {
            var read = s.Read(head, 0, head.Length);
            if (read < head.Length || !head.SequenceEqual(rule.Signature))
                return "Файлдың ішкі мазмұны сурет емес.";
        }
        return null;
    }

    public async Task<string> SaveAsync(IFormFile file, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_folder);
        // Клиент жіберген атау қолданылмайды: ../ жолдары, қайталану, бөтен таңбалар болуы мүмкін.
        var name = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
        var target = Path.Combine(_folder, name);

        await using var output = File.Create(target);
        await file.CopyToAsync(output, ct);

        _log.LogInformation("Аватар сақталды: {File}, {Size} байт", name, file.Length);
        return $"{PublicPrefix}/{name}";
    }

    public void Remove(string? publicPath)
    {
        if (string.IsNullOrEmpty(publicPath) || !publicPath.StartsWith(PublicPrefix + "/"))
            return;
        var path = Path.Combine(_folder, Path.GetFileName(publicPath));
        if (File.Exists(path))
        {
            File.Delete(path);
            _log.LogInformation("Ескі аватар өшірілді: {File}", Path.GetFileName(path));
        }
    }
}
