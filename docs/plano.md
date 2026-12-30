# Plano de desenvolvimento

A versão 0.4.0 inclui perfis em pasta configurável, consulta HID e gravação de iluminação fixa em um Mars 0951:16C6 revisão 0100. O primeiro teste gravou uma cena com fundo e faixa azuis e WASD laranja. A soma da transferência e o resultado visual foram confirmados. A recuperação após reconexão, os efeitos nativos e o controle contínuo ainda exigem testes.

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

O editor mostra a mesma saída calculada pelo motor para qualquer destino. Realces de seleção pertencem à interface e ficam fora do perfil. Os efeitos recebem coordenadas visuais e identificadores estáveis. Apenas o módulo do teclado conhece endereços físicos.

## Interface

O teclado ocupa o centro. O modo inicial oferece ações para o teclado inteiro. O painel opcional de camadas permite ocultar, isolar e reordenar camadas. O painel de ajustes mostra os parâmetros da camada ativa. A faixa de tempo permite pausar e navegar pela animação. Todos os controles essenciais devem aceitar navegação por teclado e ter nomes acessíveis.

**Salvar no computador**, **Aplicar ao teclado** e **Reproduzir ao vivo** são ações independentes. A interface deve explicar por que determinada ação está indisponível. Quando o dispositivo some, a cena continua editável e qualquer transmissão pendente é interrompida.

## Fora da primeira versão

Atualização de firmware, macros, captura global de teclas, plugins executáveis e suporte a outros modelos ficam para decisões futuras. O editor de iluminação deve ser útil por conta própria.

## Teste físico pendente · Onda e camadas simultâneas

A prévia local passou nos testes de composição. A capacidade do HyperX Mars RGB de misturar animações permanece desconhecida. O quadro estático já foi validado com dois grupos de cores. Testar separadamente a Onda e a Respiração nativas antes de investigar a combinação de efeitos. Não simular animação com gravações contínuas de perfil em Flash.

| Ensaio | Resultado esperado no teclado |
|---|---|
| Onda sem camadas | Confirmar movimento no fundo como referência |
| Onda com Esc fixo | Esc permanece na cor escolhida enquanto as teclas vizinhas mudam |
| Onda com WASD fixo | As quatro teclas mantêm a cor durante um ciclo completo de 12 segundos |
| Onda com Respiração em WASD | Os quatro LEDs pulsam em ritmo próprio sem parar a onda nas demais posições |
| Ocultar ou excluir a camada | A onda volta a ocupar toda a área sem reiniciar o perfil |

Registrar se o resultado depende de transmissão temporária pelo computador ou se o firmware mantém a composição com o editor fechado. Distinguir suporte a cor fixa sobre animação de suporte a duas animações ao mesmo tempo. Se nenhuma composição for suportada, identificar esse limite na interface.
