# Phobos RGB

Editor de iluminação para o **HyperX Mars RGB** (HX-KB3BL3-US). Crie efeitos por tecla e combine até 16 camadas em uma prévia animada.

![Estúdio do Phobos RGB com o perfil Marte azul](docs/estudio.png)

**v0.4.0 · Windows x64** — Editor offline com gravação de iluminação no HyperX Mars RGB (0951:16C6, revisão 0100). O Phobos usa o HID do Windows sem capturar digitação. O Genesis não é necessário para usar o aplicativo.

## Do perfil ao teclado

1. Escolha um nome na barra superior e clique em **Salvar perfil**. Os arquivos ficam em `Documentos/Phobos RGB/Perfis`. O ícone de pasta permite mudar a biblioteca. A escolha fica salva neste computador e os arquivos antigos permanecem no lugar.
2. Escolha um perfil na lista ao lado do modelo para carregar a prévia. Para adicionar um JSON externo, use **Abrir**, depois **Salvar perfil**. A lista reconhece arquivos `.phobos.json`.
3. Feche o Genesis e conecte um único Mars. **Testar** consulta o dispositivo e verifica a soma da resposta, sem gravar iluminação.
4. Confira a cena e clique em **Aplicar no Mars**. Confirme somente se quiser substituir as configurações de iluminação na memória permanente. Aguarde a confirmação antes de desconectar.

**A gravação substitui a personalização e os cinco ajustes de efeitos nativos.** O Phobos não lê nem restaura o banco de cores anterior do hardware. Preserve os perfis do configurador antigo. Ctrl+Z afeta apenas a edição local.

| Cena | Resultado no dispositivo |
|---|---|
| Cores por tecla, faixa e camadas | Quadro fixo da prévia. Testado em um Mars com fundo e faixa azuis e WASD laranja. |
| Animação do editor | Quadro fixo do instante escolhido. A reprodução contínua por USB não está habilitada. |
| Onda ou Respiração sem camadas adicionais | Opção nativa experimental e desmarcada por padrão. Requer brilho positivo. Ainda sem validação física. A Onda usa cores do firmware. O brilho, a velocidade e a direção são aproximados. |

## Experimente

1. Para uma única cor, clique em **Cor fixa em tudo**. Escolha uma das 155 amostras da colmeia ou digite RGB (0 a 255) ou HEX. **Aplicar em tudo** substitui a composição inteira. Ctrl+Z recupera as camadas anteriores.
2. Para animar, escolha Onda, Órbita, Impacto, Poeira ou Respiração. O **brilho geral** afeta a cena inteira. **Velocidade** só aparece em efeitos animados. Em Órbita e Impacto, clique em **Centro do efeito** e depois em uma tecla.
3. Para manter uma **Onda com WASD fixo**, abra **Modos**, escolha Onda e clique em WASD. Escolha uma cor ou outro efeito, como Respiração. O editor cria uma camada só para essas teclas. **Limpar** volta à edição do fundo sem apagar a camada. Para editá-la novamente, abra **Camadas** no canto inferior esquerdo. A primeira da lista tem prioridade nas áreas compartilhadas.
4. Em uma animação, arraste o marcador para pausar. Salve o perfil em JSON. A versão 0.4 abre os perfis da 0.1 com brilho de 100%. O último efeito de tela inteira dos perfis antigos serve como fundo quando está na base, visível e opaco. Nos demais casos, a importação acrescenta um fundo preto para preservar a aparência. Guarde uma cópia se ainda usar versões antigas.
5. Abra **Ajuda** no aplicativo para consultar o guia com exemplos, atalhos e soluções rápidas.

| Atalho | Ação |
|---|---|
| F1 | Alternar entre o editor e a ajuda |
| Ctrl+S / Ctrl+O | Salvar / abrir |
| Ctrl+Z / Ctrl+Y | Desfazer / refazer |
| Esc | Limpar a seleção |
| Setas e espaço com foco no teclado virtual | Navegar e alternar a tecla selecionada |

## Compilar

Use o SDK .NET 10 e o NuGet. A primeira restauração baixa as dependências declaradas no projeto. O aplicativo usa Avalonia 11.3.24. Execute na raiz do repositório.

```powershell
dotnet restore tests/Checks.csproj
dotnet run --project src/Phobos.csproj --no-restore
```

### Verificar

O primeiro comando roda as verificações do motor e dos perfis. O segundo também abre uma janela de teste e salva uma captura no caminho indicado e duas imagens auxiliares no mesmo diretório. Não exige teclado conectado.

```powershell
dotnet run --project tests/Checks.csproj --no-restore
dotnet run --project tests/Checks.csproj --no-restore -- --ui "$env:TEMP/phobos-preview.png"
```

[Plano de desenvolvimento](docs/plano.md) · [Como contribuir](CONTRIBUTING.md) · [Licença](LICENSE)

## Uso e colaboração

O código está disponível para uso, modificação e redistribuição nos termos da **PolyForm Noncommercial 1.0.0**. Ao distribuir, inclua os termos ou o link da licença e preserve os avisos exigidos. Consulte o [texto completo](LICENSE) para os usos permitidos.

Projeto independente da comunidade, sem vínculo oficial com a HyperX ou a HP.

---

**English** · Phobos RGB is a source-available desktop lighting editor for the HyperX Mars RGB. Version 0.4.0 supports local profiles and explicitly confirmed lighting writes on Windows. Applying a profile replaces the onboard lighting presets. Native animations are experimental. Contributions in English or Portuguese are welcome.
