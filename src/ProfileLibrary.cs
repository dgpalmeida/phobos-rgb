namespace Phobos;

public sealed class ProfileLibrary
{
    public const string Suffix = ".phobos.json";
    public string Folder { get; private set; }
    readonly string setting;
    public ProfileLibrary(string? documents = null, string? settings = null)
    {
        setting = Path.Combine(settings ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Phobos RGB","profiles-path.txt");
        Folder = Path.Combine(documents ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Phobos RGB", "Perfis");
        if (File.Exists(setting))
        {
            var saved = File.ReadAllText(setting);
            if (Path.IsPathFullyQualified(saved)) Folder = saved;
        }
    }

    public void Choose(string path)
    {
        string folder = Path.GetFullPath(path);
        if (!Directory.Exists(folder)) throw new DirectoryNotFoundException("Pasta não encontrada.");
        Directory.CreateDirectory(Path.GetDirectoryName(setting)!);
        Write(setting, folder, true);
        Folder = folder;
    }

    public string[] List() => !Directory.Exists(Folder) ? [] :
        Directory.EnumerateFiles(Folder, "*" + Suffix)
            .Select(p=>Path.GetFileName(p)[..^Suffix.Length])
            .Where(name=>name.Length>0)
            .OrderBy(name=>name,StringComparer.CurrentCultureIgnoreCase).ToArray();

    public string PathFor(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length>48 || name.IndexOfAny(Path.GetInvalidFileNameChars())>=0
            || name.EndsWith('.') || name.Trim()!=name)
            throw new InvalidDataException("Escolha um nome de perfil válido para o Windows.");
        return Path.Combine(Folder, name + Suffix);
    }

    public void Save(Scene scene, bool replace)
    {
        string path = PathFor(scene.Name);
        Directory.CreateDirectory(Folder);
        Write(path,scene.Encode(),replace);
    }

    public static Scene Read(string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length > 256_000) throw new InvalidDataException("Arquivo muito grande.");
        using var reader = new StreamReader(file);
        return Scene.Decode(reader.ReadToEnd());
    }

    static void Write(string path, string content, bool replace)
    {
        string temp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllText(temp,content);
            File.Move(temp,path,replace);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
