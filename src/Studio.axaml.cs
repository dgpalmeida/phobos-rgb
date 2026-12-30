using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace Phobos;

public partial class Studio : Window
{
    readonly History history = new();
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    readonly DispatcherTimer detect = new() { Interval = TimeSpan.FromSeconds(4) };
    Scene Current => history.Current;
    // The last layer is always the full keyboard background. A selection is
    // only a draft until the first edit, so clicking never changes a profile.
    int BackgroundIndex => Current.Layers.Length - 1;
    Layer? draft;
    Layer Active => draft ?? Current.Layers[index];
    bool Full => BackgroundIndex >= 16;
    bool EditingLayer => draft == null && index < BackgroundIndex;
    int index;
    bool advanced;
    bool FixedMode => Current.Layers[^1].Effect == Phobos.Effect.Sólida;
    Scene? preview;
    bool updating, solo, playing = true;
    double seconds;
    Slider? adjusting;
    string saved = "";
    string Help => L("Clique em uma cor para editar • Selecione teclas para personalizar uma área • F1 abre a ajuda","Click a color to edit • Select keys to paint a region • F1 for help");

    public Studio() : this(new ProfileLibrary()) { }

    internal Studio(ProfileLibrary profiles, Preferences? initial = null)
    {
        library = profiles;
        InitializeComponent();
        using var icon = typeof(Studio).Assembly.GetManifestResourceStream("Phobos.Phobos.ico")!;
        Icon = new WindowIcon(icon);
        BuildLabel.Text = "PHOBOS   /   " + typeof(Studio).Assembly.GetName().Version!.ToString(3);
        SetupPreferences(initial);
        SetupControls();
        SetupLibrary();
        AllKeys.Click += (_,_) => Select(KeyCap.All.Select(k => k.Id));
        Wasd.Click += (_,_) => Select([39,56,57,58]);
        Arrows.Click += (_,_) => Select([99,100,101,102]);
        Numbers.Click += (_,_) => Select(KeyCap.All.Where(k => k.X >= 18.5 && k.Id < 129).Select(k => k.Id));
        Strip.Click += (_,_) => Select(Enumerable.Range(129,15));
        ClearSelection.Click += (_,_) => Select([]);
        Board.Changed += SelectionChanged;
        SetMask.Click += (_,_) => {
            if (index >= BackgroundIndex || Board.Selection.Count == 0) return;
            draft = null;
            Change(Active with { Mask = Board.Selection.Order().ToArray() });
            ResetSelection();
        };
        ShowMask.Click += (_,_) => Select(Active.Mask);
        Add.Click += (_,_) => {
            if (Full) return;
            var next = Layer.Create(Phobos.Effect.Sólida, Board.Selection.Count > 0 ? Board.Selection : null) with { A = 0xff6000 };
            index = 0;
            advanced = true;
            solo = false;
            ResetSelection();
            Apply([next, ..Current.Layers]);
            LayerScroll.ScrollToHome();
        };
        Delete.Click += (_,_) => {
            if (!EditingLayer) return;
            ResetSelection();
            solo = false;
            Apply(Current.Layers.Where((_,i) => i != index).ToArray());
        };
        Raise.Click += (_,_) => MoveLayer(-1);
        Lower.Click += (_,_) => MoveLayer(1);
        Solo.Click += (_,_) => { solo = !solo; Refresh(); };
        Undo.Click += (_,_) => Navigate(false);
        Redo.Click += (_,_) => Navigate(true);
        OpenFile.Click += async (_,_) => await Open();
        SaveFile.Click += async (_,_) => await Save();
        ProfileName.LostFocus += (_,_) => CommitName();
        ProfileName.KeyDown += (_,e) => { if (e.Key == Key.Enter) Board.Focus(); };
        Play.Click += (_,_) => TogglePlay();
        Restart.Click += (_,_) => { seconds = 0; clock.Restart(); Draw(); };
        TimeBar.ValueChanged += (_,_) => {
            if (updating) return;
            seconds = TimeBar.Value;
            playing = false;
            Draw();
        };
        Bind(BrightnessBar, _ => Active);
        Bind(OpacityBar, v => Active with { Opacity = Math.Round(v)/100 });
        Bind(SpeedBar, v => Active with { Speed = Math.Pow(2,v-3) });
        Bind(AngleBar, v => Active with { Angle = Math.Round(v) });
        ColorA.Click += async (_,_) => await Pick();
        foreach (int rgb in new[] { 0xff0000, 0xff6000, 0xffff00, 0x00ff00, 0x00ffff, 0x0000ff, 0x8000ff, 0xff00ff, 0xffffff, 0x000000 })
        {
            var b = new Button { Background = Brush(rgb), CornerRadius = new CornerRadius(5),
                Margin = new Thickness(0,0,3,0), Padding = new Thickness(0), MinWidth = 0,
                HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
            Tip(b, L($"Aplicar #{rgb:X6} à cor ativa",$"Use #{rgb:X6}"));
            b.Click += (_,_) => SetColor(rgb);
            Swatches.Children.Add(b);
        }
        SizeChanged += (_,_) => ResizeBoard();
        timer.Tick += (_,_) => {
            double elapsed = clock.Elapsed.TotalSeconds;
            clock.Restart();
            if (!playing || !Playback.IsVisible || WindowState == WindowState.Minimized) return;
            seconds += elapsed;
            if (seconds >= Scene.Duration)
            {
                if (Loop.IsChecked == true) seconds %= Scene.Duration;
                else { seconds = Scene.Duration; playing = false; }
            }
            Draw();
        };
        detect.Tick += (_,_) => UpdateDevice();
        Opened += (_,_) => SyncActivity();
        PropertyChanged += (_,e) => {
            if (e.Property == WindowStateProperty || e.Property == IsVisibleProperty) SyncActivity();
        };
        Closed += (_,_) => { timer.Stop(); detect.Stop(); };
        Closing += ConfirmExit;
        Refresh();
        SelectionChanged();
        saved = Fingerprint();
    }

    internal bool BackgroundIdle => !timer.IsEnabled && !detect.IsEnabled;
    void SyncActivity()
    {
        bool active = IsVisible && WindowState != WindowState.Minimized;
        if (active && !detect.IsEnabled) { UpdateDevice(); detect.Start(); }
        if (!active) detect.Stop();
        if (active && playing && Playback.IsVisible && !Guide.IsVisible && !busy)
        {
            if (!timer.IsEnabled) { clock.Restart(); timer.Start(); }
        }
        else timer.Stop();
    }
    void UpdateDevice()
    {
        bool? present = Mars.Present();
        DeviceState.Text = present switch { true => L("Mars detectado","Mars connected"), false => L("Desconectado","Disconnected"), null => L("Detecção indisponível","Detection unavailable") };
        Probe.IsEnabled = SendMars.IsEnabled = !busy && present == true;
        StatusDot.Fill = Brush(present == true ? 0x53dcaa : 0x898c9a);
    }
    void Bind(Slider slider, Func<double,Layer> update)
    {
        slider.AddHandler(PointerPressedEvent, (_,_) => adjusting = null, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        slider.AddHandler(PointerReleasedEvent, (_,_) => adjusting = null, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        slider.LostFocus += (_,_) => adjusting = null;
        slider.ValueChanged += (_,_) => {
            if (updating) return;
            var layer = update(slider.Value);
            var brightness = slider == BrightnessBar ? Math.Round(slider.Value)/5 : Current.Brightness;
            if (Active == layer && brightness == Current.Brightness) return;
            if (slider != BrightnessBar && draft != null) { Change(layer); return; }
            var next = slider == BrightnessBar ? Current with { Brightness = brightness } : WithEdit(layer);
            history.Change(next, adjusting == slider);
            adjusting = slider;
            Values();
            Draw();
        };
    }
    void CommitName()
    {
        string name = ProfileName.Text?.Trim() ?? "";
        if (name.Length == 0 || name.Any(char.IsControl)) name = Current.Name;
        ProfileName.Text = name;
        if (name != Current.Name) { history.Change(Current with { Name = name }); Values(); }
    }
    void Select(IEnumerable<int> ids)
    {
        Board.Selection.Clear();
        Board.Selection.UnionWith(ids);
        SelectionChanged();
    }
    void ResetSelection()
    {
        draft = null;
        Board.Selection.Clear();
        Count.Text = "";
        ClearSelection.IsEnabled = false;
        Feedback.Text = Help;
        Board.InvalidateVisual();
    }

    void ShowModes()
    {
        advanced = solo = false;
        ResetSelection();
        index = BackgroundIndex;
        Refresh();
    }

    void SelectionChanged()
    {
        int n = Board.Selection.Count;
        Count.Text = n == 0 ? "" : $"{n} sel.";
        ClearSelection.IsEnabled = n != 0;
        Board.InvalidateVisual();
        if (Board.Dragging) return;
        if (n == 0) { ShowModes(); return; }
        solo = false;
        draft = Layer.Create(Phobos.Effect.Sólida, Board.Selection.Order()) with { A = 0xff6000 };
        Feedback.Text = Full ? L("Limite de 16 camadas. Remova uma camada para criar outra.","Remove a layer first. Maximum 16 layers.") :
            L("Escolha uma cor para esta seleção. Limpar volta ao modo de fundo.","Pick a color for the selection. Clear to edit the background.");
        Refresh();
    }

    Scene WithEdit(Layer layer)
    {
        if (draft != null)
            return Full ? Current : Current with { Layers = [layer, ..Current.Layers] };
        var layers = Current.Layers.ToArray();
        layers[index] = layer;
        return Current with { Layers = layers };
    }
    void SetEffect(Effect effect)
    {
        if (draft != null || EditingLayer)
        {
            if (effect == Phobos.Effect.Sólida) Change(Active);
            return;
        }
        if (effect != Phobos.Effect.Sólida) playing = true;
        ResetSelection();
        Change(Active with { Effect = effect });
    }
    void Apply(Layer[] layers)
    {
        history.Change(Current with { Layers = layers });
        Refresh();
    }
    void Change(Layer next)
    {
        if (draft == null && next == Active) { Refresh(); return; }
        var scene = WithEdit(next);
        if (draft != null)
        {
            if (Full) return;
            draft = null;
            index = 0;
            Feedback.Text = L("Camada criada • Limpar volta ao fundo sem apagar as cores.","Layer created • Clear to return to the background.");
        }
        history.Change(scene);
        Refresh();
    }
    void MoveLayer(int direction)
    {
        var layers = Current.Layers.ToArray();
        int dest = index + direction;
        if (dest < 0 || dest >= BackgroundIndex || !EditingLayer) return;
        (layers[index], layers[dest]) = (layers[dest],layers[index]);
        index = dest;
        Apply(layers);
    }
    void Navigate(bool redo)
    {
        if (redo) history.Redo(); else history.Undo();
        solo = false;
        ShowModes();
    }
    static SolidColorBrush Brush(int rgb) => new(Color.FromUInt32((uint)rgb | 0xff000000u));
    void Refresh()
    {
        updating = true;
        adjusting = null;
        index = Math.Clamp(index, 0, advanced ? Math.Max(0,BackgroundIndex-1) : BackgroundIndex);
        ProfileName.Text = Current.Name;
        UpdateMode();
        LayerList.Children.Clear();
        for (int i=0; i<BackgroundIndex; i++)
        {
            int row = i;
            var l = Current.Layers[i];
            var line = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            var label = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            label.Children.Add(new Border { Background = Brush(l.A), Width = 12, Height = 12, CornerRadius = new CornerRadius(4) });
            label.Children.Add(new TextBlock { Text = Labels[(int)l.Effect], VerticalAlignment = VerticalAlignment.Center });
            label.Children.Add(new TextBlock { Text = Area(l), FontSize = 11, Foreground = Brush(0xb5b6c3), VerticalAlignment = VerticalAlignment.Center });
            var button = new Button { Content = label, Height = 40, Padding = new Thickness(10,0),
                Background = Brush(i==index && draft == null ? 0x422b26 : 0x23252f),
                BorderBrush = Brush(i==index && draft == null ? 0xff6000 : 0x292c36), BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left };
            button.Click += (_,_) => { ResetSelection(); index = row; Refresh(); };
            Tip(button, L("Editar ","Edit ") + Labels[(int)l.Effect] + " • " + Area(l));
            line.Children.Add(button);
            var toggle = new Button { Width = 35, Height = 36, Padding = new Thickness(0), Margin = new Thickness(5,0,0,0) };
            SetIcon(toggle, l.Visible ? "\uE7B3" : "\uED1A", "", l.Visible ? L("Ocultar camada","Hide layer") : L("Mostrar camada","Show layer"));
            toggle.Click += (_,_) => {
                var copy = Current.Layers.ToArray();
                copy[row] = copy[row] with { Visible = !copy[row].Visible };
                Apply(copy);
            };
            Grid.SetColumn(toggle,1);
            line.Children.Add(toggle);
            LayerList.Children.Add(line);
        }
        Add.IsEnabled = !Full;
        Raise.IsEnabled = EditingLayer && index > 0;
        Lower.IsEnabled = EditingLayer && index < BackgroundIndex-1;
        Delete.IsEnabled = Solo.IsEnabled = EditingLayer;
        ShowMask.IsEnabled = EditingLayer;
        SetMask.IsEnabled = index < BackgroundIndex && Board.Selection.Count > 0;
        Solo.Foreground = Brush(solo ? 0xff814f : 0xe3e4ec);
        BrightnessBar.Value = Current.Level();
        OpacityBar.Value = Active.Opacity * 100;
        SpeedBar.Value = Scene.Rate(Active);
        AngleBar.Value = Scene.Direction(Active)*90;
        SpeedBar.IsEnabled = Active.Effect != Phobos.Effect.Sólida;
        AngleBar.IsEnabled = Active.Effect == Phobos.Effect.Onda;
        ColorButton(ColorA, Active.A);
        PaletteHint.Text = L("Clique no código para editar RGB e HEX.","Click the code to edit RGB and HEX.");
        GradientBar.Background = Brush(Active.A);
        Values();
        updating = false;
        Draw();
    }
    void Values()
    {
        OpacityText.Text = L($"Opacidade  {Active.Opacity:P0}",$"Opacity  {Active.Opacity:P0}");
        BrightnessText.Text = Current.Level() == 0 ? L("Apagado","Off") : $"{Current.Level()} / 5";
        SpeedText.Text = $"{Scene.Rate(Active)} / 5";
        AngleText.Text = new[] {L("→ Direita","→ Right"), L("↓ Baixo","↓ Down"), L("← Esquerda","← Left"), L("↑ Cima","↑ Up")}[Scene.Direction(Active)];
        Undo.IsEnabled = history.CanUndo;
        Redo.IsEnabled = history.CanRedo;
    }
    void ColorButton(Button b, int rgb)
    {
        b.Background = Brush(rgb);
        b.Content = $"#{rgb:X6}";
        b.Foreground = Brush((rgb >> 16)*.299 + ((rgb >> 8)&255)*.587 + (rgb&255)*.114 > 145 ? 0x101114 : 0xffffff);
        b.BorderThickness = new Thickness(2);
        b.BorderBrush = Brushes.White;
    }
    void SetColor(int rgb) => Change(Active with {A=rgb});
    void TogglePlay()
    {
        if (!playing && seconds >= Scene.Duration) seconds = 0;
        playing = !playing;
        clock.Restart();
        Draw();
    }
    void Draw()
    {
        SyncActivity();
        Engine.Render(preview ?? Current, seconds, Board.Colors, solo && preview is null ? index : -1);
        Board.InvalidateVisual();
        updating = true;
        TimeBar.Value = seconds;
        ClockText.Text = seconds.ToString("00.00", CultureInfo.InvariantCulture) + " s";
        Play.Content = playing ? "Ⅱ" : "▶";
        updating = false;
    }
}
