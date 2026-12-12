# Escopo funcional vigente — 07/12/2026

Este documento complementa [AGENTS.md](../AGENTS.md) e prevalece sobre decisões funcionais anteriores registradas nos guias históricos. Os valores são requisitos para os próximos incrementos, não alegações de implementação ou validação clínica.

## Atividades obrigatórias

| Atividade | Interação e resposta |
|---|---|
| Descanso | Solicitação pictográfica com Z; permanência no halo do tapete; deitar, oito sinais Z, despertar natural e retorno a Idle. Preservar animação e expressão aprovadas. |
| Dar patinha | Pictograma do Shibi oferecendo a pata a uma mão humana; cursor contextual de palma aberta; permanência no halo próximo à pata dianteira esquerda; cumprimento e retorno a Idle. |
| Carinho | Solicitação ou escolha pelo ícone; alvo amplo na cabeça; resposta amigável com animações disponíveis, sem exigir destreza fina. |
| Música | Fora do escopo da `release/trilha-2`; mantida apenas como possibilidade futura. |
| Bola | Fora do escopo da `release/trilha-2`; o protótipo e o objeto permanecem desativados nesta versão. |

Não retirar a bola do catálogo obrigatório. Alimentação, banho, amiga humana e demais expansões ficam fora deste MVP.

## Interação e interface

Shibi pode iniciar solicitações automaticamente, e a criança pode escolher a próxima atividade disponível clicando em um dos três ícones do canto inferior esquerdo. Na solicitação manual, o clique inicia diretamente a atividade, sem balão de pensamento. A confirmação do alvo continua usando o halo e a permanência.

| Parâmetro | Valor inicial proposto | Regra |
|---|---:|---|
| Permanência no ícone | 2,5 s | Solicita a atividade e apresenta convite/halo, sem recompensa. |
| Permanência no halo/alvo | 4 s | Confirma a interação, sem clique. |
| Intervalo entre solicitações automáticas | 7 s mínimo | Inicia após retorno completo a Idle, sem transições pendentes. |

Os dois tempos de permanência são independentes e configuráveis. São valores técnicos iniciais para avaliação e adaptação, não prescrição clínica. Exibir progresso contínuo; sair, perder validade da entrada ou pausar reinicia a permanência e exige rearme. Evitar ativação por simples passagem do cursor. Solicitações automáticas exibidas no balão expiram após 60 segundos; a expiração recolhe o pedido sem remover pontos e, após três pedidos ignorados, encerra a sessão para reinício. A atividade manual pelo ícone não usa esse prazo.

Durante o intervalo automático, a criança pode iniciar uma atividade pelos ícones se o cachorro estiver disponível. Uma solicitação pendente pode ser substituída de forma segura; não interromper uma ação corporal em execução. Reiniciar o intervalo ao término da atividade seguinte. Pausa congela a contagem. Registrar a origem da solicitação (automática ou iniciativa da criança) separadamente da origem técnica da entrada (mouse, sintética ou rastreamento).

Preservar balões, pictogramas existentes, acabamento dos três ícones, exclamação nas atividades não concluídas (desaparece após primeira conclusão), indicador de nível/patinhas na parte superior e ausência de retrato/nome vertical. Não restaurar contornos extras ou marcas de confirmação. Ícones de atividades fora do escopo não devem aparecer, conceder recompensas ou simular conclusão.

Cursor padrão: patinha virtual. Durante Dar patinha: mão humana de palma aberta, manga curta e transição gradual de transparência no punho. Ocultar seta nativa quando cursor personalizado estiver ativo, restaurando-a ao perder foco ou sair.

O halo de Dar patinha deve ficar mais próximo da pata (mais baixo em relação à posição observada pela usuária). A contração suave já observada por ela deve ser preservada na versão que a contém; confirmar o código e a cena correspondentes. Não deixar o halo desaparecer durante a contração; brilho perceptível sem flashes. O efeito de orientação não deve reduzir a área real de seleção; manter o alvo alinhado e o progresso de permanência distinguível.

## Progressão e ciclo de vida

- Primeira conclusão de cada atividade: +6 patinhas. Repetição: +1 patinha. A meta da residência é de 20 patinhas.
- Nível 1 requer as três atividades obrigatórias (`rest`, `affection` e `give-paw`) concluídas ao menos uma vez e saldo mínimo de 20. Repetições não substituem uma atividade obrigatória. Desbloqueio único do acessório; aparência/persistência ainda a definir.
- Ao atingir 20 patinhas, a barra fica totalmente preenchida em verde suave e o contador numérico deixa de ser exibido. Patinhas adicionais continuam sendo creditadas internamente e animadas até o indicador; a barra não excede 100%. A meta visual de pontos concluída não equivale à conclusão do nível: manter nível 0 e exclamações das atividades pendentes até que as três obrigatórias sejam concluídas. Não limitar o saldo interno a 20 nem suprimir recompensas válidas.
- Mostrar seis patinhas na primeira conclusão e uma nas repetições, mantendo a animação e a distribuição próximas ao Shibi e a trajetória até o indicador.
- Uma tentativa tem recibo único. Sem crédito por abrir convite, desistir antes do sucesso ou receber callbacks duplicados.
- Separar sucesso/recompensa (activity_completed, reward_granted) de encerramento efetivo (activity_ended). Descanso pode recompensar quando Shibi se acomoda, Dar patinha quando alcança Hold. O momento deve ser visualmente adequado a cada atividade. Nunca usar o crédito como gatilho do intervalo; aguardar o Idle estável.
- Sem penalidades, perda de pontos ou pressão. Pontuação recreativa não é medida clínica.

## Critérios de aceitação para implementação futura

1. Solicitar pelo ícone mantendo cursor 2,5 s sem botão; sair antes cancela. Confirmação no halo usa 4 s independentemente do tempo do ícone. Validar perda de entrada, pausa e rearme.
2. Validar seleção manual durante os 7 s em Idle e impossibilidade de interromper sono, levantamento ou cumprimento em andamento. Medir intervalo automático desde activity_ended.
3. As primeiras conclusões concedem 6 cada e as repetições 1; cancelar sem sucesso não pontua; não duplicar recibos. Conferir os ícones visuais de recompensa. Testar também 20 ou mais pontos com atividade obrigatória pendente: barra verde cheia sem contador, nível 0, saldo interno crescente e animações preservadas; concluir a última obrigatória deve liberar o nível uma única vez.
4. Conferir halo mais baixo e mão contextual em Play Mode, sem alterar o rig, cenário ou animações aprovadas.
5. Testar regressão do descanso, cumprimento, HUD e bola quando reintegrada; validar foco do cursor, resoluções e logs. Não declarar teste executado sem evidência.

## Estado verificado na publicação de 07/12/2026

A main em 11871a5 contém as PRs #1, #2 e #5. A PR #5 integrou as alterações da PR #3 que antes estavam apenas na feature/give-paw-activity; PetHud.cs foi confirmado na main. A integração foi conferida estaticamente, sem nova execução do Unity. O código da main ainda usa +4/+1, seleção técnica de 1 s e não implementa integralmente o contrato de interação acima. A animação de implosão e seus refinamentos locais não foram confirmados nessa revisão estática. Não há integração Python/MediaPipe/EEG validada de ponta a ponta. Esta revisão é documental; não modifica código, cena ou assets nem executa Play Mode.

Guias anteriores: [Descanso](RestActivityAndProgression.md), [Dar patinha](GivePawActivity.md), [Bola](BallInteraction.md). Os resultados históricos permanecem válidos para as versões testadas, não para os novos parâmetros.
