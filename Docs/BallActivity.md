# Bola — integração do fluxo comum

Atualização: 17/12/2026. Este documento descreve a implementação em código e
separa o que foi verificado em Play Mode do que ainda depende de validação
visual. Não é evidência de eficácia clínica, de integração BCI/EEG ou de
segurança para uso com crianças.

## Estado atual

`BallActivity` voltou a ser instanciada pelo `RestActivityController` e é a
única dona do ciclo da Bola. A cadeia automática é:

`Descanso → Dar patinha → Carinho → Bola → Descanso`.

A criança também pode solicitar Bola por permanência de 1,75 s no quinto ícone
do HUD. O convite pictográfico bloqueia substituições; a confirmação do alvo
usa 2 s, sem clique. O catálogo mantém `play` como não implementado até a
validação completa, para não apresentar uma atividade como pronta antes da
evidência correspondente.

Estados explícitos:

`Idle`, `AwaitingGrab`, `Carrying`, `StandingUp`, `ReadyToThrow`, `Throwing`,
`Reacting`, `ReturningToIdle`, `Finished`, `Paused` e `Unavailable`.

## Componentes e responsabilidades

- `Assets/Activities/BallActivity.cs`: autorização, convite, dwell, posse,
  detecção de deslocamento intencional, recompensa única, pausa, cancelamento,
  perda de entrada e encerramento.
- `Assets/Activities/BallPawPassPreview.cs`: apresentação pertencente à
  atividade; preserva o prefab, a malha, a rotação, o halo dourado e a sombra de
  contato. Não inicia sozinho.
- `Assets/Activities/BallStandPoseController.cs`: camada procedural reversível
  com quatro momentos autorais, sem deslocar ou escalar a raiz do Shibi.
- `Assets/Activities/BallReactionController.cs`: TailWag e reação curta
  aditiva, sem reescrever o Animator ou seus clipes existentes.
- `Assets/Interaction/ShibbiBeachBall.prefab`: alvo, malha runtime e collider
  existentes; o Rigidbody usado no lançamento é criado em runtime para não
  alterar referências serializadas do prefab.
- `Assets/Activities/RestActivityController.cs` e `PetHud.cs`: reintegração ao
  scheduler, ao intervalo de 7 s, ao bloqueio de concorrência e aos cinco
  ícones.

## Captura e posse

Durante `AwaitingGrab`, o alvo é apresentado em uma área segura do tapete. O
halo acompanha a projeção 3D do centro e do raio visual da bola, aparece antes
da entrada da patinha e preenche com o mesmo `DwellSelector` de 2 s. Ao
confirmar:

1. a sombra de contato é ocultada;
2. o collider fica desativado durante a posse;
3. a bola continua 3D, gira e acompanha a posição válida da entrada;
4. a pose de levantar começa e termina antes de liberar `ReadyToThrow`.

Perda de validade da entrada não conclui a atividade, não atribui fracasso e
exige uma nova amostra válida. O movimento não exige clique, arraste ou gesto
fino.

## Levantar e lançar

`BallStandPoseController` mantém o Animator em Idle e aplica rotações locais
temporárias em pelve, peito, quadris, joelhos e tornozelos. A curva temporal
separa sentado, inclinação, quadril elevado e em pé. O retorno restaura as
rotações originais antes de liberar o próximo convite.

Em `ReadyToThrow`, a atividade aceita deslocamento amplo na direção projetada
do Shibi. A direção e a velocidade são filtros complementares; uma zona de
permanência assistida também pode concluir a intenção sem exigir precisão. O
lançamento só fica habilitado depois da pose em pé.

O Rigidbody permanece cinemático durante a posse. No lançamento, torna-se
dinâmico, usa gravidade, `ContinuousSpeculative` e recebe velocidade com
`ForceMode.VelocityChange`. O destino é calculado pela câmera com a conversão
de espaço de tela/mundo e a bola não é ocultada para simular o arco. O período
de lançamento é limitado e a atividade restaura a bola ao finalizar ou
cancelar.

Referências consultadas para esse contrato técnico:

- [Rigidbody.isKinematic — Unity 6](https://docs.unity3d.com/ja/current/ScriptReference/Rigidbody-isKinematic.html)
- [Rigidbody.AddForce — Unity 6](https://docs.unity3d.com/jp/current/ScriptReference/Rigidbody.AddForce.html)
- [ForceMode — Unity 6](https://docs.unity3d.com/cn/6000.0/ScriptReference/ForceMode.html)
- [Camera.ScreenToWorldPoint e WorldToScreenPoint — Unity 6](https://docs.unity3d.com/kr/6000.0/ScriptReference/Camera.html)
- [Modos de detecção contínua de colisão — Unity 6](https://docs.unity3d.com/ja/6000.0/Manual/physics-optimization-cpu-rigidbody-collision-modes.html)

## Recompensa e encerramento

A recompensa só é creditada depois de `throw_completed`, uma vez por tentativa:
5 patinhas na primeira conclusão e 1 nas repetições. `activity_completed`,
`reward_granted` e `activity_ended` permanecem eventos separados. O retorno ao
Idle é concluído antes de `BeginFreeInterval`; nenhuma nova atividade substitui
o lançamento ou a reação em curso.

Pausa congela a seleção e o lançamento; retomada exige rearme do dwell. Stop,
cancelamento e desativação restauram cursor, alvo, sombra, Rigidbody, pose,
necessidade e reação. O atalho `B` solicita a atividade apenas para testes do
operador; o atalho `T` é um fallback técnico para testar o lançamento. A
interação prevista para a criança não depende desses atalhos.

## Validação

Verificado até o momento:

- compilação do Unity Editor sem erro de compilação;
- cena carregada em Play Mode sem erro de execução observado;
- HUD exibindo os cinco ícones, inclusive Bola;
- convite automático inicial de Descanso visível.

Ainda pendente, antes de mudar `ActivityCatalog.play` para implementado:

- convite automático Carinho → Bola e solicitação manual por dwell;
- halo 3D antes da patinha, progresso de 2 s e captura única;
- bola acompanhando a posse e quatro momentos da pose em pé;
- deslocamento intencional sem clique, rejeição de ruído e perda de entrada;
- arco, rotação, colisão/limite espacial, reação e retorno sentado;
- primeira recompensa, repetição, pausa, cancelamento, stop e regressão de
  Descanso, Dar patinha, Carinho e HUD.

A última captura disponível mostrou a cena e os cinco ícones, mas a instância da
Bola estava em `Unavailable` antes da recuperação do alvo serializado. Essa
captura não é usada como validação do fluxo funcional. Gravação contínua e
quatro capturas autorais do Play Mode ainda não foram anexadas.
