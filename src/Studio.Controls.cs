using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Phobos;

public partial class Studio
{
    readonly string[] Labels = ["Onda", "Órbita", "Impacto", "Poeira", "Respiração", "Cor fixa", "Ciclo", "Carga"];
    readonly string[] Hints = [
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
        if (English)
        {
            Labels[0]="Wave"; Labels[4]="Breathing"; Labels[5]="Solid"; Labels[6]="Cycle"; Labels[7]="Loading";
            Hints[0]="A rainbow moves across the keyboard.";
            Hints[4]="A single color pulses.";
            Hints[5]="Select keys or areas to customize.";
            Hints[6]="All keys change color together.";
            Hints[7]="One color fills the keyboard at a time.";
            Title="Phobos RGB  •  Studio";
            SaveLabel.Text="Save profile";
            AllKeys.Content="All"; Arrows.Content="Arrows"; Numbers.Content="Numpad"; Strip.Content="LED strip";
            ClearSelection.Content="Clear"; Loop.OnContent=Loop.OffContent="Repeat";
            LayersCaption.Text="Above the background";
            LayerOrder.Text="The top layer has priority on overlapping keys.";
            PaletteLabel.Text="PALETTE"; BrightTitle.Text="Brightness";
            SpeedLabel.Text="Speed"; DirectionLabel.Text="Wave direction";
            FixedHint.Text="Click the color to open the RGB picker.";
            ShowMask.Content="View area"; SetMask.Content="Use selection";
            Tip(ProfileName,"Rename profile");
        }
        SetIcon(HelpTab,"\uE897",L("Ajuda","Help"),L("Guia do editor • F1","Editor guide • F1"));
        SetIcon(Uniform,"\uE790",L("Cor fixa em tudo","Solid on all keys"),L("Escolher uma cor para as 104 teclas e toda a faixa LED","Choose one color for all 104 keys and the LED strip"));
        SetIcon(OpenFile,"\uE8E5",L("Abrir","Open"),L("Abrir JSON de qualquer pasta. Salve para incluir na lista • Ctrl+O","Open a JSON file. Save to add it to your library • Ctrl+O"));
        SetIcon(Undo,"\uE7A7","",L("Desfazer a última alteração • Ctrl+Z","Undo • Ctrl+Z"));
        SetIcon(Redo,"\uE7A6","",L("Refazer a última alteração • Ctrl+Y","Redo • Ctrl+Y"));
        SetIcon(Add,"\uE710",L("Nova","New"),L("Nova camada na seleção. Sem seleção, cobre o teclado inteiro.","Add a layer to the selection or the whole keyboard."));
        SetIcon(Delete,"\uE74D",L("Excluir","Delete"),L("Excluir a camada ativa • Ctrl+Z para recuperar","Remove layer • Ctrl+Z to restore"));
        SetIcon(Raise,"\uE74A","",L("Subir na lista, sobrepondo outras camadas","Move layer up"));
        SetIcon(Lower,"\uE74B","",L("Descer na lista, ficando atrás de outras camadas","Move layer down"));
        SetIcon(Restart,"\uE72C","",L("Voltar ao início da animação","Restart preview"));
        Tip(SaveFile,L("Salvar perfil e instante na pasta de perfis • Ctrl+S","Save profile • Ctrl+S"));
        Tip(AllKeys,L("Selecionar as 104 teclas e os 15 segmentos de luz","Select all keys and lights"));
        Tip(Wasd,L("Selecionar as quatro teclas W, A, S e D","Select WASD"));
        Tip(Arrows,L("Selecionar as quatro setas","Select arrow keys"));
        Tip(Numbers,L("Selecionar o bloco numérico à direita","Select number pad"));
        Tip(Strip,L("Selecionar todos os segmentos da faixa de luz","Select the LED strip"));
        Tip(ClearSelection,L("Remover o contorno de seleção sem mudar as cores • Esc","Clear selection • Esc"));
        Tip(ShowMask,L("Selecionar as teclas e luzes que pertencem a esta camada","Select keys in this layer"));
        Tip(SetMask,L("Substituir a área da camada ativa pela seleção atual","Use the current selection for this layer"));
        Tip(BrightTitle,L("Ajusta o brilho das teclas e da faixa LED.","Change overall brightness"));
        Tip(OpacityBar,L("Transparência da camada. Em 0%, aparece o que está embaixo.","At 0% the underlying layer is fully visible."));
        Tip(BrightnessBar,L("Apagado ou níveis 1 a 5 do Mars","Off or brightness levels 1 to 5"));
        Tip(SpeedBar,L("Ajustar a velocidade desta animação. O nível 3 é o padrão.","Adjust speed. Default is 3."));
        Tip(AngleBar,L("Girar a direção da onda em quatro direções","Choose one of four directions"));
        Tip(TimeBar,L("Arrastar para pausar e ver um instante específico","Drag to pause and scrub"));
        Tip(Loop,L("Recomeçar ao completar 12 segundos","Repeat after 12 seconds"));
        Tip(ColorA,L("Escolher a cor pelo espectro, RGB ou HEX","Use the spectrum, RGB or HEX"));
        Tip(Play,L("Pausar ou continuar a reprodução da prévia","Pause or resume preview"));
        Tip(Board,L("Clique ou arraste para selecionar teclas. Escolha uma cor para a seleção.","Click or drag to select keys and pick a color."));
        Tip(DeviceState,L("Presença USB no Windows. Use Testar para confirmar a comunicação HID.","Use Test to check HID communication."));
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

    string Area(Layer l)
    {
        if (l.Mask.Length == KeyCap.All.Length) return L("Tudo","All");
        if (l.Mask.ToHashSet().SetEquals([39,56,57,58])) return "WASD";
        if (l.Mask.All(i => i >= 129)) return $"{l.Mask.Length} LEDs";
        if (l.Mask.All(i => i < 129)) return l.Mask.Length == 1 ? KeyCap.ById[l.Mask[0]].Label : L($"{l.Mask.Length} teclas",$"{l.Mask.Length} keys");
        return L($"{l.Mask.Length} itens",$"{l.Mask.Length} items");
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
        AutoPalette.Text = Active.Effect == Phobos.Effect.Carga ? L("Paleta do Genesis • vermelho, magenta, verde, amarelo e azul.","Genesis palette • red, magenta, green, yellow and blue.") :
            L("O Mars escolhe as cores do arco-íris. A prévia é aproximada.","Mars uses its own rainbow. The preview is approximate.");
        Feedback.Text = FixedMode ? Help : L("Modo nativo • volte a Cor fixa para editar teclas e regiões.","Native animation • switch to Solid to edit individual keys.");
        Basic.IsVisible = !advanced;
        LayerPanel.IsVisible = advanced;
        LayerTools.IsVisible = advanced && BackgroundIndex > 0;
        bool empty = advanced && BackgroundIndex == 0 && draft == null;
        EmptyHint.IsVisible = empty || (draft != null && Full);
        Inspector.IsVisible = !EmptyHint.IsVisible;
        EmptyHint.Text = empty ? L("Selecione teclas e escolha uma cor para criar a primeira camada sobre o fundo.","Select keys and pick a color to create a layer.") :
            L("Limite de 16 camadas. Limpe a seleção e exclua uma camada antes de criar outra.","16 layers maximum. Clear selection and remove a layer first.");
        string target = draft != null ? L("Seleção","Selection") : EditingLayer ? L("Camada","Layer") : L("Fundo","Background");
        Scope.Text = $"{target}  ·  {Area(Active)}" + (!Active.Visible ? L("  ·  oculta","  ·  hidden") : solo ? L("  ·  isolada","  ·  isolated") : "");
        if (!FixedMode) Scope.Text = L("Modo nativo  ·  Teclado inteiro","Native  ·  Whole keyboard") + (BackgroundIndex > 0 ? L("  ·  Camadas fixas em pausa","  ·  Solid layers paused") : "");
        if (empty) Scope.Text = L("Nenhuma camada","No layers");
        BasicTitle.Text = draft != null ? L($"Aplicar somente em {Area(Active)}",$"Apply only to {Area(Active)}") : EditingLayer ?
            L($"Editar camada · {Area(Active)}",$"Edit layer · {Area(Active)}") : L("Modo de fundo • teclado inteiro","Background • Whole keyboard");
        TitleEffect.Text = draft != null ? L("Só na seleção","Selection only") : EditingLayer ? L("Ajustes da camada","Layer settings") : FixedMode ? L("Cores do fundo","Background colors") : Labels[(int)Active.Effect] + L("  ·  Modo nativo","  ·  Native");
        TileHint.Text = draft != null ? L("Escolha uma cor para criar a camada.","Pick a color to create a layer.") : Hints[(int)Active.Effect];
        SetIcon(ModesTab,"\uE790",L("Modos","Modes"),L("Voltar à iluminação de fundo sem remover as camadas","Edit background without removing layers"));
        SetIcon(Advanced,"\uE81E",L($"Camadas ({BackgroundIndex})",$"Layers ({BackgroundIndex})"),L("Editar regiões no modo Cor fixa","Edit regions in Solid mode"));
        foreach (var tab in new[] {ModesTab,Advanced})
        {
            bool selected = (tab == Advanced) == advanced;
            tab.Background = Brush(selected ? 0x422b26 : 0x24262f);
            tab.BorderBrush = Brush(selected ? 0xff7848 : 0x30323d);
            tab.Foreground = Brush(selected ? 0xffac89 : 0xe6e7ef);
        }
        SetIcon(Solo,"\uE7B3",solo ? L("Voltar","Back") : L("Isolar","Isolate"),solo ? L("Voltar à combinação de camadas","Show all layers") : L("Ver apenas esta camada temporariamente","Show this layer only"));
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
