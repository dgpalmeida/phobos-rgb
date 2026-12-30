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
        var no = new Button { Content = L("Cancelar","Cancel"), IsCancel = true };
        var dialog = new Window {
            Title = "Phobos RGB", Width = body is Palette ? 446 : 390, SizeToContent = SizeToContent.Height, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Brush(0x191b22),
            Content = new StackPanel { Margin = new Thickness(24), Spacing = 18, Children = {
                new TextBlock { Text = title, FontSize = 18 }, body,
                new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8, Children = { no, yes } } } }
        };
        Tip(no,L("Fechar sem aplicar alterações","Close without changes"));
        Tip(yes,action);
        no.Click += (_,_) => dialog.Close(false);
        yes.Click += (_,_) => { if (valid?.Invoke() != false) dialog.Close(true); };
        return await dialog.ShowDialog<bool>(this);
    }

    async Task Pick(bool uniform = false)
    {
        var picker = new Palette(Active.A,English);
        bool resume = playing;
        playing = false;
        Scene Draft(int rgb)
        {
            if (uniform) return Current.Uniform(rgb);
            return WithEdit(Active with { A = rgb });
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
                Text = L("Substitui a composição por uma cor em todas as teclas e na faixa LED. Ctrl+Z restaura a composição.","Replaces all layers with a single color. Ctrl+Z restores the previous design.") });
        bool ok = await Prompt(uniform ? L("Cor fixa em tudo","Solid on all keys") : L("Escolher cor","Choose color"),
            picker, uniform ? L("Aplicar em tudo","Apply to all") : L("Usar cor","Use color"), () => picker.Valid);
        preview = null;
        playing = resume;
        if (ok)
        {
            if (uniform)
            {
                history.Change(Current.Uniform(picker.Value));
                index = 0;
                advanced = solo = false;
                Select([]);
                Feedback.Text = L("Cor fixa em todo o teclado e na faixa LED • Ctrl+Z desfaz.","Solid color on all keys and lights • Ctrl+Z to undo.");
            }
            else SetColor(picker.Value);
        }
        Refresh();
    }

    async void ConfirmExit(object? sender, WindowClosingEventArgs e)
    {
        // Windows can request shutdown while the owner is hidden in the tray.
        // A modal prompt cannot be shown then, and must not block session end.
        if (e.CloseReason is WindowCloseReason.OSShutdown or WindowCloseReason.ApplicationShutdown)
        {
            CommitName();
            if (saved != Fingerprint())
            {
                try
                {
                    var prefix = L("Recuperado", "Recovered") + DateTime.Now.ToString(" yyyyMMdd-HHmmss-fff ");
                    var name = string.Concat(Current.Name.Take(48-prefix.Length)
                        .Where(c => !Path.GetInvalidFileNameChars().Contains(c))).TrimEnd(' ','.');
                    library.Save(Current with { Name = prefix + (name.Length == 0 ? "Phobos" : name), Time = seconds },false);
                    saved = Fingerprint();
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
                {
                    // The profile folder may be unavailable during sign-out.
                    System.Diagnostics.Trace.TraceWarning("Profile recovery failed: {0}", ex.GetType().Name);
                }
            }
            return;
        }
        if (busy) { e.Cancel = true; return; }
        if (!exiting && tray != null && preferences.CloseToTray &&
            e.CloseReason is WindowCloseReason.WindowClosing or WindowCloseReason.Undefined)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        exiting = false;
        CommitName();
        if (saved == Fingerprint()) return;
        e.Cancel = true;
        if (confirming || !IsVisible) return;
        confirming = true;
        bool close = await Prompt(L("Descartar alterações?","Discard changes?"), new TextBlock { Text = L("Cancele para salvar o perfil antes de sair.","Cancel to save your profile before quitting.") }, L("Descartar e sair","Discard and quit"));
        confirming = false;
        if (close) { saved = Fingerprint(); Dispatcher.UIThread.Post(ExitStudio); }
    }

    readonly ProfileLibrary library;
    bool busy, listing;
    string? selectedFile;

    void SetupLibrary()
    {
        SetIcon(ChooseFolder,"\uE838","",L("Escolher a pasta dos perfis. Arquivos antigos ficam onde estão.","Choose a profile folder. Existing files stay in place."));
        SetIcon(ReloadProfiles,"\uE72C","",L("Atualizar a lista de perfis","Refresh profile list"));
        SetIcon(Probe,"\uE839",L("Testar","Test"),L("Verificar o Mars e a soma da resposta sem gravar","Verify device identity and response checksum without writing"));
        SetIcon(SendMars,"\uE7F8",L("Aplicar no Mars","Apply to Mars"),L("Gravar a iluminação fixa ou o efeito nativo na memória do teclado","Write lighting to keyboard memory"));
        Probe.Click += async (_,_) => await Communicate(false);
        SendMars.Click += async (_,_) => await Communicate(true);
        ReloadProfiles.Click += (_,_) => Reload();
        ChooseFolder.Click += async (_,_) => {
            try
            {
                var picked = await StorageProvider.OpenFolderPickerAsync(new() {Title=L("Escolha a pasta dos perfis do Phobos","Choose the Phobos profile folder")});
                if (picked.Count!=1 || picked[0].TryGetLocalPath() is not string path) return;
                library.Choose(path);
                selectedFile=null;
                Reload();
                Feedback.Text = L("Pasta de perfis • ","Profile folder • ") + library.Folder;
            }
            catch(Exception ex) { Feedback.Text = ex.Message; }
        };
        Profiles.SelectionChanged += async (_,_) => {
            if(listing || Profiles.SelectedItem is not string name) return;
            try { await LoadFile(library.PathFor(name)); }
            catch(Exception ex) { Feedback.Text = L("Falha ao abrir • ","Could not open • ") + ex.Message; }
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
            Profiles.PlaceholderText = names.Length==0 ? L("Nenhum perfil salvo","No profiles saved") : L($"Perfis salvos ({names.Length})",$"Saved profiles ({names.Length})");
            Tip(Profiles,L("Carregar uma cena no editor • ","Load profile • ") + library.Folder);
        }
        catch(Exception ex) { Feedback.Text = L("Falha na biblioteca • ","Library error • ") + ex.Message; }
        finally { listing=false; }
    }

    async Task LoadFile(string path)
    {
        CommitName();
        var next = ProfileLibrary.Read(path);
        next.ValidateModes();
        var mode = next.Layers[^1];
        next = next with { Brightness = next.Level()/5d, Layers = [..next.Layers.SkipLast(1),
            mode with { Speed = Math.Pow(2,Scene.Rate(mode)-3), Angle = Scene.Direction(mode)*90 }] };
        if (Fingerprint() != saved && !await Prompt(L("Substituir o perfil atual?","Replace current profile?"),
            new TextBlock { Text = L("Há alterações que ainda não foram salvas.","You have unsaved changes.") }, L("Abrir perfil","Open profile"))) return;
        history.Change(next);
        if (Guide.IsVisible) ToggleGuide();
        seconds = next.Time;
        playing = true;
        ShowModes();
        saved = Fingerprint();
        selectedFile = Path.GetDirectoryName(path) == library.Folder && path.EndsWith(ProfileLibrary.Suffix,StringComparison.OrdinalIgnoreCase)
            ? Path.GetFileName(path)[..^ProfileLibrary.Suffix.Length] : null;
        Feedback.Text = L("Perfil carregado • Aplicar no Mars grava a iluminação no teclado.","Profile loaded • Apply to Mars writes to the keyboard.");
    }

    async Task Open()
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new() { Title = L("Abrir perfil","Open profile"), FileTypeFilter = [Profile] });
            if (files.Count!=1 || files[0].TryGetLocalPath() is not string path) return;
            await LoadFile(path);
            Reload();
        }
        catch (Exception ex) { Feedback.Text = L("Falha ao abrir • ","Could not open • ") + ex.Message; }
    }

    async Task Save()
    {
        CommitName();
        try
        {
            var snapshot = Current with { Time = seconds };
            var path = library.PathFor(snapshot.Name);
            bool replace = File.Exists(path);
            if(replace && !await Prompt(L("Atualizar perfil?","Update profile?"),new TextBlock {Text=path, TextWrapping=Avalonia.Media.TextWrapping.Wrap},L("Substituir","Replace"))) return;
            library.Save(snapshot,replace);
            selectedFile = snapshot.Name;
            saved = (snapshot with { Time = 0 }).Encode();
            Reload();
            Feedback.Text = L("Perfil salvo • ","Profile saved • ") + path;
        }
        catch (Exception ex) { Feedback.Text = L("Falha ao salvar • ","Could not save • ") + ex.Message; }
    }

    async Task Communicate(bool apply)
    {
        if (busy || confirming) return;
        if (apply && (solo || draft != null))
        {
            Feedback.Text = L("Saia de Isolar e conclua ou limpe a seleção antes de aplicar.","Leave isolation and finish or clear the selection before applying.");
            return;
        }
        CommitName();
        bool resume = playing;
        busy = true;
        playing = false;
        UpdateDevice();
        try
        {
            var snapshot = Current with {Time=seconds};
            if (apply)
            {
                snapshot.ValidateModes();
                var mode = snapshot.Layers[^1].Effect;
                var text = snapshot.Level() == 0 ? L("Apagar todas as teclas e a faixa LED. Aplique novamente com brilho para reacender.","Turn off all keys and lights. Apply again with brightness to turn on.") :
                    mode == Phobos.Effect.Sólida ? L("Gravar as cores fixas das teclas e da faixa LED.","Save solid colors for all keys and lights.") :
                    L($"Gravar o efeito nativo {mode} no teclado inteiro. As camadas fixas ficam guardadas no perfil.",$"Write native {Labels[(int)mode]} to the whole keyboard. Solid layers stay in the profile.") +
                    (mode == Phobos.Effect.Onda ? "" : L(" Efeito experimental neste Mars."," Experimental on this Mars."));
                text += L("\n\nA gravação substitui a iluminação e as predefinições de efeitos do Mars na memória Flash. Não desconecte o teclado.","\n\nThis overwrites lighting and effect presets in flash memory. Keep the keyboard connected.");
                var body = new StackPanel {Children={new TextBlock { Text=text,TextWrapping=Avalonia.Media.TextWrapping.Wrap }}};
                if (!await Prompt(L("Aplicar no Mars?","Apply to Mars?"),body,L("Gravar iluminação","Write lighting"))) return;
            }
            IsEnabled = false;
            Feedback.Text = apply ? L("Gravando iluminação • não desconecte o Mars","Writing lighting • keep Mars connected") : L("Verificando comunicação HID…","Checking HID…");
            await Task.Run(()=>MarsLighting.Run(apply ? snapshot : null));
            Feedback.Text = apply ? L("Mars confirmou a iluminação • 960 bytes verificados.","Mars confirmed lighting • 960 bytes verified.") :
                L("Mars respondeu • HID 0951:16C6 • versão 0100 • soma verificada.","Mars responded • HID 0951:16C6 • revision 0100 • checksum verified.");
        }
        catch(Exception ex)
        {
            Feedback.Text = ex.Message + (apply ? L(" Gravação não confirmada. Verifique o teclado."," Write not confirmed. Check the keyboard.") : "");
        }
        finally
        {
            IsEnabled=true;
            busy=false;
            playing=resume;
            SyncActivity();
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
