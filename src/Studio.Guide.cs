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
        SetIcon(HelpTab,Guide.IsVisible ? "\uE72B" : "\uE897", Guide.IsVisible ? "Editor" : "Ajuda",
            Guide.IsVisible ? "Voltar ao editor • Esc ou F1" : "Guia do editor • F1");
        Feedback.Text = Guide.IsVisible ? "F1 ou Esc para voltar ao editor." : Help;
        if (Guide.IsVisible) Guide.ScrollToHome();
    }

    void BuildGuide()
    {
        Chapters.Children.Add(new TextBlock { Text = "Guia do Phobos RGB", FontSize = 26, FontWeight = FontWeight.Bold });
        Chapters.Children.Add(new TextBlock { Text = "O Mars pode estar conectado. Nesta versão, os efeitos e o brilho mudam somente na prévia.",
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
        Chapter("01   Uma cor no teclado inteiro",
            "Clique em Cor fixa em tudo. Escolha uma cor na colmeia e confirme em Aplicar em tudo. A mesma cor cobre as 104 teclas e os 15 segmentos de luz, mesmo que só algumas teclas estejam selecionadas.",
            "Isso substitui as camadas atuais. Salve uma cópia antes se quiser manter as duas versões. Ctrl+Z recupera a composição anterior. Já o bloco Cor fixa no painel de efeitos muda só a camada em edição.");
        Chapter("02   Escolher uma cor exata",
            "Clique no botão com o código da cor. Escolha uma célula da colmeia ou preencha os três campos de 0 a 255. R é vermelho, G é verde e B é azul. Para laranja, experimente 255, 120 e 72 ou #FF7848. A última linha da colmeia traz tons de cinza.",
            "Nos efeitos de duas cores, A e B são os extremos da paleta. Os quadradinhos rápidos alteram a última cor confirmada. Cancelar descarta a prévia do seletor.");
        Chapter("03   Brilho, velocidade e centro",
            "O brilho geral escurece todas as cores juntas. Em 0% a prévia fica apagada. A velocidade só aparece em animações. Use 0,5× para reduzir o ritmo à metade ou 2× para dobrá-lo.",
            "Em Órbita e Impacto, Centro do efeito é a tecla ao redor da qual a luz se move. Clique no controle e depois em uma tecla, ou use o botão direito na tecla. Em Onda, Direção gira o movimento.");
        Chapter("04   O que são camadas?",
            "Imagine uma folha transparente sobre outra. Cada camada colore só sua área. Onde duas se encontram, a de cima aparece primeiro. A opacidade decide quanto da de baixo continua visível. Em 100%, a de cima cobre a de baixo. Em 0%, ela desaparece.",
            "Exemplo • Onda em WASD acima de Cor fixa em Tudo faz apenas W, A, S e D se moverem. Clique no olho da Onda e as quatro teclas voltam à cor de fundo. As setas trocam a ordem. Isolar permite conferir uma camada sozinha até clicar em Voltar.");
        Chapter("05   Montar o exemplo com WASD",
            "1. Aplique Cor fixa em tudo para criar o fundo. Abra Camadas e clique em WASD.",
            "2. Clique em Nova e escolha Onda na lista de efeitos. Ajuste A e B. Para outras áreas, clique ou arraste sobre as teclas. O contorno branco indica seleção, não a cor da tecla.",
            "3. Ver área seleciona as teclas da camada. Usar seleção substitui a área dela. Limpar desfaz só a seleção. Nova sem seleção cobre tudo. Você pode empilhar até 16 camadas.");
        Chapter("06   Reproduzir e salvar",
            "Arraste a linha do tempo para pausar. O botão circular volta ao início e Repetir reinicia a prévia a cada 12 segundos. Em cenas fixas, a linha do tempo fica escondida.",
            "Clique no nome do perfil para renomeá-lo. Salvar perfil cria um JSON no computador. Abrir recupera a cena pausada, incluindo brilho e instante. O modo Isolar e a seleção temporária não são salvos.");
        Chapter("07   Atalhos e soluções rápidas",
            "Ctrl+S salva • Ctrl+O abre • Ctrl+Z desfaz • Ctrl+Y refaz • Esc limpa a seleção • F1 alterna a ajuda. Com foco no teclado virtual, use as setas e a barra de espaço para selecionar.",
            "Se uma mudança não aparecer, confira o brilho, o olho da camada, a opacidade e se existe outra camada por cima. Para sair de Isolar, clique em Voltar. Se o efeito estiver parado, clique em reproduzir.");
    }
}
