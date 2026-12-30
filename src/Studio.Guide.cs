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
        Chapters.Children.Add(new TextBlock { Text = "A edição é local. Só Aplicar no Mars e a confirmação de gravação alteram a iluminação física.",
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
            "Isso substitui as camadas atuais. Salve uma cópia antes se quiser manter as duas versões. Ctrl+Z recupera a composição anterior. O bloco Cor fixa na aba Modos respeita a seleção. Sem seleção, ele muda o fundo e preserva as camadas.");
        Chapter("02   Escolher uma cor exata",
            "Clique no botão com o código da cor. Escolha uma célula da colmeia ou preencha os três campos de 0 a 255. R é vermelho, G é verde e B é azul. Para laranja, experimente 255, 120 e 72 ou #FF7848. A última linha da colmeia traz tons de cinza.",
            "Nos efeitos de duas cores, A e B são os extremos da paleta. Os quadradinhos rápidos alteram a última cor confirmada. Cancelar descarta a prévia do seletor.");
        Chapter("03   Brilho, velocidade e centro",
            "O brilho geral escurece todas as cores juntas. Em 0% a prévia fica apagada. A velocidade só aparece em animações. Use 0,5× para reduzir o ritmo à metade ou 2× para dobrá-lo.",
            "Em Órbita e Impacto, Centro do efeito é a tecla ao redor da qual a luz se move. Clique no controle e depois em uma tecla, ou use o botão direito na tecla. Em Onda, Direção gira o movimento.");
        Chapter("04   Modos e Camadas",
            "As abas ficam embaixo, à esquerda. Modos controla o fundo. Camadas mostra apenas os efeitos sobrepostos. Trocar o fundo mantém as camadas. Quando duas camadas cobrem a mesma tecla, a primeira da lista tem prioridade.",
            "O olho mostra ou oculta uma camada. As setas trocam a ordem. Isolar mostra somente a camada ativa. A opacidade em 100% cobre o que está atrás e em 0% deixa o fundo aparecer.");
        Chapter("05   Onda com algumas teclas diferentes",
            "1. Em Modos, escolha Onda. Clique em WASD ou selecione teclas no desenho. O contorno branco mostra a seleção. Só selecionar não altera o perfil.",
            "2. Clique em uma amostra para deixar as teclas em cor fixa ou escolha um efeito, como Respiração. A primeira alteração cria uma camada para a seleção. Ajuste suas cores e velocidade.",
            "3. Clique em Limpar ou pressione Esc. O fundo volta a ser o alvo da edição e a camada continua visível. Para retocar a camada, abra Camadas e clique na linha correspondente.",
            "4. Para mudar a área de uma camada existente, escolha a linha, selecione teclas e clique em Usar seleção. Para conferir o resultado, use Ver área. Nova sem seleção cria uma camada sobre todas as teclas. O limite é de 16 camadas sobre o fundo.");
        Chapter("06   Reproduzir e salvar",
            "Arraste a linha do tempo para pausar. O botão circular volta ao início e Repetir reinicia a prévia a cada 12 segundos. Em cenas fixas, a linha do tempo fica escondida.",
            "Clique no nome do perfil para renomeá-lo. Salvar perfil cria um JSON no computador. Abrir recupera a cena pausada, incluindo brilho e instante. O modo Isolar e a seleção temporária não são salvos.");
        Chapter("07   Biblioteca de perfis",
            "Dê um nome na barra superior e use Salvar perfil. A pasta inicial é Documentos / Phobos RGB / Perfis. Para salvar uma cópia, mude o nome. A lista ao lado do teclado carrega um perfil na prévia sem gravar na memória física.",
            "O botão de pasta troca a biblioteca e mantém os arquivos antigos no lugar. Use Abrir para importar um JSON e depois Salvar perfil para adicioná-lo à lista. O botão circular atualiza os arquivos .phobos.json.");
        Chapter("08   Aplicar no teclado físico",
            "Feche o HyperX Genesis antes de testar. Testar consulta a identidade do Mars e confere a resposta. Aplicar no Mars congela a prévia para confirmação. A gravação substitui a iluminação personalizada e as predefinições de efeitos na memória Flash. Não desconecte o teclado até a confirmação.",
            "O padrão é gravar as cores atuais de todas as camadas em uma imagem fixa. Para Onda ou Respiração em tela inteira, sem sobreposições e com brilho acima de zero, a confirmação oferece o modo nativo experimental. A Onda usa a paleta do próprio Mars e a Respiração usa a primeira cor. Velocidade, brilho e direção podem diferir da prévia.",
            "Ctrl+Z só afeta o editor. Para recuperar uma iluminação, abra o perfil salvo e aplique novamente. Em caso de falha, confira a conexão e use Testar antes de decidir sobre outra gravação.");
        Chapter("09   Atalhos e soluções rápidas",
            "Ctrl+S salva • Ctrl+O abre • Ctrl+Z desfaz • Ctrl+Y refaz • Esc limpa a seleção • F1 alterna a ajuda. Com foco no teclado virtual, use as setas e a barra de espaço para selecionar.",
            "Se uma mudança não aparecer, confira o brilho, o olho da camada, a opacidade e se existe outra camada por cima. Para sair de Isolar, clique em Voltar. Se o efeito estiver parado, clique em reproduzir.");
    }
}
