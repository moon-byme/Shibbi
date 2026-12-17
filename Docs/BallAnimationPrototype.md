# Protótipo básico da bola

Este é um preview runtime-only para revisar somente o primeiro passo da
interação da bola. Ele é independente de `BallActivity`: a bola pode ser
capturada e continuar acompanhando a patinha mesmo quando a atividade ainda
não foi iniciada. O preview não substitui `BallActivity`, não altera
pontuação, telemetria ou a cena salva e não representa ainda a animação final
de levantar.

## Revisão

1. Abra `Assets/Scenes/SampleScene.unity`.
2. Entre em Play Mode. O preview inicia automaticamente nessa cena, sem
   aguardar uma solicitação ou estado ativo da atividade Bola.
3. A bola permanece visível em uma área segura do tapete, separada da posição
   dos móveis do quarto. O collider da bola fica desativado durante o preview.
4. O halo dourado aprovado reutiliza `WarmGlow` e `DwellTrack` do cursor e
   aparece somente quando a patinha virtual permanece sobre a bola.
5. A bola gira enquanto permanece dentro do halo. Após um segundo, ela fica
   presa à patinha virtual e a sombra de contato é removida.

Não há lançamento, passe entre as patas, pose procedural ou animação do Shibi
nesta etapa. Ao sair do Play Mode, os estados temporários são restaurados.

## Limites

O controlador atual do projeto possui recursos de `TailWag`, mas este preview
não os aciona. A pose corporal final em pé deve ser confirmada a partir do
clipe aprovado antes de substituir o Idle. Este preview não é a implementação
final da atividade Bola nem uma interação validada com crianças.
