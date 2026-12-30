namespace Phobos;

public static class Engine
{
    public static int Mix(int a, int b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        int Channel(int n) => (int)Math.Round(((a >> n) & 255) * (1 - t) + ((b >> n) & 255) * t);
        return Channel(16) << 16 | Channel(8) << 8 | Channel(0);
    }

    public static void Render(Scene scene, double seconds, Span<int> colors, int solo = -1)
    {
        colors.Clear();
        int bottom = scene.Layers.Length - 1;
        int first = scene.Layers[bottom].Effect == Effect.Sólida ? 0 : bottom;
        for (int i = bottom; i >= first; i--)
        {
            var layer = scene.Layers[i];
            if (solo >= 0 ? solo != i : !layer.Visible) continue;
            double angle = layer.Angle * Math.PI / 180;
            double phase = seconds * layer.Speed * Math.Tau / 3;
            var origin = KeyCap.ById[layer.Origin];
            foreach (int id in layer.Mask)
            {
                var key = KeyCap.ById[id];
                double x = key.Cx - origin.Cx, y = key.Cy - origin.Cy;
                double v = layer.Effect switch
                {
                    Effect.Onda => (x * Math.Cos(angle) + y * Math.Sin(angle)) * .32 - phase,
                    Effect.Órbita => Math.Cos(Math.Atan2(y, x) - phase),
                    Effect.Impacto => Math.Cos(Math.Sqrt(x*x + y*y) * 1.3 - phase * 2),
                    Effect.Poeira => Math.Sin(x * .6 + phase + Math.Cos(y * .93 - phase)) *
                        Math.Cos(id * 7.23 + phase * 2),
                    Effect.Respiração => Math.Cos(phase),
                    _ => -1
                };
                double u = (v + 1) / 2;
                int rgb = layer.Effect switch
                {
                    Effect.Respiração => Mix(0, layer.A, .06 + .94 * u),
                    Effect.Impacto => Mix(layer.A, layer.B, Math.Pow(u, 4)),
                    Effect.Onda => Spectrum(v),
                    Effect.Ciclo => Spectrum(phase),
                    Effect.Carga => StackColor(key.Cx,phase),
                    Effect.Órbita => Gradient(layer.A, layer.B, u),
                    _ => Mix(layer.A, layer.B, u)
                };
                colors[id] = Mix(colors[id], rgb, layer.Opacity);
            }
        }
        if (scene.Brightness < 1)
            foreach (var k in KeyCap.All)
                colors[k.Id] = Mix(0, colors[k.Id], scene.Brightness);
    }

    static int Spectrum(double phase)
    {
        var c = new Avalonia.Media.HsvColor(1, (phase / Math.Tau % 1 + 1) % 1 * 360,1,1).ToRgb();
        return c.R << 16 | c.G << 8 | c.B;
    }

    static int StackColor(double x, double phase)
    {
        ReadOnlySpan<int> palette = [0xff0000,0xff00ff,0x00ff00,0xffff00,0x0000ff];
        double step = phase / Math.Tau * 2;
        int i = (int)step;
        return palette[(i + (x/23 < step-i ? 1 : 0)) % 5];
    }

    // Interpolate through hue to keep saturated endpoints vivid.
    static int Gradient(int a, int b, double t)
    {
        if (a == b || t <= 0) return a;
        if (t >= 1) return b;
        var first = Avalonia.Media.Color.FromUInt32(0xff000000u | (uint)a).ToHsv();
        var last = Avalonia.Media.Color.FromUInt32(0xff000000u | (uint)b).ToHsv();
        double delta = (last.H - first.H + 540) % 360 - 180;
        var c = new Avalonia.Media.HsvColor(1, (first.H + delta * t + 360) % 360,
            first.S + (last.S - first.S) * t, first.V + (last.V - first.V) * t).ToRgb();
        return (c.R << 16) | (c.G << 8) | c.B;
    }
}
