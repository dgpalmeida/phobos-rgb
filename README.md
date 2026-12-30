# Phobos RGB

[![Baixar para Windows x64](https://img.shields.io/badge/Baixar_para_Windows-x64-ff723f?style=for-the-badge)](https://github.com/dgpalmeida/phobos-rgb/releases/latest/download/Phobos-RGB-Setup-win-x64.exe)
[![Versão](https://img.shields.io/github/v/release/dgpalmeida/phobos-rgb?style=for-the-badge)](https://github.com/dgpalmeida/phobos-rgb/releases)
[![Testes](https://github.com/dgpalmeida/phobos-rgb/actions/workflows/windows.yml/badge.svg)](https://github.com/dgpalmeida/phobos-rgb/actions/workflows/windows.yml)

Editor de iluminação para o **HyperX Mars RGB** (HX-KB3BL3-US). Personalize as cores por tecla com até 16 camadas ou escolha uma animação nativa do Mars.

![Estúdio do Phobos RGB com o perfil Marte azul](docs/estudio.png)

**Windows 10 e 11 x64** · Editor offline com gravação de iluminação no HyperX Mars RGB (0951:16C6, revisão 0100). O Phobos usa o HID do Windows sem capturar digitação. O Genesis não é necessário para usar o aplicativo.

## Instalação

1. [Baixe o instalador](https://github.com/dgpalmeida/phobos-rgb/releases/latest/download/Phobos-RGB-Setup-win-x64.exe). O runtime do .NET está incluído. O instalador ainda não tem assinatura digital. Para conferir a integridade, compare o resultado de `Get-FileHash .\Phobos-RGB-Setup-win-x64.exe` com o arquivo SHA256SUMS.txt da [mesma versão](https://github.com/dgpalmeida/phobos-rgb/releases/latest).
2. Execute o instalador na sua conta e abra **Phobos RGB** no menu Iniciar. O atalho na área de trabalho é opcional.
3. Na engrenagem, configure o idioma, o fechamento para a bandeja e a inicialização com o Windows. Por padrão, o programa só inicia quando você o abre.

**Na bandeja**, a prévia e a detecção USB ficam pausadas. Clique no planeta para voltar ao editor. Clique com o botão direito e escolha **Sair** antes de atualizar ou desinstalar. Use **Configurações → Aplicativos → Phobos RGB → Desinstalar** no Windows. Os perfis e as preferências locais são preservados.

## Do perfil ao teclado

1. Escolha um nome na barra superior e clique em **Salvar perfil**. Os arquivos ficam em `Documentos/Phobos RGB/Perfis`. O ícone de pasta permite mudar a biblioteca. A escolha fica salva neste computador e os arquivos antigos permanecem no lugar.
2. Escolha um perfil na lista ao lado do modelo para carregar a prévia. Para adicionar um JSON externo, use **Abrir**, depois **Salvar perfil**. A lista reconhece arquivos `.phobos.json`.
3. Feche o Genesis e conecte um único Mars. **Testar** consulta o dispositivo e verifica a soma da resposta, sem gravar iluminação.
4. Confira a cena e clique em **Aplicar no Mars**. Confirme somente se quiser substituir as configurações de iluminação na memória permanente. Aguarde a confirmação antes de desconectar.

**A gravação substitui a personalização e os cinco ajustes de efeitos nativos.** O Phobos não lê nem restaura o banco de cores anterior do hardware. Preserve os perfis do configurador antigo. Ctrl+Z afeta apenas a edição local.

| Cena | Resultado no dispositivo |
|---|---|
| Cores por tecla, faixa e camadas | Quadro fixo da prévia. Testado em um Mars com fundo e faixa azuis e WASD laranja. |
| Onda | Animação nativa confirmada pelo proprietário. Quatro direções e cores do firmware. |
| Respiração, Ciclo e Carga | Animações nativas experimentais. Respiração usa uma cor, Ciclo usa o espectro e Carga usa a paleta do Genesis. |
| Apagado | Todas as posições recebem preto. Aumente o brilho e aplique novamente para reacender. |

## Experimente

1. Para uma única cor, clique em **Cor fixa em tudo**. Arraste no espectro, ajuste a luminosidade à direita ou digite RGB ou HEX. **Aplicar em tudo** substitui a composição inteira. Ctrl+Z recupera as camadas anteriores.
2. Para colorir uma região, escolha **Cor fixa**, selecione WASD ou arraste nas teclas e clique em uma amostra. **Limpar** volta ao fundo. **Camadas** permite editar a área, a ordem e a opacidade.
3. Escolher uma animação suspende as camadas até voltar ao modo fixo. Brilho e velocidade usam cinco níveis. A prévia é aproximada. Pausar a prévia não muda o efeito gravado.
4. Perfis antigos com animações por região, Impacto, Órbita ou Poeira são recusados sem modificar o arquivo. Em perfis compatíveis os valores são ajustados aos níveis do dispositivo.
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

O primeiro comando roda as verificações do motor e dos perfis. O segundo também abre uma janela de teste e salva uma captura no caminho indicado e três imagens auxiliares no mesmo diretório. Não exige teclado conectado.

```powershell
dotnet run --project tests/Checks.csproj --no-restore
dotnet run --project tests/Checks.csproj --no-restore -- --ui "$env:TEMP/phobos-preview.png"
```

[Histórico](CHANGELOG.md) · [Publicar versão](docs/versoes.md) · [Plano de desenvolvimento](docs/plano.md) · [Como contribuir](CONTRIBUTING.md) · [Licença](LICENSE)

## Uso e colaboração

O código está disponível para uso, modificação e redistribuição nos termos da **PolyForm Noncommercial 1.0.0**. Ao distribuir, inclua os termos ou o link da licença e preserve os avisos exigidos. Consulte o [texto completo](LICENSE) para os usos permitidos.

Projeto independente da comunidade, sem vínculo oficial com a HyperX ou a HP.

---

**English** · Phobos RGB is a source-available desktop lighting editor for the HyperX Mars RGB. The [Windows x64 installer](https://github.com/dgpalmeida/phobos-rgb/releases/latest/download/Phobos-RGB-Setup-win-x64.exe) includes the runtime. Select English in Settings and restart the app. Phobos supports local profiles and explicitly confirmed lighting writes on Windows. Applying a profile replaces the onboard lighting presets. Native animations are experimental. Contributions in English or Portuguese are welcome.
