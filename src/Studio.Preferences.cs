using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Threading;
using Microsoft.Win32;

namespace Phobos;

internal record Preferences(bool CloseToTray = true, bool English = false)
{
    static readonly string PathName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Phobos RGB","preferences.json");
    public static Preferences Read()
    {
        try { return JsonSerializer.Deserialize<Preferences>(File.ReadAllText(PathName)) ?? new(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return new(); }
    }
    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
        string temp = PathName + ".tmp";
        File.WriteAllText(temp,JsonSerializer.Serialize(this));
        File.Move(temp,PathName,true);
    }
}

public partial class Studio
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string AppName = "Phobos RGB";
    Preferences preferences = new();
    TrayIcon? tray;
    bool exiting;
    bool English { get; set; }
    string L(string pt, string en) => English ? en : pt;

    void SetupPreferences(Preferences? initial)
    {
        preferences = initial ?? Preferences.Read();
        English = preferences.English;
        SetIcon(Settings,"\uE713","",L("Configurações","Settings"));
        Settings.Click += async (_,_) => await ShowSettings();
    }

    async Task ShowSettings()
    {
        if (busy || OwnedWindows.Count > 0) return;
        try
        {
            using var existing = OperatingSystem.IsWindows() ? Registry.CurrentUser.OpenSubKey(RunKey) : null;
            bool startup = OperatingSystem.IsWindows() && existing?.GetValue(AppName) is string;
            var background = new CheckBox { Content=L("Fechar envia para a bandeja","Close to system tray"), IsChecked=preferences.CloseToTray };
            var login = new CheckBox { Content=L("Iniciar na bandeja com o Windows","Start in tray at Windows sign-in"), IsChecked=startup };
            var language = new ComboBox { ItemsSource=new[]{"Português (Brasil)","English"}, SelectedIndex=preferences.English ? 1 : 0, Width=230 };
            var panel = new StackPanel { Spacing=8, Children={
                background,login,
                new TextBlock { Text=L("Idioma após reiniciar o Phobos","Language after restarting Phobos") },
                language,
                new TextBlock { TextWrapping=Avalonia.Media.TextWrapping.Wrap,
                    Text=L("Na bandeja, a prévia e a detecção USB ficam pausadas. Use o botão direito no ícone para sair.",
                        "Preview and USB detection pause in the tray. Right-click the icon to quit.") },
                new TextBlock { Text=BuildLabel.Text }
            }};
            if (!await Prompt(L("Configurações","Settings"),panel,L("Salvar","Save"))) return;
            var next = new Preferences(background.IsChecked == true,language.SelectedIndex == 1);
            if (OperatingSystem.IsWindows() && startup != login.IsChecked)
            {
                using var key = Registry.CurrentUser.CreateSubKey(RunKey);
                if (login.IsChecked == true) key.SetValue(AppName,"\"" + Environment.ProcessPath + "\" --tray");
                else key.DeleteValue(AppName,false);
            }
            next.Save();
            preferences = next;
            Feedback.Text = next.English != English ? L("Saia pela bandeja e reabra para trocar o idioma.","Quit from the tray and reopen to change language.") :
                L("Configurações salvas.","Settings saved.");
        }
        catch (Exception ex) { Feedback.Text=ex.Message; }
    }

    internal void AttachTray(bool startHidden)
    {
        var open = new NativeMenuItem(L("Abrir Phobos RGB","Open Phobos RGB"));
        var settings = new NativeMenuItem(L("Configurações","Settings"));
        var quit = new NativeMenuItem(L("Sair","Quit"));
        open.Click += (_,_) => RestoreWindow();
        settings.Click += async (_,_) => { RestoreWindow(); await ShowSettings(); };
        quit.Click += (_,_) => ExitStudio();
        tray = new TrayIcon {
            Icon=Icon, ToolTipText=AppName, Menu=new NativeMenu { Items={open,settings,new NativeMenuItemSeparator(),quit} },
            IsVisible=true
        };
        tray.Clicked += (_,_) => RestoreWindow();
        Closed += (_,_) => { tray.Dispose(); tray=null; };
        if (startHidden) Opened += HideOnce;
    }
    void HideOnce(object? sender,EventArgs e)
    {
        Opened -= HideOnce;
        Dispatcher.UIThread.Post(Hide);
    }
    internal void RestoreWindow()
    {
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        if (OwnedWindows.Count > 0) OwnedWindows.First().Activate();
    }
    internal void ExitStudio()
    {
        if (busy || confirming || OwnedWindows.Count > 0) { RestoreWindow(); return; }
        if (saved != Fingerprint() || ProfileName.Text != Current.Name) RestoreWindow();
        exiting=true;
        Close();
    }
}
