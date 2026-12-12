# Sinais de sono e expressão de descanso

Refinamento na branch `feature/rest-activity-and-progression`, para revisão na PR #1, sem merge.

## Comportamento e configuração

O balão existente usa `Rest.png`: três Z originais, crescentes e levemente inclinados, em lilás, com transparência. A arte é gerada por `BuildRestActivity.UpdateRestIllustration`; o importador, o GUID `2a18d7c1173270e4e8b76eb5da593320` e o fileID 21300000 são preservados. Nenhuma imagem da referência, marca-d'água ou contorno de balão foi copiado.

Após a seleção e a entrada estável em RestSide, a conclusão concede +4 patinhas na primeira vez ou +1 nas repetições, como antes. `RestInterfaceView` apresenta oito letras Z independentes, usando oito elementos TMP previamente criados sob o elemento `RestZzz`. O texto agrupado anterior fica desabilitado.

| Configuração no RestInterfaceView | Padrão |
|---|---|
| Sleep Letters | Oito referências, SleepZ1 a SleepZ8 |
| Sleep Emission Interval | 0,65 s |
| Sleep Letter Lifetime | 3 s |
| Sleep Head Offset | (-25, 105), unidades do Canvas |
| Sleep Travel | (125, 165), trajetória reta ascendente |
| Escala visual ao longo da vida | 0,65 a 1,25 |
| Tamanho base da letra | 44, configurável em cada TMP |

A origem é projetada pela câmera e fixada para cada emissão, evitando oscilações durante o voo. A trajetória fica dentro da área segura; as letras crescem suavemente e perdem opacidade até desaparecer. O pequeno início de opacidade leva 0,18 s, sem piscar. O Canvas mantém sua escala por resolução. Os oito sinais duram aproximadamente 7,55 s de tempo ativo; pausa congela esse relógio, posições, escalas e opacidades.

Depois do último desaparecimento, o controlador solicita RestMode=0 e aguarda RestSideExit → Idle. Não dispara outro pedido automaticamente. O estado final é Awake, separado de Cancelled. Eventos `natural_wake_started` e `natural_wake_completed` identificam o despertar; não concedem pontos e não registram cancelamento.

O intervalo mínimo de sete segundos começa quando a saída do descanso termina e o Animator confirma `Base Layer.Idle` sem transição na camada base. Um valor maior de Free Interval Seconds continua bloqueando novas solicitações até seu término. Espaço pausa/retoma e R reinicia a sessão. Não foram alterados alvo, dwell, progressão ou regras de desbloqueio.

## Expressão facial

A inspeção do GLB original confirmou 121 juntas e zero blend shapes. Existem mandíbula (`jaw_jnt.41`), língua, lábios, olhos e bases/juntas das pálpebras. A mandíbula é filha da cabeça; lábios inferiores e língua descendem dela.

A nova camada de override `RestFace`, com máscara `RestFace.mask`, controla somente a rotação local da mandíbula. O clipe `RestMouthClosed.anim` contém quatro curvas de quaternion; nenhuma curva de posição, escala ou de outro osso. A rotação foi extraída da própria fonte PixCap, quadro 341 a 24 fps (14,208 s), encontrado pela menor distância média entre pares de juntas dos lábios esquerdos. Essa medida auxilia a escolha; a aprovação da expressão depende da inspeção visual.

`RestPoseController` mistura o peso da camada já durante a entrada do repouso, com Facial Blend Seconds = 0,6 s. Ao sair, o peso retorna a zero e a expressão original volta pelas animações existentes. A pausa mantém o peso e o Animator congelados. Não há edição de geometria, rig, texturas, materiais ou dos clipes RestSideEnter/RestSide/RestSideExit.

Olhos e pálpebras foram identificados, mas não receberam uma nova animação nesta etapa: sua expressão original foi preservada. Ajustes manuais adicionais dessas juntas podem ser avaliados separadamente.

## Teste manual

1. Abra SampleScene e entre em Play Mode; aguarde o balão com três Z.
2. Saia do halo e permaneça sobre ele pelo tempo configurado, sem clicar.
3. Observe a entrada lateral, a recompensa única e os Z surgindo um a um acima da cabeça.
4. Pause com Espaço: corpo, expressão, letras e intervalo devem congelar. Retome.
5. Após o oitavo Z desaparecer, observe RestSideExit e o retorno a Idle, sem outro pedido.
6. Use R quando liberado: uma repetição concluída deve conceder somente uma patinha.
7. Em outra tentativa, use Esc durante o repouso: os sinais somem e Shibi sai naturalmente, sem novo crédito.

A bola e os demais menus continuam inativos/placeholders. Não há integração real de rastreamento, EEG ou interpretação clínica. O enquadramento original foi mantido; permanece a limitação já documentada de corte parcial do focinho em retrato 720×1280.

## Evidências

Relatórios antigos descrevem versões anteriores da arte e do fluxo.


### Validação desta revisão

- 36 verificações do fluxo em Play Mode e 10 do modelo de progressão aprovadas, com entrada SyntheticTest.
- Oito emissões, crescimento, trajetória reta, fade completo, pausa e retomada verificados; despertar retornou a Idle sem cancelled ou nova recompensa.
- Comparação facial em frames separados: diferença de 9,834° na mandíbula; a rotação fechada corresponde ao quadro 341 da fonte.
- Auditoria dos 243 transforms originais: nenhuma mudança fixa; somente o Canvas conduzido pela resolução. Sem scripts ausentes; cena salva; bola preservada e inativa.
- GLBs com hashes idênticos; Rest.png.meta idêntico; objetos anteriores do Animator preservados, com acréscimo da camada facial.
- Sem falha de compilação, erro ou aviso novo durante esta revisão; o Console visível terminou sem erros e avisos. O histórico anterior do Pipeline continua separado do resultado atual; o Console não foi limpo.
- Play Mode encerrado e configurações temporárias de Game View, execução em segundo plano e auto-tick restauradas. Build de Player não executado nesta revisão.

[Relatório verificável](Validation/SleepSignalsAndExpression.json).

Solicitação no balão existente:

![Balão com três Z em Play Mode](Images/SleepSignals/Request.png)

Prévia real em Play Mode da pose e dos sinais, sem conceder recompensa:

![Z individuais acima da cabeça](Images/SleepSignals/Sleep.png)

Expressão de repouso, renderização de aproximação feita por câmera temporária no Unity, sem mover a câmera principal:

![Boca fechada durante o repouso](Images/SleepSignals/FaceClosed.png)

[Comparação com expressão original](Images/SleepSignals/FaceOriginal.png) · [Captura durante o fluxo de seleção e recompensa](Images/SleepSignals/AfterSelection.png) · [Idle após o despertar automático](Images/SleepSignals/Awake.png).

### Refinamento de espaçamento e início da expressão

A composição do pictograma foi reduzida uniformemente em 5% e recuada discretamente para a esquerda e para baixo. Cores, inclinação e proporção entre os três Z permanecem iguais. Na arte de 512×512, a margem transparente direita passou de 40 para 55 pixels e a superior de 77 para 92 pixels; esses valores são da imagem, não da tela (limite visual com alfa > 16/255).

A mistura facial agora começa durante RestSide.Enter, inclusive na transição de entrada. O tempo de mistura continua 0,6 s: a antecipação vem da remoção da espera pelo loop estável, sem mudar o clipe ou a pose fechada. Na prévia, o fechamento ocorreu em 0,70 s; no fluxo completo, o peso chegou a 0,9987 em 0,60 s, ainda no estado Enter. A expressão original ao despertar continua preservada.

A revisão passou em 36 verificações do fluxo e 10 do modelo de progressão. Não houve erro nem aviso novo no Console durante estes testes. As oito emissões, o despertar natural, a pausa, o intervalo mínimo e os créditos +4/+1 foram verificados novamente.

Fechamento já durante a entrada, aproximação renderizada no Unity:

![Boca fechada durante a entrada](Images/SleepSignals/EarlyClosed.png)

[Captura do Game View durante a entrada](Images/SleepSignals/EarlyEntry.png). A captura do balão acima foi atualizada com o novo espaçamento.
