# Descanso, interface e progressão

> **Escopo vigente (07/12/2026):** este guia descreve a implementação e os testes históricos. Consulte [Scope.md](Scope.md) para as novas regras de permanência (2,5 s no ícone e 4 s no alvo, configuráveis), iniciativa da criança sem clique, pontuação +5/+1 e intervalo automático após Idle. Os valores e resultados históricos abaixo não comprovam implementação das novas regras.


Implementação em `feature/rest-activity-and-progression`, baseada em `6eb37c51` (feature/ball-interaction). A bola e seus arquivos foram conservados, com sua presença e o pedido automático de brincar desativados na SampleScene. A entrega segue por PR para revisão, sem merge automático.

## Teste manual

1. Abra Assets/Scenes/SampleScene.unity e entre em Play Mode. Cada entrada inicia uma sessão técnica com 0/25 patinhas e nível 0.
2. Aguarde o balão com três Z crescentes. O alvo é o halo dourado no tapete; a cama do fundo e o balão não são alvos.
3. Mova o mouse para fora do halo e depois permaneça dentro dele por 1 segundo, sem clicar. O valor é configurável e foi escolhido exclusivamente para testes técnicos.
4. Sair, perder a validade da entrada ou pausar reinicia a permanência. Após isso, é necessário sair e entrar novamente.
5. A seleção esconde balão e halo. Shibi entra em RestSide pelas transições existentes e repousa no tapete enquanto oito Z individuais sobem, crescem e desaparecem. Depois do último, RestSideExit leva a Idle automaticamente.
6. Quatro patinhas flutuam separadamente e viajam à barra na primeira conclusão. Contagem e preenchimento avançam conforme chegam.
7. O Descanso termina quando o Animator confirma o retorno a `Base Layer.Idle` sem transição na camada base. Só então começa o intervalo livre de pelo menos sete segundos. Durante o intervalo, nenhum convite novo pode ser apresentado, inclusive por solicitação manual. A pausa suspende a contagem e a retomada continua do valor restante.
8. Ao fim do primeiro intervalo após um despertar natural, Shibi pode oferecer Dar patinha uma vez por sessão. As solicitações manuais continuam disponíveis após o intervalo. Uma repetição concluída de Descanso concede uma patinha.

Controles técnicos, com Game View em foco: Espaço pausa/retoma; Esc cancela e solicita a saída natural do repouso; R solicita ou repete quando permitido. Os métodos públicos equivalentes permitem controles acessíveis futuros. O ícone de pata solicita Dar patinha quando disponível. Os ícones de coração e música são visuais.

RestSide é repouso lateral com a cabeça baixa. Zzz é uma convenção visual de descanso; não se presume sono clínico. A raiz do cachorro não é deslocada.

## Componentes e configuração

| Componente | Responsabilidade |
|---|---|
| InteractionSession | Novo identificador anônimo e versão em cada entrada no Play Mode |
| PointerInputRouter | Uma amostra por frame, compartilhada pelo cursor e pela seleção; provedor configurável |
| MousePointerInput | Mouse de desenvolvimento, identificado como simulação; exige foco |
| IDwellTarget / RestInteractionTarget | Projeção elíptica no tapete, raios configuráveis e verificação de limites da tela |
| DwellSelector | Permanência, validade, rearme e trava contra seleção duplicada |
| PetNeedsController / ThoughtBubbleController | Uma solicitação por vez, pictograma Rest e acompanhamento suave da cabeça |
| RestPoseController | RestMode=1; transições naturais de entrada e saída; nenhum trigger corporal pendente |
| RestActivityController | Preparação, seleção, repouso, intervalo, pausa, cancelamento e solicitação futura de levantar |
| ActivityCatalog | Identificadores, obrigatoriedade e disponibilidade das atividades |
| ProgressionModel / ProgressionController | Regras de saldo, recibos únicos, nível e evento futuro de acessório |
| RestInterfaceView | Barra, cursor, menu visual, Zzz e fila de patinhas; não concede saldo |
| InteractionEventLog | Eventos técnicos em memória e exportação manual |

Selecione RestActivity no Hierarchy para configurar Dwell Seconds (1), Request Delay (1,5), Free Interval Seconds (mínimo 7), Rest Mode (1) e controles técnicos. RestRugTarget configura a área de interação; WarmRugHalo contém a superfície visual. RestInterface contém a apresentação e referências da UI. Os tempos de flutuação, voo e escalonamento das patinhas são configuráveis no RestInterfaceView.

O halo utiliza somente uma nova superfície transparente e material próprio; não acrescenta luzes nem altera materiais do quarto. A arte é procedural. O texto usa os recursos oficiais TextMesh Pro do uGUI já instalado.

## Regras de progressão

- Primeira conclusão de cada atividade implementada: 4 patinhas. Repetição: 1.
- Cada conclusão possui um recibo único. Uma chegada visual à barra nunca concede saldo novamente.
- Nesta branch, nível 1 exige pelo menos 25 patinhas e as três atividades obrigatórias (`rest`, `affection` e `give-paw`) concluídas ao menos uma vez.
- O catálogo do MVP contém rest, play, affection, give-paw e music. Apenas rest está habilitada nesta etapa. A lista é configurável antes da implementação das demais atividades.
- Repetir descanso não libera o nível, mesmo ultrapassando 25 patinhas.
- AccessoryUnlocked prepara o identificador level1-accessory, emitido somente na passagem para nível 1. Nenhum acessório é equipado ou liberado antecipadamente.
- Não há penalizações, perdas de patinhas ou prazo para responder.
- O saldo é recreativo e separado das métricas de pesquisa. Não há persistência de saves.

## Sessões, entrada e registros

InteractionSession usa SubsystemRegistration para iniciar cada sessão, inclusive com a configuração existente que desativa recarga de cena e domínio. Novas sessões reiniciam saldo e registros. Reabilitar componentes dentro da mesma sessão preserva saldo e histórico. O roteador restaura o provedor configurado, evitando manter uma fonte sintética dos testes no lugar do mouse.

O contrato da entrada permanece: coordenadas normalizadas [0,1] no viewport completo, origem inferior esquerda, timestamp monotônico do Unity, validade, tipo e identificador da fonte. Frescor máximo de 0,25 s, tolerância futura de 0,05 s; lacunas de frame acima de 0,2 s reiniciam o dwell. A fonte futura deve implementar IInteractionPointerSource e fornecer coordenadas já convertidas para esse contrato.

Não há comunicação efetiva com Python/MediaPipe ou EEG. MouseSimulation e SyntheticTest não são medidas clínicas. Recompilar durante o Play Mode pode reinicializar objetos; conclua a compilação antes de uma sessão técnica.

O schemaVersion=2 mantém os campos anteriores e acrescenta activityId. Eventos: request_presented, target_entered, target_exited, selection_completed, activity_completed, reward_granted, reward_token_arrived, activity_ended, free_interval_started, free_interval_finished, paused, resumed e cancelled. AttemptId é o recibo da conclusão. UTC e tempo monotônico são registrados; duração de seleção é aplicável somente à saída/conclusão do alvo. A exportação pelo InteractionEventLog é manual, sem coleta automática em disco e sem dados pessoais.

## Arquivos e recuperação

- Assets/Activities: catálogo, progressão, entrada, alvo, repouso, fluxo, apresentação e arte.
- Assets/Interaction/InteractionSession.cs: início de sessão.
- Assets/Interaction/DwellSelector.cs e BallInteractionTarget.cs: alvo genérico, preservando a API circular anterior.
- Assets/Interaction/InteractionEventLog.cs: atividade e renovação de sessão.
- Assets/UI/Shibi/PetNeedsController.cs: Rest além de Play.
- Assets/Scenes/SampleScene.unity: configuração da atividade e interface.
- Assets/TextMesh Pro: recursos oficiais, com avisos de licença preservados.
- AgentScripts/BuildRestActivity.cs, ReviewRestInterface.cs e ValidateRestActivity.cs: autoria e verificações fora do Player.

Antes das alterações foram copiados cena, AGENTS e scripts afetados para Artifacts/RestActivity/Backup, junto de pre-rest.bundle. O bundle conserva o histórico Git; arquivos LFS exigem também o armazenamento LFS local ou remoto. A base 6eb37c51 e a main anterior permanecem preservadas.

Ball, BallInteraction e BallDwellIndicator estão desativados; Request Play On Enable está desmarcado. Não reative simultaneamente os fluxos. Os arquivos da bola não foram excluídos.

A cena já está configurada. Build interrompe se encontrar a raiz existente; não o execute novamente sobre a cena pronta. Verificações devem partir de um Play Mode novo e compilação concluída.

Evidências, capturas, limitações e revisões visuais: [RestActivityValidation.md](RestActivityValidation.md).

Correção atual do pictograma e repouso lateral, com capturas para aprovação e limitação em retrato: [RestAppearanceCorrection.md](RestAppearanceCorrection.md).

Refinamento atual: [sinais individuais, despertar natural e camada facial](SleepSignalsAndExpression.md).
