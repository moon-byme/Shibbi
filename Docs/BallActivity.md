# Bola — reintegração do MVP

Data da validação: 13/12/2026. Esta documentação descreve o estado técnico do incremento; não é evidência de eficácia clínica nem de integração BCI/EEG.

## Estado

Bola está implementada no catálogo do MVP. A cena contém uma nova instância `PlayableBeachBall` e mantém a instância histórica `Ball` desativada. Música não foi implementada nesta etapa.

Arquivos principais:

- `Assets/Activities/BallActivity.cs`: estado da atividade, convite, permanência, pausa, cancelamento, recompensa e encerramento.
- `Assets/Activities/BallReactionController.cs`: prontidão e reação curta sem deslocamento da raiz.
- `Assets/Interaction/ShibbiBeachBall.prefab`: alvo, malha visível única e `SphereCollider` trigger levemente maior.
- O prefab inclui uma sombra de contato oval e suave, derivada de `Assets/Activities/Art/Glow.png`, para ancorar a bola no tapete; a instância visual `Beach+Ball` da `SampleScene` também possui `BeachBallContactShadow_EditorPreview` salvo fora do Play Mode.
- `Assets/Interaction/Art/ShibbiBeachBall/beach_ball.blend`: fonte Blender fornecida para a nova bola.
- `Assets/Interaction/Art/ShibbiBeachBall/beach_ball.glb`: exportação runtime do `.blend`, com a cor procedural convertida para textura compatível com o Unity.
- `Assets/Interaction/Art/ShibbiBeachBall/ShibbiBeachBallMesh.asset`: malha runtime com 32 segmentos, 59 anéis e quatro submalhas de materiais.
- `Assets/Activities/BallPlayModeValidationHarness.cs` e `Assets/Editor/ShibbiBallValidationMenu.cs`: roteiro técnico temporário acionado pelo menu `Shibbi/Validate Ball in Play Mode`; o objeto do harness não é salvo na cena.

## Modelo e materiais

A apresentação ativa usa `beach_ball.glb`, exportado do `.blend` fornecido e importado pelo glTFast. A textura `beach_ball_base_color.png` preserva o padrão colorido procedural em um material runtime compatível; os objetos auxiliares do `.blend`, como câmera e luz, não são instanciados na cena. Os materiais da bola visível também recebem uma configuração opaca, sem transmissão/metalicidade e com rugosidade moderada, para evitar gradientes escuros excessivos sem remover as faixas coloridas. A sombra de contato é um quad transparente separado: no prefab, é desativado junto com a bola durante o runtime quando a atividade não está disponível; na instância decorativa da `SampleScene`, fica salvo como prévia de edição. A antiga malha procedural permanece no projeto como fallback de autoria, mas não é mais referenciada pelo prefab ativo.

O tamanho visual runtime continua médio-grande (`visualDiameter` 9 no prefab), normalizado a partir dos bounds da malha importada; o collider trigger tem raio 4,74, ligeiramente acima do raio visível. O pictograma da Bola usa escala própria de 0,50 do menor lado interno do balão, independente do tamanho físico. A imagem `internal_ground_ao_texture.jpeg` continua apenas como referência de chão e não é incorporada ao prefab.

## Fluxo compartilhado

O ícone `Activity-play` usa o mesmo `DwellSelector`, entrada e rearme do HUD. A solicitação infantil exige 1,75 s sobre o ícone. O alvo visível usa halo/progresso e exige 2 s de permanência. Clique, arraste, lançamento, ritmo e trajetória precisa não são necessários. A Bola não participa temporariamente da cadeia automática de atividades; a próxima sequência será definida em uma etapa posterior.

Enquanto o convite ou a atividade estão ativos, as demais atividades ficam bloqueadas. O preview visual da bola é independente de `BallActivity` e continua mesmo quando a atividade não foi iniciada. Quando `BallActivity` for solicitada manualmente, o corpo em Idle e os contratos compartilhados continuam válidos; após a reação, o alvo é ocultado, a tentativa termina e `RestActivityController` inicia o intervalo mínimo de 7 s. A solicitação manual continua permitida durante esse intervalo quando Shibi está disponível.

Pausa congela a atividade; retomada exige rearme. Cancelamento, parada e perda de entrada limpam alvo, progresso, necessidade e reação. Uma perda de validade não conclui nem penaliza a tentativa. Cada tentativa tem um recibo único.

## Recompensas e reação

A primeira conclusão concede 5 patinhas; repetições concedem 1. O crédito ocorre uma única vez ao fim da resposta da Bola e é separado de `activity_ended`. A animação das patinhas continua sendo enviada ao indicador depois de 25, sem aumentar a barra além de 100%.

Durante a prontidão, Shibi permanece em Idle com LookAround ocasional e TailWag discreto. A resposta usa pequenas rotações aditivas do peito, cabeça, ombros e cotovelos existentes, com retorno suave ao Idle. Não usa Roll, salto completo nem deslocamento da raiz.

## Halo de Dar patinha

A revisão vigente usa um anel circular dourado no plano horizontal do chão, com raio visual de 0,28 unidade Unity, centrado na projeção de contato de `LF_toes_jnt.109`. A perspectiva pode achatá-lo levemente, mas ele não flutua nem atravessa a malha das patas. A área real permanece independente da contração visual, com margem de interação equivalente a 78 x 62 px e raio de mundo de 0,40 unidade; a referência anexada foi usada somente para posição e formato, sem copiar a marcação vermelha como cor final.

Em Play Mode, a solicitação de Dar patinha foi apresentada com o pictograma contextual e o alvo ficou disponível para permanência; a mudança de posição não altera o fluxo comum, o rearme ou o alcance acessível.

## Validação Play Mode

O Console registrou `BALL_PLAYMODE_VALIDATION_PASS` no roteiro executado em 13/12/2026. O roteiro cobriu:

- solicitação infantil pelo alvo de ícone `Activity-play`;
- alvo acessível, permanência de 2 s, confirmação única e reação;
- cancelamento, pausa, retomada, perda de entrada, rearme e parada segura;
- primeira recompensa (+5), repetição (+1), saldo crescente e encerramento real;
- solicitação manual durante o intervalo e intervalo automático mínimo de 7 s;
- bloqueio de atividade concorrente e retorno ao estado disponível.

Também foi observado o fluxo visual no Game View com as cinco atividades no HUD. O roteiro não constitui validação clínica, não testa webcam/TrackingBridge/EEG e não substitui regressão clínica ou revisão ética. Os avisos históricos `NoSubscription` exibidos pelo ambiente não produziram falha do roteiro da Bola; não foram introduzidas alterações no quarto, câmera, Shibbi, rig ou materiais compartilhados.
