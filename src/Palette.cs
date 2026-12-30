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
    readonly Honeycomb comb = new();
    bool syncing;
    public int Value { get; private set; }
    public bool Valid { get; private set; }
    public event Action<int>? Preview;

    public Palette(int initial)
    {
        Spacing = 10;
        Children.Add(comb);
        comb.Picked += rgb => Set(rgb);
        var fields = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*,1.65*") };
        string[] labels = ["R", "G", "B", "HEX"];
        for (int i = 0; i < 4; i++)
        {
            var box = i == 3 ? hex : channels[i];
            if (i < 3) box.MaxLength = 3;
            var area = new StackPanel { Spacing = 5, Margin = new Thickness(3,0) };
            area.Children.Add(new TextBlock { Text = labels[i], FontWeight = FontWeight.SemiBold });
            area.Children.Add(box);
            ToolTip.SetTip(box, i==3 ? "Seis dígitos, por exemplo #FF7848" : "Intensidade de 0 a 255");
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
                    else Invalid("HEX precisa de seis dígitos de 0 a 9 ou A a F.");
                }
                else
                {
                    int color = 0;
                    foreach (var c in channels)
                    {
                        if (!byte.TryParse(c.Text, NumberStyles.None, null, out var v))
                        {
                            Invalid("Preencha R, G e B com números de 0 a 255.");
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
        comb.Current = rgb;
        comb.InvalidateVisual();
        status.Foreground = Brushes.LightGray;
        status.Text = "Escolha na colmeia ou digite RGB e HEX.";
        syncing = false;
        Preview?.Invoke(rgb);
    }
}

public sealed class Honeycomb : Control
{
    record Cell(Point Point, int Color, StreamGeometry Shape);
    readonly List<Cell> cells = [];
    public int Current { get; set; }
    public event Action<int>? Picked;
    int hover = -1;
    public Honeycomb()
    {
        Width = 380;
        Height = 250;
        Cursor = new Cursor(StandardCursorType.Hand);
        for (int row=0; row<10; row++)
        {
            for (int col=0; col<16-(row%2); col++)
            {
                double hue = (col + .5*(row%2))*360/16;
                double saturation = Math.Min(1, .22 + row*.2);
                double value = 1 - Math.Max(0,row-4)*.15;
                if (row == 9) { saturation = 0; value = 1 - col/14d; }
                var rgb = new HsvColor(1,hue,saturation,value).ToRgb();
                var center = new Point(17.5 + (col+.5*(row%2))*23, 18 + row*23.5);
                var shape = new StreamGeometry();
                using (var path = shape.Open())
                {
                    for (int i=0; i<6; i++)
                    {
                        double angle = i*Math.PI/3;
                        var point = center + new Point(12*Math.Sin(angle),14*Math.Cos(angle));
                        if (i==0) path.BeginFigure(point,true); else path.LineTo(point);
                    }
                    path.EndFigure(true);
                }
                cells.Add(new(center, (rgb.R<<16)|(rgb.G<<8)|rgb.B, shape));
            }
        }
        ToolTip.SetTip(this,"Clique em uma cor. A última linha vai de branco a preto.");
    }
    int Hit(Point p) => cells.FindIndex(c => c.Shape.FillContains(p));
    protected override void OnPointerMoved(PointerEventArgs e) { hover = Hit(e.GetPosition(this)); InvalidateVisual(); }
    protected override void OnPointerExited(PointerEventArgs e) { hover = -1; InvalidateVisual(); }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        int i = Hit(e.GetPosition(this));
        if (i >= 0) Picked?.Invoke(cells[i].Color);
    }
    public override void Render(DrawingContext ctx)
    {
        for (int i=0; i<cells.Count; i++)
        {
            var c = cells[i];
            var brush = new SolidColorBrush(Color.FromUInt32(0xff000000u | (uint)c.Color));
            ctx.DrawGeometry(brush, i == hover || c.Color == Current ? new Pen(Brushes.White,2) : null,c.Shape);
            if (c.Color == Current) ctx.DrawEllipse(Brushes.Black,new Pen(Brushes.White,1.5),c.Point,4,4);
        }
    }
}
