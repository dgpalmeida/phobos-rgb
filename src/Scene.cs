using System.Text.Json;

namespace Phobos;

public record KeyCap(int Id, string Label, double X, double Y, double W, double H)
{
    public double Cx => X + W / 2;
    public double Cy => Y + H / 2;
    public static readonly KeyCap[] All = Load();
    public static readonly Dictionary<int, KeyCap> ById = All.ToDictionary(k => k.Id);
    static KeyCap[] Load()
    {
        using var data = typeof(KeyCap).Assembly.GetManifestResourceStream("Phobos.mars-us.json")!;
        return JsonSerializer.Deserialize<KeyCap[]>(data, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }
}

public enum Effect { Onda, Órbita, Impacto, Poeira, Respiração, Sólida, Ciclo, Carga }
public record Layer(Effect Effect, int A, int B, int[] Mask, double Opacity = 1,
    double Speed = 1, bool Visible = true, int Origin = 39, double Angle = 0)
{
    public static Layer Create(Effect effect, IEnumerable<int>? selection = null) =>
        new(effect, 0x7245ff, 0x18e5ed, selection?.ToArray() ?? KeyCap.All.Select(k => k.Id).ToArray());
}

public record Scene(int Version, string Layout, string Name, Layer[] Layers, double Time = 0, double Brightness = 1)
{
    public const double Duration = 12;
    public static Scene Default => new(1, "mars-us", "Horizonte", [
        Layer.Create(Effect.Sólida) with { A = 0xff6000 }
    ]);

    public int Level() => Brightness == 0 ? 0 : Math.Clamp((int)Math.Round(Brightness*5, MidpointRounding.AwayFromZero),1,5);
    public static int Rate(Layer l) => Math.Clamp(3 + (int)Math.Round(Math.Log2(l.Speed)),1,5);
    public static int Direction(Layer l) => (int)Math.Round(l.Angle / 90) % 4;
    public void ValidateModes()
    {
        var mode = Layers[^1];
        if (mode.Effect is not (Effect.Sólida or Effect.Onda or Effect.Respiração or Effect.Ciclo or Effect.Carga)
            || !mode.Visible || mode.Opacity != 1 || mode.Mask.Length != KeyCap.All.Length
            || Layers.SkipLast(1).Any(l => l.Effect != Effect.Sólida))
            throw new InvalidDataException("Perfil com efeito incompatível ou animação por região. Arquivo preservado.");
    }

    public Scene Uniform(int rgb) => this with {
        Layers = [Layer.Create(Effect.Sólida) with { A = rgb }],
        Brightness = Brightness == 0 ? 1 : Brightness
    };

    static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) {
        WriteIndented = true, MaxDepth = 12, RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
    };
    public string Encode() => JsonSerializer.Serialize(this, Options);
    public static Scene Decode(string source)
    {
        if (source.Length > 256_000) throw new InvalidDataException("Arquivo muito grande.");
        var s = JsonSerializer.Deserialize<Scene>(source, Options);
        if (s is not { Version: 1, Layout: "mars-us", Layers.Length: >= 1 and <= 17,
            Name.Length: >= 1 and <= 48, Brightness: >= 0 and <= 1, Time: >= 0 and <= Duration }
            || string.IsNullOrWhiteSpace(s.Name) || s.Name.Any(char.IsControl))
            throw new InvalidDataException("Perfil incompatível.");
        foreach (var l in s.Layers)
        {
            if (l is not { Opacity: >= 0 and <= 1, Speed: >= .25 and <= 4, Angle: >= 0 and <= 360,
                A: >= 0 and <= 0xffffff, B: >= 0 and <= 0xffffff, Mask.Length: >= 1 and <= 119 }
                || !Enum.IsDefined(l.Effect) || !KeyCap.ById.ContainsKey(l.Origin)
                || !l.Mask.All(KeyCap.ById.ContainsKey) || l.Mask.Distinct().Count() != l.Mask.Length)
                throw new InvalidDataException("Camada inválida.");
        }
        // Older profiles allowed a partial, translucent or hidden bottom layer.
        // A black base preserves their exact rendering and protects the mode.
        var bottom = s.Layers[^1];
        if (bottom.Mask.Length != KeyCap.All.Length || bottom.Opacity != 1 || !bottom.Visible)
        {
            if (s.Layers.Length >= 17) throw new InvalidDataException("Excesso de camadas.");
            s = s with { Layers = [..s.Layers, Layer.Create(Effect.Sólida) with { A = 0 }] };
        }
        return s;
    }
}

public sealed class History
{
    readonly List<Scene> past = [];
    readonly Stack<Scene> future = new();
    public Scene Current { get; private set; } = Scene.Default;
    public bool CanUndo => past.Count > 0;
    public bool CanRedo => future.Count > 0;
    public void Change(Scene next, bool merge = false)
    {
        if (next == Current) return;
        if (!merge || past.Count == 0) past.Add(Current);
        if (past.Count > 100) past.RemoveAt(0);
        future.Clear();
        Current = next;
    }
    public void Undo()
    {
        if (!CanUndo) return;
        future.Push(Current);
        Current = past[^1];
        past.RemoveAt(past.Count - 1);
    }
    public void Redo()
    {
        if (!CanRedo) return;
        past.Add(Current);
        Current = future.Pop();
    }
}
