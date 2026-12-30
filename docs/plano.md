# Plano de desenvolvimento

A primeira versão deve responder a uma pergunta simples. Consigo criar um efeito, fechar o editor e recuperar a mesma cena sem depender de um teclado conectado?

## Marcos e critérios de entrega

| Marco | O que entregar | Como verificar |
|---|---|---|
| 1 · Editor offline | Layout US, seleção múltipla, paleta, desfazer e refazer | Pintar WASD, desfazer, refazer e confirmar que as demais teclas permanecem intactas |
| 2 · Efeitos | Camadas com máscara, opacidade, ordem, pausa e avanço no tempo | Reabrir a cena no mesmo instante e comparar todas as cores |
| 3 · Perfis | Arquivos locais versionados, importação e exportação | Rejeitar formato incompatível sem perder a cena aberta |
| 4 · Detecção | Windows como primeiro alvo, identificação e desconexão | Conectar e remover o dispositivo sem alterar suas configurações |
| 5 · Aplicação | Habilitar apenas operações comprovadas para cada revisão | Simular resposta inválida, falha parcial e reconexão antes de testes físicos |
| 6 · Reprodução ao vivo | Condicionada a um canal temporário validado | Medir cadência sustentável sem gravar perfis em memória permanente |

## Organização proposta

Criar cada diretório junto com sua primeira implementação e seus testes. A linguagem e o framework ainda estão em avaliação.

| Caminho previsto | Responsabilidade |
|---|---|
| `src/editor/` | Seleção, histórico, controles e prévia |
| `src/engine/` | Transformar cena, geometria e instante em cores por elemento |
| `src/profiles/` | Validar, salvar e migrar documentos locais |
| `src/devices/mars/` | Detectar capacidades do Mars e traduzir operações autorizadas |
| `tests/` | Cenas de referência, relógio controlado e dispositivo simulado |

O editor mostra a mesma saída calculada pelo motor para qualquer destino. Realces de seleção pertencem à interface e ficam fora do perfil. Os efeitos recebem coordenadas visuais e identificadores estáveis. Apenas o módulo do teclado conhece endereços físicos.

## Interface

O teclado ocupa o centro. Uma lista de camadas permite ocultar, isolar e reordenar efeitos. O painel lateral mostra os parâmetros da seleção. A faixa de tempo aparece ao editar animações. Todos os controles essenciais devem aceitar navegação por teclado e ter nomes acessíveis.

**Salvar no computador**, **Aplicar ao teclado** e **Reproduzir ao vivo** são ações independentes. A interface deve explicar por que determinada ação está indisponível. Quando o dispositivo some, a cena continua editável e qualquer transmissão pendente é interrompida.

## Fora da primeira versão

Atualização de firmware, macros, captura global de teclas, plugins executáveis e suporte a outros modelos ficam para decisões futuras. O editor de iluminação deve ser útil por conta própria.
