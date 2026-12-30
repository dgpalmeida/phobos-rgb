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
            var layers = Current.Layers.ToArray();
            layers[index] = b ? Active with { B = rgb } : Active with { A = rgb };
            return Current with { Layers = layers };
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
        CommitName();
        if (saved == Fingerprint()) return;
        e.Cancel = true;
        if (confirming) return;
        confirming = true;
        bool close = await Prompt("Descartar alterações?", new TextBlock { Text = "Cancele para salvar o perfil antes de sair." }, "Descartar e sair");
        confirming = false;
        if (close) { saved = Fingerprint(); Dispatcher.UIThread.Post(Close); }
    }

    async Task Open()
    {
        try
        {
            CommitName();
            var files = await StorageProvider.OpenFilePickerAsync(new() { Title = "Abrir perfil", FileTypeFilter = [Profile] });
            if (files.Count != 1 || files[0].TryGetLocalPath() is not string path) return;
            if (new FileInfo(path).Length > 256_000) throw new InvalidDataException("Arquivo muito grande.");
            var next = Scene.Decode(await File.ReadAllTextAsync(path));
            if (Fingerprint() != saved && !await Prompt("Substituir o perfil atual?",
                new TextBlock { Text = "Há alterações que ainda não foram salvas." }, "Abrir perfil")) return;
            history.Change(next);
            advanced = next.Layers.Length > 1 || next.Layers[0].Mask.Length != KeyCap.All.Length;
            if (Guide.IsVisible) ToggleGuide();
            seconds = next.Time;
            solo = playing = second = false;
            index = 0;
            Select([]);
            Refresh();
            saved = Fingerprint();
            Feedback.Text = "Perfil aberto • prévia pausada no instante salvo.";
        }
        catch (Exception ex) { Feedback.Text = "Falha ao abrir • " + ex.Message; }
    }
    async Task Save()
    {
        CommitName();
        try
        {
            var snapshot = Current with { Time = seconds };
            var safe = string.Concat(snapshot.Name.Split(Path.GetInvalidFileNameChars()));
            var file = await StorageProvider.SaveFilePickerAsync(new() { Title = "Salvar perfil",
                SuggestedFileName = safe + ".phobos.json", DefaultExtension = "json", FileTypeChoices = [Profile], ShowOverwritePrompt = true });
            if (file?.TryGetLocalPath() is not string path) return;
            string temp = path + "." + Guid.NewGuid() + ".tmp";
            try
            {
                await File.WriteAllTextAsync(temp, snapshot.Encode());
                File.Move(temp,path,true);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
            saved = (snapshot with { Time = 0 }).Encode();
            Feedback.Text = "Perfil salvo no computador • " + file.Name;
        }
        catch (Exception ex) { Feedback.Text = "Falha ao salvar • " + ex.Message; }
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
