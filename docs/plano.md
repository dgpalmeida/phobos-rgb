# Plano de desenvolvimento

Na versão 0.5, o proprietário confirmou cores fixas por região e Onda nativa. Faltam validar visualmente Respiração, Ciclo, Carga e os níveis de brilho nesta unidade.

## Marcos e critérios de entrega

| Marco | O que entregar | Como verificar |
|---|---|---|
| 1 · Editor offline | Layout US, seleção múltipla, paleta, desfazer e refazer | Pintar WASD, desfazer, refazer e confirmar que as demais teclas permanecem intactas |
| 2 · Efeitos | Camadas com máscara, opacidade, ordem, pausa e avanço no tempo | Reabrir a cena no mesmo instante e comparar todas as cores |
| 3 · Perfis | Arquivos locais versionados, importação e exportação | Rejeitar formato incompatível sem perder a cena aberta |
| 4 · Detecção | Windows como primeiro alvo, identificação e desconexão | Conectar e remover o dispositivo sem alterar suas configurações |
| 5 · Aplicação | Habilitar apenas operações comprovadas para cada revisão | Simular resposta inválida, falha parcial e reconexão antes de testes físicos |
| 6 · Reprodução ao vivo | Condicionada a um canal temporário validado | Medir cadência sustentável sem gravar perfis em memória permanente |

## Organização atual

C# com .NET 10 e Avalonia. O motor recebe o tempo explicitamente e mantém a geometria separada da numeração física.

| Caminho | Responsabilidade |
|---|---|
| `src/Studio* e src/Keyboard.cs` | Seleção, histórico, controles e prévia |
| `src/Engine.cs` | Transformar cena, geometria e instante em cores por elemento |
| `src/Scene.cs` | Validar perfis e manter o histórico |
| `src/ProfileLibrary.cs` | Armazenamento local e escolha da pasta de perfis |
| `src/Mars.cs`, `src/MarsHid.cs` | Presença no Windows e transporte por relatórios HID |
| `src/MarsLighting.cs` | Identificação, montagem dos blocos RGB e verificação da transferência |
| `tests/` | Cenas de referência, tempo controlado e teste de interface |

O editor aproxima os efeitos nativos do firmware. Realces de seleção pertencem à interface e ficam fora do perfil. Os efeitos recebem coordenadas visuais e identificadores estáveis. Apenas o módulo do teclado conhece endereços físicos.

## Interface

O teclado ocupa o centro. O modo inicial oferece ações para o teclado inteiro. O painel opcional de camadas permite ocultar, isolar e reordenar camadas. O painel de ajustes mostra os parâmetros da camada ativa. A faixa de tempo permite pausar e navegar pela animação. Todos os controles essenciais devem aceitar navegação por teclado e ter nomes acessíveis.

**Salvar no computador**, **Aplicar ao teclado** e **Reproduzir ao vivo** são ações independentes. A interface deve explicar por que determinada ação está indisponível. Quando o dispositivo some, a cena continua editável e qualquer transmissão pendente é interrompida.

## Fora da primeira versão

Atualização de firmware, macros, captura global de teclas, plugins executáveis e suporte a outros modelos ficam para decisões futuras. O editor de iluminação deve ser útil por conta própria.

## Reprodução em tempo real

A transferência conhecida grava a configuração em memória permanente. A documentação independente do [NeoGenesis](https://github.com/lexmarcos/NeoGenesis/blob/main/PROTOCOL.md) descreve o mesmo modelo e relata um sinal periódico que mantém a variação de cores de Respiração. Esse sinal não transporta cores arbitrárias.

O Phobos não envia esse sinal nem repete gravações para animar. Onda com WASD fixo continua pendente de um canal temporário comprovado ou suporte explícito do firmware.
