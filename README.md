# Phobos RGB

Editor de iluminação para o **HyperX Mars RGB** (HX-KB3BL3-US). Crie efeitos por tecla e combine até 16 camadas em uma prévia animada.

![Estúdio do Phobos RGB com uma onda colorida e destaque em WASD](docs/estudio.png)

**v0.1.0 · Windows x64** — O editor funciona offline e consulta o Windows para mostrar se o Mars está presente. As cores aparecem na tela. Esta versão não altera o teclado nem lê o que você digita.

## Experimente

1. Clique em **WASD** ou arraste pelas teclas. Use **+ Camada** para criar uma pintura sobre a seleção. Sem uma seleção, a nova camada cobre todo o teclado.
2. Escolha Sólida, Onda, Órbita, Impacto, Poeira ou Respiração. O botão direito sobre uma tecla define a origem espacial. Os efeitos usam as coordenadas do layout.
3. Clique em um código de cor para escolher o canal A ou B e editar o hexadecimal. As amostras rápidas afetam o canal selecionado.
4. **Ver área** recupera a máscara da camada. **Usar seleção** substitui essa máscara. A primeira camada da lista fica por cima. **Solo** isola a camada ativa na prévia.
5. Arraste o marcador de tempo para pausar. Renomeie o perfil na barra superior e clique em **Salvar perfil**. Ao abrir o JSON, a cena volta pausada no instante salvo.

| Atalho | Ação |
|---|---|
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

O primeiro comando roda as verificações do motor e dos perfis. O segundo também abre uma janela de teste e salva uma captura no caminho indicado. Não exige teclado conectado.

```powershell
dotnet run --project tests/Checks.csproj --no-restore
dotnet run --project tests/Checks.csproj --no-restore -- --ui "$env:TEMP/phobos-preview.png"
```

[Plano de desenvolvimento](docs/plano.md) · [Como contribuir](CONTRIBUTING.md) · [Licença](LICENSE)

## Uso e colaboração

O código está disponível para uso, modificação e redistribuição nos termos da **PolyForm Noncommercial 1.0.0**. Ao distribuir, inclua os termos ou o link da licença e preserve os avisos exigidos. Consulte o [texto completo](LICENSE) para os usos permitidos.

Projeto independente da comunidade, sem vínculo oficial com a HyperX ou a HP.

---

**English** · Phobos RGB is a source-available desktop lighting editor for the HyperX Mars RGB. Version 0.1.0 supports offline previews and read-only Windows device detection. It does not write to the keyboard. Contributions in English or Portuguese are welcome.
