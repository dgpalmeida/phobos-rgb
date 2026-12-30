using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using System.Globalization;

namespace Phobos;

public sealed class Keyboard : Control
{
    public readonly int[] Colors = new int[144];
    public readonly HashSet<int> Selection = [];
    public event Action? Changed;
    public event Action<int>? Origin;
    public bool ChoosingCenter { get; set; }
    bool dragging, remove;
    public bool Dragging => dragging;
    int focus;
    int hover = -1;
    readonly Dictionary<int, FormattedText> labels = [];
    double previousUnit;
    double Unit => Math.Min(Bounds.Width / 23.1, Bounds.Height / 7.42);
    Rect Box(KeyCap k) => new((Bounds.Width - 22.5*Unit)/2 + k.X*Unit,
        (Bounds.Height - 7.04*Unit)/2 + k.Y*Unit, k.W*Unit, k.H*Unit);

    public Keyboard()
    {
        Focusable = true;
        Cursor = new Cursor(StandardCursorType.Hand);
        ToolTip.SetTip(this,"Clique ou arraste para selecionar. Botão direito define a origem do efeito.");
    }

    public override void Render(DrawingContext ctx)
    {
        ctx.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        if (Unit < 1) return;
        if (Unit != previousUnit) { labels.Clear(); previousUnit = Unit; }
        foreach (var k in KeyCap.All)
        {
            bool strip = k.Id >= 129;
            bool selected = Selection.Contains(k.Id);
            var r = Box(k).Deflate(strip ? 1 : Unit * .065);
            int rgb = Colors[k.Id];
            SolidColorBrush Tint(int opacity) => new(Color.FromUInt32((uint)(opacity << 24 | rgb)));
            var radius = strip ? 2 : Unit * .115;
            ctx.DrawRectangle(Tint(strip ? 55 : 28), null, r.Inflate(strip ? 1 : 2), radius+2, radius+2);
            ctx.DrawRectangle(new SolidColorBrush(Color.FromRgb(21,22,29)), null, r, radius, radius);
            ctx.DrawRectangle(Tint(strip ? 235 : selected ? 115 : 54),
                new Pen(Tint(195), strip ? 1 : 1.35), r, radius, radius);
            if (!strip)
            {
                var bar = new Rect(r.X+radius, r.Bottom-2.3, r.Width-radius*2, 1.7);
                ctx.DrawRectangle(Tint(240), null, bar, 1, 1);
                if (!labels.TryGetValue(k.Id, out var text))
                {
                    var font = new Typeface("Segoe UI", FontStyle.Normal, FontWeight.SemiBold);
                    text = new FormattedText(k.Label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                        font, Math.Clamp(Unit * (k.Label.Length > 3 ? .235 : .28), 9, 15), Brushes.White);
                    labels.Add(k.Id, text);
                }
                ctx.DrawText(text, new Point(r.Center.X - text.Width/2, r.Center.Y-text.Height/2-1));
            }
            if (selected || hover == k.Id || (IsKeyboardFocusWithin && KeyCap.All[focus].Id == k.Id))
                ctx.DrawRectangle(null, new Pen(selected ? Brushes.White : Brushes.Coral, 2), r.Inflate(1), radius, radius);
        }
    }

    int At(Point p) => Array.FindIndex(KeyCap.All, k => Box(k).Contains(p));
    void SelectAt(int idx)
    {
        focus = idx;
        var id = KeyCap.All[idx].Id;
        if (remove ? Selection.Remove(id) : Selection.Add(id)) Changed?.Invoke();
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var i = At(e.GetPosition(this));
        if (i < 0) return;
        if (ChoosingCenter || e.GetCurrentPoint(this).Properties.IsRightButtonPressed)
        {
            Origin?.Invoke(KeyCap.All[i].Id);
            return;
        }
        Focus();
        remove = Selection.Contains(KeyCap.All[i].Id);
        dragging = true;
        e.Pointer.Capture(this);
        SelectAt(i);
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        hover = At(e.GetPosition(this));
        if (dragging && hover >= 0) SelectAt(hover);
        InvalidateVisual();
    }
    protected override void OnPointerExited(PointerEventArgs e) { hover = -1; InvalidateVisual(); }
    protected override void OnPointerReleased(PointerReleasedEventArgs e) { EndDrag(); e.Pointer.Capture(null); }
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) => EndDrag();
    void EndDrag()
    {
        if (!dragging) return;
        dragging = false;
        Changed?.Invoke();
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is Key.Space or Key.Enter)
        {
            if (ChoosingCenter) { Origin?.Invoke(KeyCap.All[focus].Id); e.Handled = true; return; }
            remove = Selection.Contains(KeyCap.All[focus].Id);
            SelectAt(focus);
        }
        else if (e.Key is Key.Right or Key.Left or Key.Up or Key.Down)
        {
            var k = KeyCap.All[focus];
            var (dx,dy) = e.Key switch { Key.Right => (1,0), Key.Left => (-1,0), Key.Up => (0,-1), _ => (0,1) };
            double Score(KeyCap other)
            {
                var x = other.Cx - k.Cx;
                var y = other.Cy - k.Cy;
                var along = dx*x + dy*y;
                return along <= .05 ? double.PositiveInfinity : along + 3*Math.Abs(dx*y - dy*x);
            }
            var next = KeyCap.All.MinBy(Score)!;
            if (double.IsFinite(Score(next))) focus = Array.IndexOf(KeyCap.All,next);
            InvalidateVisual();
        }
        else return;
        e.Handled = true;
    }
}
