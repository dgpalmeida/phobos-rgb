using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Phobos;

public sealed class Palette : StackPanel
{
    readonly TextBox[] channels = [new(), new(), new()];
    readonly TextBox hex = new() { MaxLength = 7 };
    readonly Border sample = new() { Height = 46, CornerRadius = new CornerRadius(7) };
    readonly TextBlock status = new() { FontSize = 12 };
    readonly SpectrumPicker spectrum;
    readonly bool english;
    bool syncing;
    public int Value { get; private set; }
    public bool Valid { get; private set; }
    public event Action<int>? Preview;

    public Palette(int initial, bool english = false)
    {
        this.english = english;
        spectrum = new SpectrumPicker(english);
        Spacing = 10;
        Children.Add(spectrum);
        spectrum.Picked += rgb => Set(rgb);
        var fields = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*,1.65*") };
        string[] labels = ["R", "G", "B", "HEX"];
        for (int i = 0; i < 4; i++)
        {
            var box = i == 3 ? hex : channels[i];
            if (i < 3) box.MaxLength = 3;
            var area = new StackPanel { Spacing = 5, Margin = new Thickness(3,0) };
            area.Children.Add(new TextBlock { Text = labels[i], FontWeight = FontWeight.SemiBold });
            area.Children.Add(box);
            ToolTip.SetTip(box, english ? (i==3 ? "Six digits, e.g. #FF7848" : "Value from 0 to 255") : i==3 ? "Seis dígitos, por exemplo #FF7848" : "Intensidade de 0 a 255");
            Grid.SetColumn(area,i);
            fields.Children.Add(area);
            box.TextChanging += (_,_) => {
                if (syncing) return;
                if (box == hex)
                {
                    string input = box.Text ?? "";
                    if (input.StartsWith('#')) input = input[1..];
                    if (input.Length == 6 && int.TryParse(input, NumberStyles.AllowHexSpecifier, null, out int color))
                        Set(color, hex);
                    else Invalid(english ? "Enter six hexadecimal digits." : "HEX precisa de seis dígitos de 0 a 9 ou A a F.");
                }
                else
                {
                    int color = 0;
                    foreach (var c in channels)
                    {
                        if (!byte.TryParse(c.Text, NumberStyles.None, null, out var v))
                        {
                            Invalid(english ? "Enter RGB values from 0 to 255." : "Preencha R, G e B com números de 0 a 255.");
                            return;
                        }
                        color = color * 256 + v;
                    }
                    Set(color, box);
                }
            };
        }
        Children.Add(fields);
        Children.Add(sample);
        Children.Add(status);
        Set(initial);
    }

    void Invalid(string message)
    {
        Valid = false;
        status.Foreground = Brushes.Coral;
        status.Text = message;
    }

    public void Set(int rgb, TextBox? source = null)
    {
        syncing = true;
        Value = rgb;
        Valid = true;
        for (int i = 0; i < 3; i++)
            if (source != channels[i]) channels[i].Text = ((rgb >> (16 - 8*i)) & 255).ToString();
        if (source != hex) hex.Text = $"#{rgb:X6}";
        sample.Background = new SolidColorBrush(Color.FromUInt32(0xff000000u | (uint)rgb));
        spectrum.Current = rgb;
        spectrum.InvalidateVisual();
        status.Foreground = Brushes.LightGray;
        status.Text = english ? "Drag to pick a color. Adjust lightness on the right." : "Arraste no espectro ou ajuste a luminosidade à direita.";
        syncing = false;
        Preview?.Invoke(rgb);
    }
}

public sealed class SpectrumPicker : Control
{
    const double X = 8, Y = 10, W = 320, H = 156, Bar = 346;
    double hue, saturation, light;
    bool dragging, luminance;
    public event Action<int>? Picked;
    public int Current
    {
        set
        {
            if (dragging) return;
            var c = Color.FromUInt32(0xff000000u | (uint)value).ToHsl();
            if (c.S > 0) hue = c.H;
            saturation = c.S;
            light = c.L;
        }
    }
    public SpectrumPicker(bool english = false)
    {
        Width = 380;
        Height = 176;
        Cursor = new Cursor(StandardCursorType.Cross);
        ToolTip.SetTip(this,english ? "Hue across, saturation down. The bar adjusts lightness." : "Matiz na horizontal, saturação na vertical. A barra vai de branco a preto.");
    }
    internal static int Rgb(double h, double s, double l)
    {
        var c = new HslColor(1,h,s,l).ToRgb();
        return c.R << 16 | c.G << 8 | c.B;
    }
    void Update(Point p)
    {
        double y = Math.Clamp((p.Y-Y)/H,0,1);
        if (luminance) light = 1-y;
        else
        {
            hue = Math.Clamp((p.X-X)/W,0,1)*360;
            saturation = 1-y;
            if (light is 0 or 1) light = .5;
        }
        Picked?.Invoke(Rgb(hue,saturation,light));
        InvalidateVisual();
    }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        var p = e.GetPosition(this);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || p.Y < Y || p.Y > Y+H) return;
        luminance = p.X >= Bar;
        if (!luminance && (p.X < X || p.X > X+W)) return;
        dragging = true;
        e.Pointer.Capture(this);
        Update(p);
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        if (dragging) Update(e.GetPosition(this));
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        dragging = false;
        e.Pointer.Capture(null);
    }
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) => dragging = false;

    public override void Render(DrawingContext ctx)
    {
        var rainbow = new LinearGradientBrush { StartPoint = RelativePoint.TopLeft, EndPoint = new RelativePoint(1,0,RelativeUnit.Relative) };
        for (int i=0;i<=6;i++) rainbow.GradientStops.Add(new GradientStop(new HslColor(1,i*60,1,.5).ToRgb(),i/6d));
        var rect = new Rect(X,Y,W,H);
        ctx.FillRectangle(rainbow,rect);
        ctx.FillRectangle(new LinearGradientBrush {
            StartPoint = RelativePoint.TopLeft, EndPoint = new RelativePoint(0,1,RelativeUnit.Relative),
            GradientStops = [new(Color.FromArgb(0,128,128,128),0),new(Colors.Gray,1)]
        },rect);
        ctx.FillRectangle(new LinearGradientBrush {
            StartPoint = RelativePoint.TopLeft, EndPoint = new RelativePoint(0,1,RelativeUnit.Relative),
            GradientStops = [new(Colors.White,0),new(new HslColor(1,hue,saturation,.5).ToRgb(),.5),new(Colors.Black,1)]
        },new Rect(Bar,Y,16,H));
        var cursor = new Point(X+W*hue/360,Y+H*(1-saturation));
        double y = Y+H*(1-light);
        foreach (var pen in new[] {new Pen(Brushes.Black,4),new Pen(Brushes.White,2)})
        {
            ctx.DrawEllipse(null,pen,cursor,5,5);
            ctx.DrawRectangle(null,pen,new Rect(Bar-3,y-2,22,4));
        }
    }
}
