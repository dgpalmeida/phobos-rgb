using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Phobos;

public partial class Studio
{
    static readonly string[] Labels = ["Onda", "Órbita", "Impacto", "Poeira", "Respiração", "Cor fixa"];
    static readonly string[] Hints = [
        "Um gradiente percorre o teclado na direção escolhida.",
        "As cores giram em torno de uma tecla.",
        "Anéis de luz se expandem a partir de uma tecla.",
        "Duas cores se misturam em movimento irregular.",
        "Uma cor aumenta e diminui de intensidade.",
        "Uma única cor, sem movimento."
    ];
    readonly Dictionary<Effect,Button> tiles = [];
    bool CanCenter => Active.Effect is Phobos.Effect.Órbita or Phobos.Effect.Impacto;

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
        Tip(BrightTitle,"Afeta a prévia de todas as teclas e da faixa LED.");
        Tip(Effects,"Trocar o efeito da camada ativa sem mudar sua área");
        Tip(OpacityBar,"Transparência da camada. Em 0%, aparece o que está embaixo.");
        Tip(BrightnessBar,"Clarear ou escurecer o resultado final de todas as camadas da prévia");
        Tip(SpeedBar,"Ajustar a velocidade desta animação. 1× é a velocidade normal.");
        Tip(AngleBar,"Girar a direção da onda de 0 a 360 graus");
        Tip(TimeBar,"Arrastar para pausar e ver um instante específico");
        Tip(Loop,"Recomeçar ao completar 12 segundos");
        Tip(ColorA,"Escolher a primeira cor pela colmeia, RGB ou HEX");
        Tip(ColorB,"Escolher a segunda cor pela colmeia, RGB ou HEX");
        Tip(Play,"Pausar ou continuar a reprodução da prévia");
        Tip(Board,"Clique ou arraste para selecionar teclas. Escolha uma cor ou um efeito para a seleção.");
        Tip(DeviceState,"Presença USB no Windows. Use Testar para confirmar a comunicação HID.");
        HelpTab.Click += (_,_) => ToggleGuide();
        Uniform.Click += async (_,_) => await Pick(false,true);
        ModesTab.Click += (_,_) => ShowModes();
        Advanced.Click += (_,_) => {
            if (advanced) return;
            advanced = true;
            if (index >= BackgroundIndex) index = 0;
            Refresh();
        };
        Center.Click += (_,_) => {
            Board.ChoosingCenter = choosingCenter = !choosingCenter;
            Feedback.Text = choosingCenter ? "Clique na tecla que será o centro do efeito. Esc cancela." : Help;
            Center.Content = choosingCenter ? "Clique em uma tecla…" : CenterLabel();
        };
        string[] glyphs = ["\uE9D9","\uE72C","\uE81D","\uE8B1","\uE95E","\uE790"];
        foreach (var i in new[]{5,0,1,2,3,4})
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

    string CenterLabel() => "Centro do efeito  ·  " + KeyCap.ById[Active.Origin].Label;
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
        if (choosingCenter) Feedback.Text = Help;
        Board.ChoosingCenter = choosingCenter = false;
        Basic.IsVisible = !advanced;
        LayerPanel.IsVisible = Effects.IsVisible = advanced;
        LayerTools.IsVisible = advanced && BackgroundIndex > 0;
        bool empty = advanced && BackgroundIndex == 0 && draft == null;
        EmptyHint.IsVisible = empty || (draft != null && Full);
        Inspector.IsVisible = !EmptyHint.IsVisible;
        EmptyHint.Text = empty ? "Selecione teclas e escolha uma cor ou efeito para criar a primeira camada sobre o fundo." :
            "Limite de 16 camadas. Limpe a seleção e exclua uma camada antes de criar outra.";
        string target = draft != null ? "Seleção" : EditingLayer ? "Camada" : "Fundo";
        Scope.Text = $"{target}  ·  {Area(Active)}" + (!Active.Visible ? "  ·  oculta" : solo ? "  ·  isolada" : "");
        if (empty) Scope.Text = "Nenhuma camada";
        BasicTitle.Text = draft != null ? $"Aplicar somente em {Area(Active)}" : EditingLayer ?
            $"Editar camada · {Area(Active)}" : "Modo de fundo • teclado inteiro";
        TitleEffect.Text = draft != null ? "Só na seleção" : EditingLayer ? "Ajustes da camada" : "Cores do fundo";
        TileHint.Text = draft != null ? "Escolha uma cor ou um efeito para criar a camada." : Hints[(int)Active.Effect];
        SetIcon(ModesTab,"\uE790","Modos","Voltar à iluminação de fundo sem remover as camadas");
        SetIcon(Advanced,"\uE81E",$"Camadas ({BackgroundIndex})","Editar efeitos sobre o modo de fundo");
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
        Center.IsVisible = CanCenter;
        Center.Content = CenterLabel();
        Tip(Center,"Clique aqui e depois na tecla em torno da qual a animação deve girar ou se expandir.");
        foreach (var (effect, tile) in tiles)
        {
            tile.BorderBrush = Brush(Active.Effect == effect ? 0xff7848 : 0x30323d);
            tile.Background = Brush(Active.Effect == effect ? 0x422b26 : 0x23252f);
            tile.Foreground = Brush(Active.Effect == effect ? 0xffac89 : 0xe6e7ef);
        }
        ResizeBoard();
    }
}
