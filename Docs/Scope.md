# Shibbi — escopo funcional vigente (revisão documental de 12/12/2026)

Este documento complementa [AGENTS.md](../AGENTS.md) e prevalece sobre decisões funcionais anteriores registradas nos guias históricos. Os valores descrevem requisitos do MVP. O estado de implementação está resumido no AGENTS.md; resultados técnicos e suas versões estão nos relatórios de cada atividade. Esta revisão documental não modifica o comportamento do jogo nem apresenta nova validação clínica.

## Atividades obrigatórias

| Atividade | Interação e resposta |
|---|---|
| Descanso | Solicitação pictográfica com Z; permanência no halo do tapete; deitar, oito sinais Z e despertar natural. Preservar animação e expressão aprovadas. |
| Dar patinha | Pictograma do Shibi oferecendo a pata a uma mão humana; cursor contextual de palma aberta; permanência no halo próximo à pata dianteira esquerda; cumprimento após a confirmação. |
| Carinho | Solicitação ou escolha pelo ícone; alvo amplo na cabeça; mão contextual de palma para baixo com gesto vertical automático após confirmar; reação suave de cabeça, orelhas, olhos e cauda, sem exigir destreza fina. |
| Música | Solicitação ou escolha pelo ícone; interação musical acessível, som suave e ajustável, sem exigir ritmo. |
| Bola | Nova bola de praia acessível, com seleção por permanência e reação curta do Shibi. O protótipo antigo permanece desativado; não há lançamento, busca ou trajetória precisa. |

Não retirar a bola do catálogo obrigatório. Alimentação, banho, amiga humana e demais expansões ficam fora deste MVP.

## Encerramento comum às cinco atividades

O retorno seguro a Idle é um requisito comum a Descanso, Dar patinha, Carinho, Bola e Música. Antes de liberar outra atividade, encerrar a interação/reação em curso, restaurar os estados temporários sob responsabilidade da atividade e confirmar Idle estável, sem transição corporal pendente. Idle corporal sozinho não libera uma nova atividade: Carinho mantém a camada corporal nessa pose enquanto sua reação continua ativa; a mesma distinção vale para atividades que não precisam de movimento corporal.

Confirmação, sucesso/recompensa e activity_ended são momentos distintos. O intervalo automático só começa após o encerramento efetivo e Idle estável; pausa congela sua contagem. Convite pendente ou atividade ativa bloqueiam novas solicitações por ícones. Pausa, retomada, cancelamento, stop e perda de entrada seguem o contrato comum da sessão; Descanso não substitui a pausa real.

## Interação e interface

Valores vigentes: permanência de 1,75 s nos ícones e de 2 s nos halos. Os dois parâmetros continuam independentes e configuráveis.

Shibi pode iniciar solicitações automaticamente, e a criança pode escolher a próxima atividade disponível pelos cinco ícones do canto inferior esquerdo. Não exigir clique do mouse nem gesto específico dos dedos. A entrada do mouse é apenas simulação da posição do cursor; o futuro rastreamento motor deve poder executar o mesmo fluxo.

| Parâmetro | Valor inicial proposto | Regra |
|---|---:|---|
| Permanência no ícone | 1,75 s | Solicita a atividade e apresenta convite/halo, sem recompensa. |
| Permanência no halo/alvo | 2 s | Confirma a interação, sem clique. |
| Intervalo entre solicitações automáticas | 7 s mínimo | Inicia após retorno completo a Idle, sem transições pendentes. |

Os dois tempos de permanência são independentes e configuráveis. São valores técnicos iniciais para avaliação e adaptação, não prescrição clínica. Exibir progresso contínuo; sair, perder validade da entrada ou pausar reinicia a permanência e exige rearme. Evitar ativação por simples passagem do cursor. Não impor prazo de resposta nem penalizar demora.

Durante o intervalo automático, a criança pode iniciar uma atividade pelos ícones se o cachorro estiver disponível. Enquanto houver pedido no balão (incluindo entrada e saída visual), os ícones ficam bloqueados. Pausa e cancelamento continuam disponíveis; não interromper uma ação corporal em execução. Reiniciar o intervalo ao término da atividade seguinte. Pausa congela a contagem. Registrar a origem da solicitação (automática ou iniciativa da criança) separadamente da origem técnica da entrada (mouse, sintética ou rastreamento).

Preservar balões, pictogramas existentes, acabamento dos cinco ícones, exclamação nas atividades não concluídas (desaparece após primeira conclusão), indicador de nível/patinhas na parte superior e ausência de retrato/nome vertical. Não restaurar contornos extras ou marcas de confirmação. Ícones de atividades ainda não implementadas não devem conceder recompensas nem simular conclusão.

Cursor padrão: patinha virtual. Durante Carinho: usar uma variação da mão de Dar patinha com palma voltada para baixo, dorso visível e manga à direita; após confirmar, movimento automático suave de carinho. Durante Dar patinha: mão humana de palma aberta, manga curta e transição gradual de transparência no punho. Ocultar seta nativa quando cursor personalizado estiver ativo, restaurando-a ao perder foco ou sair.

O halo de Dar patinha deve ficar mais próximo da pata (mais baixo em relação à posição observada pela usuária). A contração suave já observada por ela deve ser preservada na versão que a contém; confirmar o código e a cena correspondentes. Não deixar o halo desaparecer durante a contração; brilho perceptível sem flashes. O efeito de orientação não deve reduzir a área real de seleção; manter o alvo alinhado e o progresso de permanência distinguível.

## Progressão e ciclo de vida

- Primeira conclusão de cada atividade: +5 patinhas. Repetição: +1 patinha. Cinco primeiras conclusões = 25 patinhas, sem repetição obrigatória.
- Nível 1 requer as cinco atividades obrigatórias concluídas ao menos uma vez e saldo mínimo de 25. Repetições não substituem uma atividade obrigatória. Desbloqueio único do acessório; aparência/persistência ainda a definir.
- Ao atingir 25 patinhas, a barra fica totalmente preenchida em verde suave e o contador numérico deixa de ser exibido. Patinhas adicionais continuam sendo creditadas internamente e animadas até o indicador; a barra não excede 100%. A meta visual de pontos concluída não equivale à conclusão do nível: manter nível 0 e exclamações das atividades pendentes até que as cinco obrigatórias sejam concluídas. Não limitar o saldo interno a 25 nem suprimir recompensas válidas.
- Mostrar cinco patinhas na primeira conclusão e uma nas repetições, mantendo a animação e a distribuição próximas ao Shibi e a trajetória até o indicador.
- Uma tentativa tem recibo único. Sem crédito por abrir convite, desistir antes do sucesso ou receber callbacks duplicados.
- Separar sucesso/recompensa (activity_completed, reward_granted) de encerramento efetivo (activity_ended). Descanso pode recompensar quando Shibi se acomoda, Dar patinha quando alcança Hold. O momento deve ser visualmente adequado a cada atividade. Nunca usar o crédito como gatilho do intervalo; aguardar o Idle estável.
- Sem penalidades, perda de pontos ou pressão. Pontuação recreativa não é medida clínica.

## Critérios de aceitação do MVP

1. Solicitar pelo ícone mantendo cursor 1,75 s sem botão; sair antes cancela. Confirmação no halo usa 2 s independentemente do tempo do ícone. Validar perda de entrada, pausa e rearme.
2. Validar encerramento e retorno seguro comuns às cinco atividades, incluindo bloqueio enquanto a atividade estiver ativa mesmo com o corpo em Idle. Conferir seleção manual durante o intervalo de 7 s, quando disponível, e medir o próximo convite automático desde activity_ended.
3. Cinco primeiras conclusões concedem 5 cada e desbloqueiam nível 1 exatamente ao atingir as condições; repetição concede 1; cancelar sem sucesso não pontua; não duplicar recibos. Conferir cinco ícones visuais de recompensa. Testar também 25 ou mais pontos com atividade obrigatória pendente: barra verde cheia sem contador, nível 0, saldo interno crescente e animações preservadas; concluir a última obrigatória deve liberar o nível uma única vez.
4. Conferir halo mais baixo e mão contextual em Play Mode, sem alterar o rig, cenário ou animações aprovadas.
5. Testar regressão do descanso, cumprimento, HUD e bola quando reintegrada; validar foco do cursor, resoluções e logs. Não declarar teste executado sem evidência.

## Estado verificado na publicação de 07/12/2026

A main em 11871a5 contém as PRs #1, #2 e #5. A PR #5 integrou as alterações da PR #3 que antes estavam apenas na feature/give-paw-activity; PetHud.cs foi confirmado na main. A integração foi conferida estaticamente, sem nova execução do Unity. O código da main ainda usa +4/+1, seleção técnica de 1 s e não implementa integralmente o contrato de interação acima. A animação de implosão e seus refinamentos locais não foram confirmados nessa revisão estática. Não há integração Python/MediaPipe/EEG validada de ponta a ponta. Esta revisão é documental; não modifica código, cena ou assets nem executa Play Mode.

Guias anteriores: [Descanso](RestActivityAndProgression.md), [Dar patinha](GivePawActivity.md), [Bola](BallInteraction.md). Os resultados históricos permanecem válidos para as versões testadas, não para os novos parâmetros.

## Incremento de interação e progressão

Implementação e evidências posteriores à revisão documental acima: [ScopeInteraction.md](ScopeInteraction.md). Nenhuma nova atividade integra este incremento.

## Terceira atividade — 08/12/2026

Carinho e o tempo compartilhado de confirmação de 2 s são tratados em [AffectionActivity.md](AffectionActivity.md). A solicitação por ícone mantém 1,75 s. Música e Bola permanecem pendentes nesta etapa; os resultados antigos em ScopeInteraction.md mantêm seus tempos históricos.

### Refinamento de Carinho — 09/12/2026

A mão contextual mantém dorso orientado, dedos para baixo e manga à direita. O gesto automático após confirmação é vertical, sem exigir trajetória da criança. A reação usa bases e pontas existentes das orelhas e retorna ao Idle; rig e clipes originais preservados. [Detalhes e evidências](AffectionActivity.md).

### Reintegração da Bola — 17/12/2026

A Bola foi reintegrada em código ao fluxo comum, preservando o prefab, a aparência e os recursos do protótipo. O preview não inicia sozinho nem opera em paralelo: `BallActivity` compõe `BallPawPassPreview`, `BallStandPoseController` e `BallReactionController` e usa o mesmo `DwellSelector`, HUD, convite pictográfico, pausa, cancelamento e progressão das demais atividades. A cadeia automática anterior foi retirada nesta refatoração: nenhuma atividade é iniciada automaticamente pelo scheduler da `main`, e a próxima sequência fica pendente da definição da usuária. A Bola permanece visível no quarto e solicitável pelo quinto ícone do HUD, mesmo quando `BallActivity` ainda não foi iniciada.

O catálogo ainda mantém `play` como não implementado para o fluxo de produção até a validação do dwell e do rastreamento. A validação visual completa pela Game View, com gravação contínua e retorno a Idle, está registrada em [BallActivity.md](BallActivity.md), incluindo suas limitações.

### Cena somente com o quarto — 09/12/2026

A usuária autorizou retirar os outros cômodos da instância da casa na SampleScene. Preservar integralmente o quarto aprovado, câmera, Shibi, meshes e materiais compartilhados. A fonte GLB permanece reutilizável; não confundir a limpeza das instâncias da cena com recorte ou exclusão do asset fonte. [Implementação e evidências](BedroomOnlyScene.md).
