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
            Title = "Phobos RGB", Width = 390, SizeToContent = SizeToContent.Height, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Brush(0x191b22),
            Content = new StackPanel { Margin = new Thickness(24), Spacing = 18, Children = {
                new TextBlock { Text = title, FontSize = 18 }, body,
                new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8, Children = { no, yes } } } }
        };
        no.Click += (_,_) => dialog.Close(false);
        yes.Click += (_,_) => { if (valid?.Invoke() != false) dialog.Close(true); };
        return await dialog.ShowDialog<bool>(this);
    }

    async Task Pick(bool b)
    {
        second = b;
        Refresh();
        var hex = new TextBox { Text = (b ? Active.B : Active.A).ToString("X6"), MaxLength = 7 };
        var sample = new Border { Height = 40, CornerRadius = new CornerRadius(7) };
        var hint = new TextBlock();
        int rgb = 0;
        bool Check()
        {
            var code = (hex.Text ?? "").TrimStart('#');
            bool valid = code.Length == 6 && int.TryParse(code, System.Globalization.NumberStyles.AllowHexSpecifier,null,out rgb);
            sample.Background = Brush(valid ? rgb : 0);
            hint.Text = valid ? "Cor hexadecimal · #" + code.ToUpperInvariant() : "Digite seis caracteres de 0 a 9 ou de A a F.";
            return valid;
        }
        hex.TextChanged += (_,_) => Check();
        Check();
        if (await Prompt(b ? "Editar cor B" : "Editar cor A",
            new StackPanel { Spacing = 8, Children = { sample, hex, hint } }, "Aplicar", Check)) SetColor(rgb);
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
        else if (e.Key == Key.Escape) Select([]);
        else return;
        e.Handled = true;
    }
}
