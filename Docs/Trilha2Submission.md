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

Shibbi é um pequeno jogo de interação acessível. O jogador escolhe uma atividade permanecendo sobre um dos cinco ícones: Descanso, Bola, Carinho, Dar patinha ou Música. Cada atividade apresenta um pedido visual e um alvo amplo; permanecer sobre o alvo conclui a ação e envia patinhas para a barra de progresso.

Objetivo: concluir as cinco atividades obrigatórias e acumular pelo menos 25 patinhas.

Condição de vitória: as cinco atividades foram concluídas pelo menos uma vez e o saldo chegou a 25 ou mais. A barra fica cheia, a animação autoral de conquista toca uma vez e o HUD mostra o desbloqueio do nível 1.

Condição de encerramento: o operador pode encerrar a sessão com `Esc` quando o jogo está aguardando uma atividade. O encerramento é voluntário, não remove patinhas e não é apresentado como punição.

## Como jogar

- Entrada de desenvolvimento: mouse/debug pelo mesmo contrato usado pelo cursor de patinha.
- Solicitação: manter o cursor sobre um ícone por 2,5 segundos.
- Confirmação: manter o cursor no alvo amplo por 4 segundos.
- Pausa: `Space` nos fluxos que oferecem pausa.
- Encerramento/cancelamento: `Esc`.
- Reinício técnico de Descanso: `R`; teste técnico de Dar patinha: `G`.

O clique permanece disponível para testes do operador, mas não é necessário para o fluxo de permanência.

## Requisitos da rubrica cobertos

### Programação e mecânicas

O fluxo usa uma infraestrutura comum de entrada, permanência, cancelamento, estado de atividade, HUD e progressão. Bola, Carinho, Dar patinha, Descanso e Música estão catalogadas como atividades implementadas. A primeira conclusão dá 5 patinhas; repetições dão 1, sem duplicação por recibo.

### Design de nível

O caminho é curto e legível: escolher um pictograma, aguardar o pedido visual, permanecer no alvo e receber feedback. Uma atividade em execução não é substituída por outra. O pedido pode ser cancelado e a sessão pode ser encerrada sem penalidade.

### Arte e animação

O personagem, cenário e pictogramas existentes formam a identidade visual base. A animação autoral da barra usa o sprite sheet fornecido, separado em 36 frames, e é integrada ao próprio indicador quando a meta visual é atingida.

### Áudio

As conclusões, recompensas e vitória possuem feedback sonoro procedural curto. Música também produz feedback sonoro suave na seleção do alvo, sem exigir ritmo e sem depender de arquivos externos ainda não disponíveis.

### Processo e trabalho em equipe

Preencher a ficha com os integrantes, papéis, quadro de tarefas e resumo dos checkpoints. A divisão sugerida é: game design/coordenação, programação, arte/animação, design de nível e áudio/produção. Os nomes, links e evidências devem ser adicionados pela equipe antes da submissão.

### Apresentação e build

Entregar um build Windows compactado ou um link de build jogável, junto com esta ficha preenchida. Na apresentação, mostrar o jogo em execução ou o projeto aberto no Unity e explicar a mecânica central, as escolhas de acessibilidade, a progressão, a arte autoral, o áudio e a construção na engine.

## Evidências e limites

A cena e o código ficam na branch `release/trilha-2`. A validação em Play Mode deve ser repetida antes da entrega para registrar: seleção das cinco atividades, primeira conclusão, repetição, transição para 25, pontos adicionais, reinício da sessão, pausa/cancelamento e encerramento. Este protótipo não é uma terapia validada nem um dispositivo médico.
