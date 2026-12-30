using Avalonia.Input;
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
        var s = Scene.Default with { Layers = [new(Effect.Sólida, 0xff8b56, 0xff6338, [39,56,57,58]), Scene.Default.Layers[0]] };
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
            Reject(s with { Layers=[top with {Speed=0}] }) && Reject(s with { Layers=[top with {Effect=(Effect)99}] }), "rejeição de perfis incompatíveis");
        var fixedScene = s.Uniform(0x804020);
        Check(KeyCap.All.All(k=>Render(fixedScene,1)[k.Id] == 0x804020), "cor fixa em todas as teclas e LEDs");
        var dimmed = fixedScene with {Brightness=.5};
        Check(Render(Scene.Decode(dimmed.Encode()),0)[39]==0x402010,"brilho geral após salvar e abrir");
        Check(Reject(s with {Brightness=1.1}),"limite de brilho");
        var old = System.Text.Json.Nodes.JsonNode.Parse(s.Encode())!.AsObject();
        old.Remove("brightness");
        Check(Scene.Decode(old.ToJsonString()).Brightness==1, "perfil 0.1 sem campo de brilho");
        var h = new History();
        h.Change(s with { Name = "B" });
        h.Change(s with { Name = "C" },true);
        h.Undo();
        Check(h.Current.Name == s.Name && !h.CanUndo && h.CanRedo, "desfazer ajuste contínuo");
        h.Redo();
        Check(h.Current.Name == "C","refazer");
        Check(Mars.IsMars(@"USB\VID_0951&PID_16C6\abc") && !Mars.IsMars(@"USB\VID_0951&PID_16C60\abc"),"identificação USB exata");
        Check(keys.Select(k=>MarsLighting.Slot(k.Id)).Distinct().Count()==119,"endereços de iluminação únicos");
        Check(MarsLighting.Encode(fixedScene).Length==960,"tamanho da imagem");
        PhysicalChecks.Run(Check);
        if (args.SequenceEqual(new[]{"--probe"}))
        {
            MarsLighting.Run(null);
            Console.WriteLine("Mars • leitura e soma confirmadas");
            return;
        }
        if (args is ["--profiles",var folder])
        {
            foreach(var path in Directory.GetFiles(folder,"*"+ProfileLibrary.Suffix))
            {
                var profile = ProfileLibrary.Read(path);
                Check(MarsLighting.Encode(profile)[896]==128,profile.Name);
            }
            return;
        }
        if (args.Length != 2 || args[0] != "--ui") return;
        AppBuilder.Configure<App>().UsePlatformDetect().SetupWithoutStarting();
        var sandbox = Directory.CreateTempSubdirectory("phobos-ui-");
        var lib = new ProfileLibrary(sandbox.FullName,sandbox.FullName);
        var stored = new Scene(1,"mars-us","Marte azul",[
            Layer.Create(Effect.Sólida,[39,56,57,58]) with { A=0xff6800 },
            Layer.Create(Effect.Sólida) with { A=0x003cff }
        ]);
        lib.Save(stored,false);
        var window = new Studio(lib,new Preferences());
        window.Show();
        void Click(string name) => window.FindControl<Button>(name)!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var board = window.FindControl<Keyboard>("Board")!;
        Console.WriteLine(window.FindControl<TextBlock>("DeviceState")!.Text);
        window.UpdateLayout();
        using var bmp = new RenderTargetBitmap(new PixelSize((int)window.Bounds.Width, (int)window.Bounds.Height));
        bmp.Render(window);
        bmp.Save(args[1]);
        Click("HelpTab");
        Check(window.FindControl<ScrollViewer>("Guide")!.IsVisible,"guia de ajuda");
        Click("HelpTab");
        Click("Settings");
        var preferences = window.OwnedWindows.Single();
        Check(preferences.Content is StackPanel,"configurações");
        preferences.Close(false);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var before = board.Colors.ToArray();
        board.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Space });
        Check(board.Selection.SetEquals([1]),"uma tecla selecionada");
        void Paint() => ((Button)window.FindControl<Avalonia.Controls.Primitives.UniformGrid>("Swatches")!.Children[0])
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Paint();
        Click("ClearSelection");
        Check(board.Colors[1] == 0xff0000 && keys.Where(k=>k.Id!=1).All(k=>board.Colors[k.Id]==before[k.Id]),
            "pintar Esc preserva a cor nas demais teclas");
        Check(window.FindControl<Border>("Basic")!.IsVisible, "limpar volta aos modos");
        Click("Undo");
        var timeline = window.FindControl<Slider>("TimeBar")!;
        void EffectTile(int position) =>
            ((Button)window.FindControl<Avalonia.Controls.Primitives.UniformGrid>("Tiles")!.Children[position])
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Click("Wasd");
        Paint();
        Click("ClearSelection");
        timeline.Value = .67;
        var wave = Render(Scene.Default,.67);
        Check(keys.All(k => board.Colors[k.Id] == (top.Mask.Contains(k.Id) ? 0xff0000 : wave[k.Id])),
            "WASD fixo sobre o fundo");
        Click("Advanced");
        Check(window.FindControl<StackPanel>("LayerList")!.Children.Count == 1, "fundo fora da lista de camadas");
        Click("ModesTab");
        EffectTile(1);
        Check(!board.Editable && !window.FindControl<StackPanel>("Groups")!.IsVisible && board.Colors[39]!=0xff0000,"onda sem camadas ou seleção");
        EffectTile(0);
        Check(board.Colors[39]==0xff0000,"voltar à cor fixa recupera camadas");
        Click("Undo");
        Click("Undo");
        Click("Undo");
        timeline.Value = 0;
        int original = board.Colors[39];
        Click("Wasd");
        Check(board.Selection.SetEquals(top.Mask),"seleção na interface");
        Click("Advanced");
        Click("Add");
        window.UpdateLayout();
        bmp.Render(window);
        bmp.Save(Path.ChangeExtension(args[1],"layers.png"));
        Check(board.Selection.Count == 0 && board.Colors[39] == 0xff6000,"pintura de camada");
        Click("Undo");
        Check(board.Colors[39] == original, "desfazer pintura");
        Click("Redo");
        Click("Undo");
        var speed = window.FindControl<Slider>("SpeedBar")!;
        EffectTile(1);
        Check(speed.IsEnabled && !window.FindControl<StackPanel>("PalettePanel")!.IsVisible,"onda nativa sem paleta editável");
        speed.Value = 4;
        Click("Undo");
        Click("Undo");
        Check(SpectrumPicker.Rgb(60,1,.5)==0xffff00,"amarelo puro");
        Check(board.Colors[39] == original && !window.FindControl<Button>("Undo")!.IsEnabled,"histórico da interface");
        var picker = new Palette(0xff7848);
        var host = new Window { Content = picker, Width = 420, Height = 460 };
        host.Show();
        host.UpdateLayout();
        using var shot = new RenderTargetBitmap(new PixelSize(420,460));
        shot.Render(host);
        shot.Save(Path.ChangeExtension(args[1],"color.png"));
        var fields = ((Grid)picker.Children[1]).Children.Cast<StackPanel>().Select(p=>(TextBox)p.Children[1]).ToArray();
        fields[0].Text = "256";
        Check(!picker.Valid,"rejeita canal fora de 0–255");
        fields[0].Text = "32";
        Check(picker.Valid && picker.Value == 0x207848,"RGB atualiza a cor");
        fields[3].Text = "#00FF99";
        Check(picker.Valid && picker.Value == 0xff99 && fields[1].Text == "255","HEX atualiza RGB");
        host.Close();
        void Uniform(bool confirm)
        {
            Click("Uniform");
            var dialog = window.OwnedWindows.Single();
            var content = (StackPanel)dialog.Content!;
            var choice = (Palette)content.Children[1];
            choice.Set(0x49a1fa);
            Check(keys.All(k => board.Colors[k.Id] == 0x49a1fa),"prévia de cor no diálogo");
            var buttons = (StackPanel)content.Children[2];
            ((Button)buttons.Children[confirm ? 1 : 0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        }
        Click("Wasd");
        Click("ColorA");
        var colorDialog = window.OwnedWindows.Single();
        var colorBody = (StackPanel)colorDialog.Content!;
        ((Palette)colorBody.Children[1]).Set(0x14f2ae);
        Check(keys.All(k=>board.Colors[k.Id] == (top.Mask.Contains(k.Id) ? 0x14f2ae : before[k.Id])),
            "prévia do espectro limitada à seleção");
        colorDialog.Close(false);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Check(board.Colors.SequenceEqual(before),"cancelar o seletor não altera o fundo");
        Click("Advanced");
        Click("Add");
        Uniform(false);
        Check(board.Colors[39]==0xff6000,"cancelar recupera as camadas");
        Uniform(true);
        Check(keys.All(k => board.Colors[k.Id] == 0x49a1fa) && !speed.IsVisible,"aplicar em tudo sem velocidade");
        Click("Undo");
        Check(board.Colors[39]==0xff6000,"desfazer cor fixa restaura WASD");
        Click("Undo");
        EffectTile(1);
        window.Hide();
        Check(window.BackgroundIdle,"animação e detecção paradas ao ocultar");
        window.RestoreWindow();
        Check(!window.BackgroundIdle,"detecção retomada ao restaurar");
        Click("SendMars");
        var confirm = window.OwnedWindows.Single();
        var options = (StackPanel)((StackPanel)confirm.Content!).Children[1];
        Check(options.Children.OfType<TextBlock>().Single().Text!.Contains("nativo Onda"),"onda automática");
        confirm.Close(false);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Click("Undo");
        var profiles = window.FindControl<ComboBox>("Profiles")!;
        profiles.SelectedIndex = 0;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Check(board.Colors[39]==0xff6800 && board.Colors[1]==0x003cff && board.Colors[143]==0x003cff,"seleção rápida de perfil salvo");
        Click("SendMars");
        confirm = window.OwnedWindows.Single();
        options = (StackPanel)((StackPanel)confirm.Content!).Children[1];
        Check(!options.Children.OfType<CheckBox>().Any(),"perfil composto só oferece quadro fixo");
        confirm.Close(false);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        bmp.Render(window);
        bmp.Save(Path.ChangeExtension(args[1],"library.png"));
        window.AttachTray(false);
        window.Close();
        Check(!window.IsVisible && window.BackgroundIdle,"fechar na bandeja");
        window.RestoreWindow();
        Check(window.IsVisible && !window.BackgroundIdle,"restaurar da bandeja");
        bool closed = false;
        window.Closed += (_,_) => closed=true;
        window.Hide();
        window.ExitStudio();
        Check(closed,"sair pela bandeja encerra a janela");
        var english = new Studio(lib,new Preferences(false,true));
        english.Show();
        english.UpdateLayout();
        Check(english.FindControl<TextBlock>("BrightTitle")!.Text == "Brightness","editor em inglês");
        english.AttachTray(false);
        english.Close();
        Check(!english.IsVisible && english.BackgroundIdle,"fechar sem manter na bandeja");
        // Replay the Avalonia close notification without ending the Windows session.
        var shutdown = new Studio(lib,new Preferences());
        shutdown.Show();
        shutdown.AttachTray(false);
        shutdown.FindControl<TextBox>("ProfileName")!.Text = "Marte azul";
        shutdown.Close();
        void Notify(Studio owner, WindowCloseReason reason)
        {
            var notification = (WindowClosingEventArgs)Activator.CreateInstance(typeof(WindowClosingEventArgs),
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null,[reason,false],null)!;
            typeof(Window).GetMethod("OnClosing",System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .Invoke(owner,[notification]);
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Check(!notification.Cancel && !owner.IsVisible && owner.OwnedWindows.Count == 0,"sem diálogo na bandeja • "+reason);
        }
        Notify(shutdown,WindowCloseReason.OSShutdown);
        Notify(shutdown,WindowCloseReason.ApplicationShutdown);
        var recovered = lib.List().Single(n=>n.StartsWith("Recuperado "));
        Check(recovered.EndsWith("Marte azul") && ProfileLibrary.Read(lib.PathFor(recovered)).Layers.Length==1 &&
            ProfileLibrary.Read(lib.PathFor("Marte azul")).Layers.Length==2,"uma única recuperação sem sobrescrever o original");
        shutdown.ExitStudio();
        var unavailable = new Studio(lib,new Preferences());
        unavailable.Show();
        unavailable.AttachTray(false);
        unavailable.FindControl<TextBox>("ProfileName")!.Text="Rascunho";
        unavailable.Close();
        var missing = sandbox.CreateSubdirectory("missing");
        lib.Choose(missing.FullName);
        missing.Delete();
        File.WriteAllText(missing.FullName,"blocked");
        Notify(unavailable,WindowCloseReason.OSShutdown);
        lib.Choose(sandbox.FullName);
        Notify(unavailable,WindowCloseReason.OSShutdown);
        unavailable.ExitStudio();
        var manual = new Studio(lib,new Preferences());
        manual.Show();
        manual.AttachTray(false);
        manual.FindControl<TextBox>("ProfileName")!.Text="Teste";
        manual.Close();
        manual.ExitStudio();
        Check(manual.IsVisible && manual.OwnedWindows.Count==1,"saída manual restaura a janela para confirmar");
        manual.OwnedWindows.Single().Close(false);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        manual.FindControl<TextBox>("ProfileName")!.Text=Scene.Default.Name;
        manual.ExitStudio();
        sandbox.Delete(true);
    }
}
