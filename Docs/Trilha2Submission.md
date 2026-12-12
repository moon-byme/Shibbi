# Trilha 2 — checklist de entrega da residência

Este documento adapta o protótipo da branch `release/trilha-2` aos requisitos dos materiais do professor Samuel. Ele pertence à residência do IF e não é requisito validado do artigo da `main`.

## Identificação para a ficha

- Nome do jogo: Shibbi — Pequenas conquistas
- Engine: Unity `6000.6.3f1`, Universal Render Pipeline
- Cena de entrada: `Assets/Scenes/SampleScene.unity`
- Build: Windows Standalone, a gerar a partir da cena de entrada
- Repositório e quadro de tarefas: preencher com os links reais da equipe
- Número da equipe e nomes: preencher conforme a planilha oficial

## Resumo do jogo

Shibbi é um pequeno jogo de interação acessível. O jogador escolhe, por clique, uma das três atividades: Descanso, Carinho ou Dar patinha. Cada atividade apresenta um alvo amplo; permanecer sobre o alvo por quatro segundos conclui a ação e envia patinhas para a barra de progresso.

Objetivo: concluir as três atividades obrigatórias e acumular pelo menos 20 patinhas durante a sessão.

Condição de vitória: as três atividades foram concluídas pelo menos uma vez e o saldo chegou a 20 ou mais. A barra fica cheia em verde, o contador é ocultado e o HUD mostra o desbloqueio do nível 1 com `CONGRATULATIONS! / LEVEL COMPLETE`.

Condição de encerramento não punitiva: cada balão de uma solicitação automática permanece disponível por 60 segundos. Quando o prazo expira, o pedido é recolhido sem remover patinhas. Após três solicitações automáticas ignoradas, o jogo exibe `SESSION ENDED / 3 REQUESTS MISSED — PRESS R`; `R` reinicia a sessão. Cancelar ou sair do halo não conta como solicitação ignorada.

## Como jogar

- Entrada de desenvolvimento: mouse/debug pelo mesmo contrato usado pelo cursor de patinha.
- Solicitação: clicar em um dos três ícones de atividade; a atividade começa diretamente, sem balão de pensamento.
- Confirmação: manter o cursor no alvo amplo por 4 segundos.
- Pausa: `Space` nos fluxos que oferecem pausa.
- Encerramento/cancelamento: `Esc`.
- Reinício da sessão após três solicitações ignoradas: `R`; teste técnico de Dar patinha: `G`.

O clique permanece disponível para testes do operador, mas não é necessário para o fluxo de permanência.

## Requisitos da rubrica cobertos

### Programação e mecânicas

O fluxo usa uma infraestrutura comum de entrada, permanência, cancelamento, estado de atividade, HUD e progressão. Carinho, Dar patinha e Descanso estão catalogadas como atividades implementadas. A primeira conclusão dá 6 patinhas; repetições dão 1, sem duplicação por recibo.

### Design de nível

O caminho é curto e legível: clicar em um pictograma, permanecer no alvo e receber feedback. Uma atividade em execução não é substituída por outra. O pedido pode ser cancelado e a sessão pode ser encerrada sem penalidade.

### Arte e animação

O personagem, cenário e pictogramas existentes formam a identidade visual base. A responsável também criou a primeira visualização autoral do quarto, preservada como [evidência formal do protótipo visual](Images/Trilha2/Piso-com-Fundo-no-Chao.png), parte dos móveis presentes no ambiente e ajustes expressivos na animação de Descanso do cão. A implementação autoral de Carinho inclui a mão contextual, a reação animada do Shibbi, a cauda e o retorno ao estado `Idle`, portada da PR aprovada para esta branch. O sprite sheet da barra foi avaliado, mas a animação da barra foi removida para preservar o HUD limpo. A ficha final de créditos e a separação completa entre assets autorais, preexistentes e de terceiros serão preenchidas no tópico 5 antes da entrega.

### Áudio

As conclusões, recompensas e vitória possuem feedback sonoro procedural curto.

### Processo e trabalho em equipe

Preencher a ficha com os integrantes, papéis, quadro de tarefas e resumo dos checkpoints. A divisão sugerida é: game design/coordenação, programação, arte/animação, design de nível e áudio/produção. Os nomes, links e evidências devem ser adicionados pela equipe antes da submissão.

### Apresentação e build

Entregar um build Windows compactado ou um link de build jogável, junto com esta ficha preenchida. Na apresentação, mostrar o jogo em execução ou o projeto aberto no Unity e explicar a mecânica central, as escolhas de acessibilidade, a progressão, a arte autoral, o áudio e a construção na engine.

## Evidências e limites

A cena e o código ficam na branch `release/trilha-2`. A validação em Play Mode deve registrar: clique nos três ícones, primeira conclusão, repetição, transição para 20, pontos adicionais, reinício da sessão, pausa/cancelamento, vitória e encerramento incompleto. Este protótipo não é uma terapia validada nem um dispositivo médico.
