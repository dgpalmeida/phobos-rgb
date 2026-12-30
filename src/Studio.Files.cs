using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace Phobos;

public partial class Studio
{
    bool confirming;
    string Fingerprint() => (Current with { Time = 0 }).Encode();
    static readonly FilePickerFileType Profile = new("Perfil Phobos") { Patterns = ["*.json"] };

    async Task<bool> Prompt(string title, Control body, string action, Func<bool>? valid = null)
    {
        var yes = new Button { Content = action, Background = Brush(0xff7848), Foreground = Brush(0x171014), IsDefault = true };
        var no = new Button { Content = "Cancelar", IsCancel = true };
        var dialog = new Window {
            Title = "Phobos RGB", Width = body is Palette ? 446 : 390, SizeToContent = SizeToContent.Height, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Brush(0x191b22),
            Content = new StackPanel { Margin = new Thickness(24), Spacing = 18, Children = {
                new TextBlock { Text = title, FontSize = 18 }, body,
                new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8, Children = { no, yes } } } }
        };
        Tip(no,"Fechar sem aplicar alterações");
        Tip(yes,action);
        no.Click += (_,_) => dialog.Close(false);
        yes.Click += (_,_) => { if (valid?.Invoke() != false) dialog.Close(true); };
        return await dialog.ShowDialog<bool>(this);
    }

    async Task Pick(bool b, bool uniform = false)
    {
        var picker = new Palette(b ? Active.B : Active.A);
        bool resume = playing;
        playing = false;
        Scene Draft(int rgb)
        {
            if (uniform) return Current.Uniform(rgb);
            return WithEdit(b ? Active with { B = rgb } : Active with { A = rgb });
        }
        void Show(int rgb)
        {
            preview = Draft(rgb);
            Engine.Render(preview,seconds,Board.Colors, !uniform && solo ? index : -1);
            Board.InvalidateVisual();
        }
        picker.Preview += Show;
        Show(picker.Value);
        if (uniform && (Current.Layers.Length > 1 || Active.Mask.Length < KeyCap.All.Length))
            picker.Children.Add(new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                Text = "Substitui a composição por uma cor em todas as teclas e na faixa LED. Ctrl+Z restaura a composição." });
        bool ok = await Prompt(uniform ? "Cor fixa em tudo" : b ? "Escolher cor B" : "Escolher cor A",
            picker, uniform ? "Aplicar em tudo" : "Usar cor", () => picker.Valid);
        preview = null;
        playing = resume;
        if (ok)
        {
            second = b;
            if (uniform)
            {
                history.Change(Current.Uniform(picker.Value));
                index = 0;
                advanced = solo = false;
                Select([]);
                Feedback.Text = "Cor fixa em todo o teclado e na faixa LED • Ctrl+Z desfaz.";
            }
            else SetColor(picker.Value);
        }
        Refresh();
    }

    async void ConfirmExit(object? sender, WindowClosingEventArgs e)
    {
        if (busy) { e.Cancel = true; return; }
        CommitName();
        if (saved == Fingerprint()) return;
        e.Cancel = true;
        if (confirming) return;
        confirming = true;
        bool close = await Prompt("Descartar alterações?", new TextBlock { Text = "Cancele para salvar o perfil antes de sair." }, "Descartar e sair");
        confirming = false;
        if (close) { saved = Fingerprint(); Dispatcher.UIThread.Post(Close); }
    }

    readonly ProfileLibrary library;
    bool busy, listing;
    string? selectedFile;

    void SetupLibrary()
    {
        SetIcon(ChooseFolder,"\uE838","","Escolher a pasta dos perfis. Arquivos antigos ficam onde estão.");
        SetIcon(ReloadProfiles,"\uE72C","","Atualizar a lista de perfis");
        SetIcon(Probe,"\uE839","Testar","Verificar o Mars e a soma da resposta sem gravar");
        SetIcon(SendMars,"\uE7F8","Aplicar no Mars","Gravar as cores do instante atual na memória do teclado");
        Probe.Click += async (_,_) => await Communicate(false);
        SendMars.Click += async (_,_) => await Communicate(true);
        ReloadProfiles.Click += (_,_) => Reload();
        ChooseFolder.Click += async (_,_) => {
            try
            {
                var picked = await StorageProvider.OpenFolderPickerAsync(new() {Title="Escolha a pasta dos perfis do Phobos"});
                if (picked.Count!=1 || picked[0].TryGetLocalPath() is not string path) return;
                library.Choose(path);
                selectedFile=null;
                Reload();
                Feedback.Text = "Pasta de perfis • " + library.Folder;
            }
            catch(Exception ex) { Feedback.Text = ex.Message; }
        };
        Profiles.SelectionChanged += async (_,_) => {
            if(listing || Profiles.SelectedItem is not string name) return;
            try { await LoadFile(library.PathFor(name)); }
            catch(Exception ex) { Feedback.Text = "Falha ao abrir • " + ex.Message; }
            finally { Reload(); }
        };
        Reload();
    }

    void Reload()
    {
        listing = true;
        try
        {
            var names = library.List();
            if (!Profiles.Items.Cast<string>().SequenceEqual(names)) Profiles.ItemsSource = names;
            Profiles.SelectedItem = names.FirstOrDefault(n=>string.Equals(n,selectedFile,StringComparison.OrdinalIgnoreCase));
            Profiles.PlaceholderText = names.Length==0 ? "Nenhum perfil salvo" : $"Perfis salvos ({names.Length})";
            Tip(Profiles,"Carregar uma cena no editor • " + library.Folder);
        }
        catch(Exception ex) { Feedback.Text = "Falha na biblioteca • " + ex.Message; }
        finally { listing=false; }
    }

    async Task LoadFile(string path)
    {
        CommitName();
        var next = ProfileLibrary.Read(path);
        if (Fingerprint() != saved && !await Prompt("Substituir o perfil atual?",
            new TextBlock { Text = "Há alterações que ainda não foram salvas." }, "Abrir perfil")) return;
        history.Change(next);
        if (Guide.IsVisible) ToggleGuide();
        seconds = next.Time;
        playing = false;
        ShowModes();
        saved = Fingerprint();
        selectedFile = Path.GetDirectoryName(path) == library.Folder && path.EndsWith(ProfileLibrary.Suffix,StringComparison.OrdinalIgnoreCase)
            ? Path.GetFileName(path)[..^ProfileLibrary.Suffix.Length] : null;
        Feedback.Text = "Perfil carregado • Aplicar no Mars grava a iluminação no teclado.";
    }

    async Task Open()
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new() { Title = "Abrir perfil", FileTypeFilter = [Profile] });
            if (files.Count!=1 || files[0].TryGetLocalPath() is not string path) return;
            await LoadFile(path);
            Reload();
        }
        catch (Exception ex) { Feedback.Text = "Falha ao abrir • " + ex.Message; }
    }

    async Task Save()
    {
        CommitName();
        try
        {
            var snapshot = Current with { Time = seconds };
            var path = library.PathFor(snapshot.Name);
            bool replace = File.Exists(path);
            if(replace && !await Prompt("Atualizar perfil?",new TextBlock {Text=path, TextWrapping=Avalonia.Media.TextWrapping.Wrap},"Substituir")) return;
            library.Save(snapshot,replace);
            selectedFile = snapshot.Name;
            saved = (snapshot with { Time = 0 }).Encode();
            Reload();
            Feedback.Text = "Perfil salvo • " + path;
        }
        catch (Exception ex) { Feedback.Text = "Falha ao salvar • " + ex.Message; }
    }

    async Task Communicate(bool apply)
    {
        if (busy || confirming) return;
        if (apply && (solo || draft != null))
        {
            Feedback.Text = "Saia de Isolar e conclua ou limpe a seleção antes de aplicar.";
            return;
        }
        CommitName();
        bool resume = playing;
        bool native = false;
        busy = true;
        playing = false;
        UpdateDevice();
        try
        {
            var snapshot = Current with {Time=seconds};
            if (apply)
            {
                bool animated = Current.Layers.Any(l=>l.Visible && l.Effect!=Phobos.Effect.Sólida);
                var text = animated ? $"Será gravado um quadro fixo em {seconds:0.00} s, sem movimento." :
                    "Serão gravadas as cores exibidas, incluindo a faixa LED.";
                text += "\n\nA gravação substitui a iluminação e as predefinições de efeitos do Mars na memória Flash. Não desconecte o teclado. O arquivo do Genesis permanece intacto.";
                var message = new TextBlock { Text=text,TextWrapping=Avalonia.Media.TextWrapping.Wrap };
                var body = new StackPanel {Spacing=12,Children={message}};
                if (MarsLighting.CanAnimate(snapshot))
                {
                    var layer = snapshot.Layers[0];
                    var option = new CheckBox {Content = $"{layer.Effect} nativa (experimental)"};
                    Tip(option,"Desmarcado grava uma imagem fixa. Marcado usa o efeito do próprio teclado.");
                    option.IsCheckedChanged += (_,_) => {
                        native = option.IsChecked == true;
                        string description = layer.Effect == Phobos.Effect.Onda
                            ? "Onda com as cores do teclado e direção aproximada."
                            : "Respiração usando a cor A.";
                        message.Text = native ? description + " Brilho e velocidade em cinco níveis. Este modo ainda não foi confirmado fisicamente." +
                            text[text.IndexOf('\n')..] : text;
                    };
                    body.Children.Add(option);
                }
                if (!await Prompt("Aplicar no Mars?",body,"Gravar iluminação")) return;
            }
            IsEnabled = false;
            Feedback.Text = apply ? "Gravando iluminação • não desconecte o Mars" : "Verificando comunicação HID…";
            await Task.Run(()=>MarsLighting.Run(apply ? snapshot : null,native));
            Feedback.Text = apply ? (native ? "Transferência confirmada • confira a animação no teclado." : "Mars confirmou o quadro fixo • 960 bytes verificados.") :
                "Mars respondeu • HID 0951:16C6 • versão 0100 • soma verificada.";
        }
        catch(Exception ex)
        {
            Feedback.Text = ex.Message + (apply ? " Gravação não confirmada. Verifique o teclado." : "");
        }
        finally
        {
            IsEnabled=true;
            busy=false;
            playing=resume;
            UpdateDevice();
            clock.Restart();
        }
    }
    protected override async void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.F1 || (e.Key == Key.Escape && Guide.IsVisible)) { ToggleGuide(); e.Handled = true; return; }
        if (e.Handled || ProfileName.IsKeyboardFocusWithin) return;
        if (e.KeyModifiers == KeyModifiers.Control)
        {
            switch (e.Key)
            {
                case Key.S: await Save(); break;
                case Key.O: await Open(); break;
                case Key.Z: Navigate(false); break;
                case Key.Y: Navigate(true); break;
                default: return;
            }
        }
        else if (e.Key == Key.Space) TogglePlay();
        else if (e.Key == Key.Escape) { Select([]); Refresh(); }
        else return;
        e.Handled = true;
    }
}
