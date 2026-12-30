using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Phobos;

public partial class Studio
{
    static readonly string[] Labels = ["Onda", "Órbita", "Impacto", "Poeira", "Respiração", "Cor fixa", "Ciclo", "Carga"];
    static readonly string[] Hints = [
        "Um gradiente percorre o teclado na direção escolhida.",
        "As cores giram em torno de uma tecla.",
        "Anéis de luz se expandem a partir de uma tecla.",
        "Duas cores se misturam em movimento irregular.",
        "Uma cor aumenta e diminui de intensidade.",
        "Selecione teclas ou regiões para personalizar.",
        "O teclado inteiro muda de cor ao mesmo tempo.",
        "Uma cor preenche o teclado de cada vez."
    ];
    readonly Dictionary<Effect,Button> tiles = [];

    static void Tip(Control c, string description)
    {
        ToolTip.SetTip(c,description);
        AutomationProperties.SetName(c,description);
    }

    static void SetIcon(Button b, string glyph, string label, string description)
    {
        var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7 };
        content.Children.Add(new TextBlock { FontFamily = "Segoe MDL2 Assets", Text = glyph,
            FontSize = 15, FontWeight = FontWeight.Normal, VerticalAlignment = VerticalAlignment.Center });
        if (label != "") content.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        b.Content = content;
        Tip(b, description);
    }

    void SetupControls()
    {
        SetIcon(HelpTab,"\uE897","Ajuda","Guia do editor • F1");
        SetIcon(Uniform,"\uE790","Cor fixa em tudo","Escolher uma cor para as 104 teclas e toda a faixa LED");
        SetIcon(OpenFile,"\uE8E5","Abrir","Abrir JSON de qualquer pasta. Salve para incluir na lista • Ctrl+O");
        SetIcon(Undo,"\uE7A7","","Desfazer a última alteração • Ctrl+Z");
        SetIcon(Redo,"\uE7A6","","Refazer a última alteração • Ctrl+Y");
        SetIcon(Add,"\uE710","Nova","Nova camada na seleção. Sem seleção, cobre o teclado inteiro.");
        SetIcon(Delete,"\uE74D","Excluir","Excluir a camada ativa • Ctrl+Z para recuperar");
        SetIcon(Raise,"\uE74A","","Subir na lista, sobrepondo outras camadas");
        SetIcon(Lower,"\uE74B","","Descer na lista, ficando atrás de outras camadas");
        SetIcon(Restart,"\uE72C","","Voltar ao início da animação");
        Tip(SaveFile,"Salvar perfil e instante na pasta de perfis • Ctrl+S");
        Tip(AllKeys,"Selecionar as 104 teclas e os 15 segmentos de luz");
        Tip(Wasd,"Selecionar as quatro teclas W, A, S e D");
        Tip(Arrows,"Selecionar as quatro setas");
        Tip(Numbers,"Selecionar o bloco numérico à direita");
        Tip(Strip,"Selecionar todos os segmentos da faixa de luz");
        Tip(ClearSelection,"Remover o contorno de seleção sem mudar as cores • Esc");
        Tip(ShowMask,"Selecionar as teclas e luzes que pertencem a esta camada");
        Tip(SetMask,"Substituir a área da camada ativa pela seleção atual");
        Tip(BrightTitle,"Ajusta o brilho das teclas e da faixa LED.");
        Tip(OpacityBar,"Transparência da camada. Em 0%, aparece o que está embaixo.");
        Tip(BrightnessBar,"Apagado ou níveis 1 a 5 do Mars");
        Tip(SpeedBar,"Ajustar a velocidade desta animação. O nível 3 é o padrão.");
        Tip(AngleBar,"Girar a direção da onda em quatro direções");
        Tip(TimeBar,"Arrastar para pausar e ver um instante específico");
        Tip(Loop,"Recomeçar ao completar 12 segundos");
        Tip(ColorA,"Escolher a cor pelo espectro, RGB ou HEX");
        Tip(Play,"Pausar ou continuar a reprodução da prévia");
        Tip(Board,"Clique ou arraste para selecionar teclas. Escolha uma cor para a seleção.");
        Tip(DeviceState,"Presença USB no Windows. Use Testar para confirmar a comunicação HID.");
        HelpTab.Click += (_,_) => ToggleGuide();
        Uniform.Click += async (_,_) => await Pick(true);
        ModesTab.Click += (_,_) => ShowModes();
        Advanced.Click += (_,_) => {
            if (advanced) return;
            advanced = true;
            if (index >= BackgroundIndex) index = 0;
            Refresh();
        };
        string[] glyphs = ["\uE9D9","","","","\uE95E","\uE790","\uE72C","\uE9F5"];
        foreach (var i in new[]{5,0,4,6,7})
        {
            var tile = new Button { HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(3),
                VerticalAlignment = VerticalAlignment.Stretch, Padding = new Thickness(8,5),
                HorizontalContentAlignment = HorizontalAlignment.Left };
            SetIcon(tile,glyphs[i],Labels[i],Hints[i]);
            tile.Click += (_,_) => SetEffect((Effect)i);
            tiles[(Effect)i] = tile;
            Tiles.Children.Add(tile);
        }
        BuildGuide();
    }

    static string Area(Layer l)
    {
        if (l.Mask.Length == KeyCap.All.Length) return "Tudo";
        if (l.Mask.ToHashSet().SetEquals([39,56,57,58])) return "WASD";
        if (l.Mask.All(i => i >= 129)) return $"{l.Mask.Length} LEDs";
        if (l.Mask.All(i => i < 129)) return l.Mask.Length == 1 ? KeyCap.ById[l.Mask[0]].Label : $"{l.Mask.Length} teclas";
        return $"{l.Mask.Length} itens";
    }
    void ResizeBoard() => Board.Height = Math.Clamp(Math.Min((Bounds.Width-84)*.32,
        Bounds.Height-559 + (Playback.IsVisible ? 0 : 52)), 228, 480);

    void UpdateMode()
    {
        Groups.IsVisible = Board.Editable = Advanced.IsEnabled = FixedMode;
        Board.IsHitTestVisible = Board.Focusable = FixedMode;
        bool automatic = Active.Effect is Phobos.Effect.Onda or Phobos.Effect.Ciclo or Phobos.Effect.Carga;
        PalettePanel.IsVisible = !automatic;
        AutoPalette.IsVisible = automatic;
        AutoPalette.Text = Active.Effect == Phobos.Effect.Carga ? "Paleta do Genesis • vermelho, magenta, verde, amarelo e azul." :
            "O Mars escolhe as cores do arco-íris. A prévia é aproximada.";
        Feedback.Text = FixedMode ? Help : "Modo nativo • volte a Cor fixa para editar teclas e regiões.";
        Basic.IsVisible = !advanced;
        LayerPanel.IsVisible = advanced;
        LayerTools.IsVisible = advanced && BackgroundIndex > 0;
        bool empty = advanced && BackgroundIndex == 0 && draft == null;
        EmptyHint.IsVisible = empty || (draft != null && Full);
        Inspector.IsVisible = !EmptyHint.IsVisible;
        EmptyHint.Text = empty ? "Selecione teclas e escolha uma cor para criar a primeira camada sobre o fundo." :
            "Limite de 16 camadas. Limpe a seleção e exclua uma camada antes de criar outra.";
        string target = draft != null ? "Seleção" : EditingLayer ? "Camada" : "Fundo";
        Scope.Text = $"{target}  ·  {Area(Active)}" + (!Active.Visible ? "  ·  oculta" : solo ? "  ·  isolada" : "");
        if (!FixedMode) Scope.Text = "Modo nativo  ·  Teclado inteiro" + (BackgroundIndex > 0 ? "  ·  Camadas fixas em pausa" : "");
        if (empty) Scope.Text = "Nenhuma camada";
        BasicTitle.Text = draft != null ? $"Aplicar somente em {Area(Active)}" : EditingLayer ?
            $"Editar camada · {Area(Active)}" : "Modo de fundo • teclado inteiro";
        TitleEffect.Text = draft != null ? "Só na seleção" : EditingLayer ? "Ajustes da camada" : FixedMode ? "Cores do fundo" : Labels[(int)Active.Effect] + "  ·  Modo nativo";
        TileHint.Text = draft != null ? "Escolha uma cor para criar a camada." : Hints[(int)Active.Effect];
        SetIcon(ModesTab,"\uE790","Modos","Voltar à iluminação de fundo sem remover as camadas");
        SetIcon(Advanced,"\uE81E",$"Camadas ({BackgroundIndex})","Editar regiões no modo Cor fixa");
        foreach (var tab in new[] {ModesTab,Advanced})
        {
            bool selected = (tab == Advanced) == advanced;
            tab.Background = Brush(selected ? 0x422b26 : 0x24262f);
            tab.BorderBrush = Brush(selected ? 0xff7848 : 0x30323d);
            tab.Foreground = Brush(selected ? 0xffac89 : 0xe6e7ef);
        }
        SetIcon(Solo,"\uE7B3",solo ? "Voltar" : "Isolar",solo ? "Voltar à combinação de camadas" : "Ver apenas esta camada temporariamente");
        Playback.IsVisible = Current.Layers.Where((l,i) => solo ? i == index : l.Visible).Any(l => l.Effect != Phobos.Effect.Sólida);
        SpeedBar.IsVisible = SpeedGroup.IsVisible = Active.Effect != Phobos.Effect.Sólida;
        FixedHint.IsVisible = !SpeedBar.IsVisible;
        AngleGroup.IsVisible = AngleBar.IsVisible = Active.Effect == Phobos.Effect.Onda;
        foreach (var (effect, tile) in tiles)
        {
            tile.IsVisible = effect == Phobos.Effect.Sólida || (draft == null && !EditingLayer);
            tile.BorderBrush = Brush(Active.Effect == effect ? 0xff7848 : 0x30323d);
            tile.Background = Brush(Active.Effect == effect ? 0x422b26 : 0x23252f);
            tile.Foreground = Brush(Active.Effect == effect ? 0xffac89 : 0xe6e7ef);
        }
        ResizeBoard();
    }
}
