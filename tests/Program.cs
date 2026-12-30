using Phobos;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Interactivity;

internal static class Checks
{
    static void Check(bool ok, string test)
    {
        if (!ok) throw new Exception(test);
        Console.WriteLine("OK   " + test);
    }
    static int[] Render(Scene s, double t, int solo = -1)
    {
        int[] colors = new int[144];
        Engine.Render(s,t,colors,solo);
        return colors;
    }
    static bool Reject(Scene scene)
    {
        try { Scene.Decode(scene.Encode()); return false; }
        catch (InvalidDataException) { return true; }
    }

    [STAThread]
    static void Main(string[] args)
    {
        var keys = KeyCap.All;
        Check(keys.Count(k => k.Id < 129) == 104 && keys.Count(k => k.Id >= 129) == 15 &&
            KeyCap.ById.Count == 119 && keys.All(k => k.Id is >= 0 and < 144), "104 teclas e 15 LEDs");
        Check(keys.All(k => keys.All(l => k == l || k.X+k.W <= l.X+1e-6 || l.X+l.W <= k.X+1e-6 ||
            k.Y+k.H <= l.Y+1e-6 || l.Y+l.H <= k.Y+1e-6)), "geometria sem sobreposição");
        var s = Scene.Default;
        var top = s.Layers[0];
        var bottom = s.Layers[1];
        var solo = Render(s,0,0);
        Check(solo.Count(c => c != 0) == 4 && string.Concat(top.Mask.Select(i=>KeyCap.ById[i].Label))=="WASD","solo e máscara");
        Check(Render(s with {Layers = [top with {Opacity = 0}, bottom]},0).SequenceEqual(Render(s,0,1)), "transparência");
        Check(Render(s with {Layers = [top with {Visible = false}, bottom]},0).SequenceEqual(Render(s,0,1)), "visibilidade");
        foreach (var effect in Enum.GetValues<Effect>())
        {
            var first = s with {Name="Órbita • 火",Time=1.25, Layers=[Layer.Create(effect)]};
            var copy = Scene.Decode(first.Encode());
            var frame = Render(first,first.Time);
            Check(copy.Name == first.Name && frame.SequenceEqual(Render(copy,copy.Time)) &&
                (frame.SequenceEqual(Render(copy,2.14)) == (effect == Effect.Sólida)), effect.ToString());
        }
        Check(Reject(s with { Version = 2 }) && Reject(s with { Layers=[] }) &&
            Reject(s with { Layers=[top with {Mask=[144]}] }) && Reject(s with { Layers=[top with {Mask=[1,1]}] }) &&
            Reject(s with { Layers=[top with {Speed=0}] }) && Reject(s with { Layers=[top with {Effect=(Effect)7}] }), "rejeição de perfis incompatíveis");
        var h = new History();
        h.Change(s with { Name = "B" });
        h.Change(s with { Name = "C" },true);
        h.Undo();
        Check(h.Current.Name == s.Name && !h.CanUndo && h.CanRedo, "desfazer ajuste contínuo");
        h.Redo();
        Check(h.Current.Name == "C","refazer");
        Check(Mars.IsMars(@"USB\VID_0951&PID_16C6\abc") && !Mars.IsMars(@"USB\VID_0951&PID_16C60\abc"),"identificação USB exata");
        if (args.Length != 2 || args[0] != "--ui") return;
        AppBuilder.Configure<App>().UsePlatformDetect().SetupWithoutStarting();
        var window = new Studio();
        window.Show();
        void Click(string name) => window.FindControl<Button>(name)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var board = window.FindControl<Keyboard>("Board")!;
        Console.WriteLine(window.FindControl<TextBlock>("DeviceState")!.Text);
        window.UpdateLayout();
        using var bmp = new RenderTargetBitmap(new PixelSize((int)window.Bounds.Width, (int)window.Bounds.Height));
        bmp.Render(window);
        bmp.Save(args[1]);
        Click("Wasd");
        Check(board.Selection.SetEquals(top.Mask),"seleção na interface");
        Click("Add");
        Check(board.Selection.Count == 0 && board.Colors[39] == 0xff7848,"pintura de camada");
        Click("Undo");
        Check(board.Colors[39] == top.A, "desfazer pintura");
        Click("Redo");
        Click("Undo");
        var combo = window.FindControl<ComboBox>("Effects")!;
        combo.SelectedIndex = (int)Effect.Impacto;
        var speed = window.FindControl<Slider>("SpeedBar")!;
        Check(speed.IsEnabled, "troca do efeito");
        speed.Value = 1.5;
        var opacity = window.FindControl<Slider>("OpacityBar")!;
        opacity.Value = 0;
        Check(board.Colors[39] != top.A,"transparência ao vivo");
        Click("Undo");
        Click("Undo");
        Click("Undo");
        Check(board.Colors[39] == top.A && !window.FindControl<Button>("Undo")!.IsEnabled,"histórico da interface");
        window.Close();
    }
}
