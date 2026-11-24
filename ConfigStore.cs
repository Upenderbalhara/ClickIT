using System.IO;
using System.Text.Json;

namespace ClickIT;

/// <summary>Local JSON files in %AppData%\ClickIT. Nothing leaves the PC.</summary>
public class ConfigStore
{
    private readonly string root =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClickIT");
    private string Dir => Path.Combine(root, "configs");
    private string CurrentFile => Path.Combine(root, "current.json");
    private static readonly JsonSerializerOptions Opts = new() { WriteIndented = true };

    private static string Safe(string name)
    {
        foreach (var ch in Path.GetInvalidFileNameChars()) name = name.Replace(ch, '_');
        return name.Trim();
    }

    private static ClickConfig? Read(string file)
    {
        try { return JsonSerializer.Deserialize<ClickConfig>(File.ReadAllText(file)); }
        catch { return null; }
    }

    public ClickConfig LoadCurrent() => File.Exists(CurrentFile) ? (Read(CurrentFile) ?? new ClickConfig()) : new ClickConfig();

    public void SaveCurrent(ClickConfig c)
    {
        try { Directory.CreateDirectory(root); File.WriteAllText(CurrentFile, JsonSerializer.Serialize(c, Opts)); }
        catch { /* ignore disk errors */ }
    }

    public List<string> Names()
    {
        if (!Directory.Exists(Dir)) return new List<string>();
        return Directory.GetFiles(Dir, "*.json").Select(f => Path.GetFileNameWithoutExtension(f)).OrderBy(n => n).ToList();
    }

    public void SaveNamed(string name, ClickConfig c)
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(Path.Combine(Dir, Safe(name) + ".json"), JsonSerializer.Serialize(c, Opts));
    }

    public ClickConfig? LoadNamed(string name)
    {
        var f = Path.Combine(Dir, Safe(name) + ".json");
        return File.Exists(f) ? Read(f) : null;
    }

    public void DeleteNamed(string name)
    {
        var f = Path.Combine(Dir, Safe(name) + ".json");
        if (File.Exists(f)) File.Delete(f);
    }
}
