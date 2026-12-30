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
    Layer Active => Current.Layers[index];
    int index = 1;
    bool updating, solo, second, playing = true;
    double seconds;
    Slider? adjusting;
    string saved = "";
    const string Help = "Clique ou arraste para selecionar  •  Botão direito define a origem  •  Ctrl+S salva o perfil";

    public Studio()
    {
        InitializeComponent();
        Effects.ItemsSource = Enum.GetNames<Effect>();
        Effects.SelectionChanged += (_,_) => {
            if (updating || Effects.SelectedIndex < 0) return;
            second = false;
            Change(Active with { Effect = (Effect)Effects.SelectedIndex });
        };
        AllKeys.Click += (_,_) => Select(KeyCap.All.Select(k => k.Id));
        Wasd.Click += (_,_) => Select([39,56,57,58]);
        Arrows.Click += (_,_) => Select([99,100,101,102]);
        Numbers.Click += (_,_) => Select(KeyCap.All.Where(k => k.X >= 18.5 && k.Id < 129).Select(k => k.Id));
        Strip.Click += (_,_) => Select(Enumerable.Range(129,15));
        ClearSelection.Click += (_,_) => Select([]);
        Board.Changed += SelectionChanged;
        Board.Origin += id => {
            Change(Active with {Origin = id});
            Feedback.Text = "Origem do efeito • " + KeyCap.ById[id].Label;
        };
        SetMask.Click += (_,_) => {
            if (Board.Selection.Count > 0) Change(Active with { Mask = Board.Selection.Order().ToArray() });
            Select([]);
        };
        ShowMask.Click += (_,_) => Select(Active.Mask);
        Add.Click += (_,_) => {
            if (Current.Layers.Length >= 16) return;
            var next = Layer.Create(Phobos.Effect.Sólida, Board.Selection.Count > 0 ? Board.Selection : null) with { A = 0xff7848 };
            index = 0;
            Apply([next, ..Current.Layers]);
            Select([]);
            LayerScroll.ScrollToHome();
        };
        Delete.Click += (_,_) => {
            if (Current.Layers.Length > 1) Apply(Current.Layers.Where((_,i) => i != index).ToArray());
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
        Bind(OpacityBar, v => Active with { Opacity = Math.Round(v)/100 });
        Bind(SpeedBar, v => Active with { Speed = v });
        Bind(AngleBar, v => Active with { Angle = Math.Round(v) });
        ColorA.Click += async (_,_) => await Pick(false);
        ColorB.Click += async (_,_) => await Pick(true);
        foreach (int rgb in new[] { 0xff444b, 0xff8540, 0xffd84d, 0x4ae48f, 0x22e2fc, 0x4376ff, 0x9456ff, 0xfd45bf, 0xffffff, 0x000000 })
        {
            var b = new Button { Background = Brush(rgb), CornerRadius = new CornerRadius(5),
                Margin = new Thickness(0,0,3,0), Padding = new Thickness(0), MinWidth = 0,
                HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
            ToolTip.SetTip(b, $"#{rgb:X6}");
            b.Click += (_,_) => SetColor(rgb);
            Swatches.Children.Add(b);
        }
        SizeChanged += (_,_) => Board.Height = Math.Clamp(Math.Min((Bounds.Width-84)*.32, Bounds.Height-558), 230, 480);
        timer.Tick += (_,_) => {
            double elapsed = clock.Elapsed.TotalSeconds;
            clock.Restart();
            if (!playing || WindowState == WindowState.Minimized) return;
            seconds += elapsed;
            if (seconds >= Scene.Duration)
            {
                if (Loop.IsChecked == true) seconds %= Scene.Duration;
                else { seconds = Scene.Duration; playing = false; }
            }
            Draw();
        };
        detect.Tick += (_,_) => UpdateDevice();
        Opened += (_,_) => { UpdateDevice(); detect.Start(); clock.Restart(); timer.Start(); };
        Closed += (_,_) => { timer.Stop(); detect.Stop(); };
        Closing += ConfirmExit;
        Refresh();
        SelectionChanged();
        saved = Fingerprint();
    }

    void UpdateDevice()
    {
        bool? present = Mars.Present();
        DeviceState.Text = present switch { true => "Mars detectado", false => "Desconectado", null => "Detecção indisponível" };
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
            if (Active == layer) return;
            var copy = Current.Layers.ToArray();
            copy[index] = layer;
            history.Change(Current with { Layers = copy }, adjusting == slider);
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
    void SelectionChanged()
    {
        int n = Board.Selection.Count;
        Count.Text = n == 0 ? "Clique ou arraste nas teclas" : $"{n} na seleção";
        SetMask.IsEnabled = ClearSelection.IsEnabled = n != 0;
        Feedback.Text = n == 0 ? Help : "Use + Camada para pintar a seleção ou Usar seleção para alterar a área do efeito atual.";
        Board.InvalidateVisual();
    }
    void Apply(Layer[] layers)
    {
        history.Change(Current with { Layers = layers });
        Refresh();
    }
    void Change(Layer next)
    {
        if (next == Active) return;
        var layers = Current.Layers.ToArray();
        layers[index] = next;
        Apply(layers);
    }
    void MoveLayer(int direction)
    {
        var layers = Current.Layers.ToArray();
        int dest = index + direction;
        if (dest < 0 || dest >= layers.Length) return;
        (layers[index], layers[dest]) = (layers[dest],layers[index]);
        index = dest;
        Apply(layers);
    }
    void Navigate(bool redo)
    {
        if (redo) history.Redo(); else history.Undo();
        solo = false;
        Refresh();
    }
    static SolidColorBrush Brush(int rgb) => new(Color.FromUInt32((uint)rgb | 0xff000000u));
    void Refresh()
    {
        updating = true;
        adjusting = null;
        index = Math.Clamp(index, 0, Current.Layers.Length-1);
        ProfileName.Text = Current.Name;
        LayerList.Children.Clear();
        for (int i=0; i<Current.Layers.Length; i++)
        {
            int row = i;
            var l = Current.Layers[i];
            var line = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            var label = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            label.Children.Add(new Border { Background = Brush(l.A), Width = 12, Height = 12, CornerRadius = new CornerRadius(4) });
            label.Children.Add(new TextBlock { Text = l.Effect.ToString(), VerticalAlignment = VerticalAlignment.Center });
            label.Children.Add(new TextBlock { Text = l.Mask.Length.ToString(), FontSize = 11, Foreground = Brush(0xb5b6c3), VerticalAlignment = VerticalAlignment.Center });
            var button = new Button { Content = label, Height = 40, Padding = new Thickness(10,0),
                Background = Brush(i==index ? 0x422b26 : 0x23252f),
                BorderBrush = Brush(i==index ? 0xff7848 : 0x292c36), BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left };
            button.Click += (_,_) => { index = row; second = false; Refresh(); };
            line.Children.Add(button);
            var toggle = new CheckBox { IsChecked = l.Visible, MinWidth = 28, Margin = new Thickness(8,0,0,0) };
            ToolTip.SetTip(toggle, "Exibir camada");
            toggle.Click += (_,_) => {
                var copy = Current.Layers.ToArray();
                copy[row] = copy[row] with { Visible = toggle.IsChecked == true };
                Apply(copy);
            };
            Grid.SetColumn(toggle,1);
            line.Children.Add(toggle);
            LayerList.Children.Add(line);
        }
        Add.IsEnabled = Current.Layers.Length < 16;
        Raise.IsEnabled = index > 0;
        Lower.IsEnabled = index < Current.Layers.Length-1;
        Delete.IsEnabled = Current.Layers.Length > 1;
        Solo.Foreground = Brush(solo ? 0xff814f : 0xe3e4ec);
        Effects.SelectedIndex = (int)Active.Effect;
        OpacityBar.Value = Active.Opacity * 100;
        SpeedBar.Value = Active.Speed;
        AngleBar.Value = Active.Angle;
        SpeedBar.IsEnabled = Active.Effect != Phobos.Effect.Sólida;
        AngleBar.IsEnabled = Active.Effect == Phobos.Effect.Onda;
        ColorB.IsEnabled = Active.Effect is not (Phobos.Effect.Sólida or Phobos.Effect.Respiração);
        if (!ColorB.IsEnabled) second = false;
        ColorButton(ColorA, Active.A, !second);
        ColorButton(ColorB, Active.B, second);
        PaletteHint.Text = "Amostras alteram a cor " + (second ? "B" : "A") + " · Clique no HEX para editar";
        GradientBar.Background = new LinearGradientBrush {
            StartPoint = new RelativePoint(0,0,RelativeUnit.Relative), EndPoint = new RelativePoint(1,0,RelativeUnit.Relative),
            GradientStops = [new GradientStop(Brush(Active.A).Color,0), new GradientStop(Brush(ColorB.IsEnabled ? Active.B : Active.A).Color,1)]
        };
        MaskCount.Text = $"Área  ·  {Active.Mask.Length} elementos";
        Values();
        updating = false;
        Draw();
    }
    void Values()
    {
        OpacityText.Text = $"{Active.Opacity:P0}";
        SpeedText.Text = SpeedBar.IsEnabled ? $"{Active.Speed:0.##}×" : "—";
        AngleLabel.Text = AngleBar.IsEnabled ? "Direção" : "Origem";
        AngleText.Text = AngleBar.IsEnabled ? $"{Active.Angle:0}°" :
            Active.Effect is Phobos.Effect.Sólida or Phobos.Effect.Respiração ? "—" : KeyCap.ById[Active.Origin].Label;
        Undo.IsEnabled = history.CanUndo;
        Redo.IsEnabled = history.CanRedo;
    }
    void ColorButton(Button b, int rgb, bool current)
    {
        b.Background = Brush(rgb);
        b.Content = $"#{rgb:X6}";
        b.Foreground = Brush((rgb >> 16)*.299 + ((rgb >> 8)&255)*.587 + (rgb&255)*.114 > 145 ? 0x101114 : 0xffffff);
        b.BorderThickness = new Thickness(current ? 2 : 0);
        b.BorderBrush = Brushes.White;
    }
    void SetColor(int rgb) => Change(second ? Active with {B=rgb} : Active with {A=rgb});
    void TogglePlay()
    {
        if (!playing && seconds >= Scene.Duration) seconds = 0;
        playing = !playing;
        clock.Restart();
        Draw();
    }
    void Draw()
    {
        Engine.Render(Current, seconds, Board.Colors, solo ? index : -1);
        Board.InvalidateVisual();
        updating = true;
        TimeBar.Value = seconds;
        ClockText.Text = seconds.ToString("00.00", CultureInfo.InvariantCulture) + " s";
        Play.Content = playing ? "Ⅱ" : "▶";
        updating = false;
    }
}
