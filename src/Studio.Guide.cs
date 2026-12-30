using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Phobos;

public partial class Studio
{
    void ToggleGuide()
    {
        Guide.IsVisible = !Guide.IsVisible;
        Editor.IsVisible = !Guide.IsVisible;
        SetIcon(HelpTab,Guide.IsVisible ? "\uE72B" : "\uE897", Guide.IsVisible ? "Editor" : L("Ajuda","Help"),
            Guide.IsVisible ? L("Voltar ao editor • Esc ou F1","Back to editor • Esc or F1") : L("Guia do editor • F1","Editor guide • F1"));
        Feedback.Text = Guide.IsVisible ? L("F1 ou Esc para voltar ao editor.","F1 or Esc to return.") : Help;
        SyncActivity();
        if (Guide.IsVisible) Guide.ScrollToHome();
    }

    void BuildGuide()
    {
        Chapters.Children.Add(new TextBlock { Text = L("Guia do Phobos RGB","Phobos RGB guide"), FontSize = 26, FontWeight = FontWeight.Bold });
        Chapters.Children.Add(new TextBlock { Text = L("A edição é local. Só Aplicar no Mars e a confirmação de gravação alteram a iluminação física.","Editing is local. Only Apply to Mars and confirmation change keyboard lighting."),
            Foreground = Brush(0xff996e), TextWrapping = TextWrapping.Wrap });
        void Chapter(string title, params string[] lines)
        {
            var section = new StackPanel { Spacing = 9 };
            section.Children.Add(new TextBlock { Text = title, FontWeight = FontWeight.SemiBold, FontSize = 18 });
            foreach (string line in lines) section.Children.Add(new TextBlock { Text = line,
                Foreground = Brush(0xced0dc), TextWrapping = TextWrapping.Wrap, LineHeight = 22 });
            Chapters.Children.Add(new Border { Background = Brush(0x191b22), CornerRadius = new CornerRadius(12),
                Padding = new Thickness(20,16), Child = section });
        }
        if (English)
        {
            Chapter("01   Solid colors", "Choose Solid on all keys for a uniform color. This replaces all layers. Undo with Ctrl+Z.",
                "In Solid mode, drag across keys or choose WASD, arrows, numpad or LED strip. Click a swatch to make a layer. Clear returns to the background.");
            Chapter("02   Color and layers", "Click the HEX value to edit RGB, hue, saturation and lightness. The top layer takes priority. Use the eye to hide a layer or Isolate to preview it alone.");
            Chapter("03   Native animations", "Wave has four directions. Breathing pulses a single color. Cycle changes all keys together. Loading fills the board one color at a time. Solid layers return when you switch back.",
                "Speed and brightness have five levels. Off sends black. Pausing only affects the preview. Breathing, Cycle and Loading are experimental.");
            Chapter("04   Profiles and keyboard", "Ctrl+S saves to your library. Use the folder icon to change it. Ctrl+O opens a file. Selecting a profile only changes the preview.",
                "Close Genesis first. Test checks HID. Apply to Mars overwrites lighting and presets in flash memory. Keep the keyboard connected. Undo only affects the editor.");
            Chapter("05   Background", "Close to tray pauses preview and USB detection. Click the icon to return. Right-click for Settings or Quit. Starting with Windows is optional.");
            return;
        }
        Chapter("01   Uma cor no teclado inteiro",
            "Clique em Cor fixa em tudo. Escolha uma cor no espectro e confirme em Aplicar em tudo. A mesma cor cobre as 104 teclas e os 15 segmentos de luz, mesmo que só algumas teclas estejam selecionadas.",
            "Isso substitui as camadas atuais. Salve uma cópia antes se quiser manter as duas versões. Ctrl+Z recupera a composição anterior. O bloco Cor fixa na aba Modos respeita a seleção. Sem seleção, ele muda o fundo e preserva as camadas.");
        Chapter("02   Escolher uma cor exata",
            "Clique no código HEX. Arraste na horizontal para mudar a cor e suba para obter a máxima saturação. Ajuste a barra vertical à direita para clarear ou escurecer. O centro da barra dá a cor mais intensa.",
            "Digite RGB de 0 a 255 ou seis dígitos HEX. O atalho amarelo usa #FFFF00, com vermelho e verde no máximo e azul em zero. A aparência nos LEDs pode variar.");
        Chapter("03   Brilho e velocidade",
            "O Mars usa níveis de 1 a 5. Apagado envia preto para todas as posições. Para reacender, aumente o brilho e aplique novamente. A velocidade padrão é 3.");
        Chapter("04   Pintar uma região",
            "Em Cor fixa, clique ou arraste no teclado, ou escolha WASD, Setas, Numérico ou Faixa LED. Clique em uma amostra para criar a camada. Limpar volta ao fundo e preserva as cores.");
        Chapter("05   Camadas de cor fixa",
            "Em Camadas, a primeira da lista cobre as inferiores. Mova, oculte ou ajuste a opacidade. Ver área seleciona a região e Usar seleção substitui a área da camada. Isolar serve para conferir uma camada antes de aplicar.",
            "Animações ocupam o teclado inteiro. Volte ao modo Cor fixa para recuperar as regiões guardadas. Cor fixa em tudo substitui todas as regiões.");
        Chapter("06   Animações do Mars",
            "Onda percorre o teclado em quatro direções. Ciclo muda a cor do teclado inteiro. Carga preenche o teclado com as cores do Genesis. Respiração pulsa na cor escolhida.",
            "A prévia é aproximada. Pausar ou arrastar o tempo afeta só a tela. Perfis antigos com efeitos por região, Impacto, Órbita ou Poeira são recusados sem alterar o arquivo.");
        Chapter("07   Biblioteca de perfis",
            "Dê um nome na barra superior e use Salvar perfil. A pasta inicial é Documentos / Phobos RGB / Perfis. Para salvar uma cópia, mude o nome. A lista ao lado do teclado carrega um perfil na prévia sem gravar na memória física.",
            "O botão de pasta troca a biblioteca e mantém os arquivos antigos no lugar. Use Abrir para importar um JSON e depois Salvar perfil para adicioná-lo à lista. O botão circular atualiza os arquivos .phobos.json.");
        Chapter("08   Aplicar no teclado físico",
            "Feche o HyperX Genesis antes de testar. Testar consulta a identidade do Mars e confere a resposta. Aplicar no Mars congela a prévia para confirmação. A gravação substitui a iluminação personalizada e as predefinições de efeitos na memória Flash. Não desconecte o teclado até a confirmação.",
            "Onda usa a paleta do teclado. Respiração, Ciclo e Carga ainda precisam de confirmação visual neste Mars. Cada aplicação grava uma configuração. O aplicativo não transmite quadros continuamente.",
            "Ctrl+Z só afeta o editor. Para recuperar uma iluminação, abra o perfil salvo e aplique novamente. Em caso de falha, confira a conexão e use Testar antes de decidir sobre outra gravação.");
        Chapter("Bandeja e inicialização", "Use a engrenagem para configurar o fechamento, o idioma e a inicialização. Clique no ícone da bandeja para voltar. Use o botão direito para sair. A prévia e a detecção USB ficam pausadas na bandeja.");
        Chapter("09   Atalhos e soluções rápidas",
            "Ctrl+S salva • Ctrl+O abre • Ctrl+Z desfaz • Ctrl+Y refaz • Esc limpa a seleção • F1 alterna a ajuda. Com foco no teclado virtual, use as setas e a barra de espaço para selecionar.",
            "Se uma mudança não aparecer, confira o brilho, o olho da camada, a opacidade e se existe outra camada por cima. Para sair de Isolar, clique em Voltar. Se o efeito estiver parado, clique em reproduzir.");
    }
}
