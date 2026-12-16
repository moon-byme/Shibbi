# Protótipo básico da bola

Este é um preview runtime-only para revisar somente o primeiro passo da
atividade da bola. Ele não substitui `BallActivity`, não altera pontuação,
telemetria ou a cena salva e não representa ainda a animação final de levantar.

## Revisão

1. Abra `Assets/Scenes/SampleScene.unity`.
2. Entre em Play Mode. O preview inicia automaticamente nessa cena.
3. A bola permanece visível em uma área segura do tapete, separada da posição
   dos móveis do quarto. O collider da bola fica desativado durante o preview.
4. O halo aparece somente quando a patinha virtual permanece sobre a bola.
5. Após um segundo, a bola fica presa à patinha virtual, a sombra de contato é
   removida e o parâmetro existente `TailWag` é ativado.

Não há lançamento, passe entre as patas, pose procedural ou segunda animação
nesta etapa. Ao sair do Play Mode, os estados temporários são restaurados.

## Limites

O controlador atual do projeto usa `TailWag` como sobreposição da camada de
cauda. A pose corporal final em pé deve ser confirmada a partir do clipe
aprovado antes de substituir o Idle. Este preview não é a implementação final
da atividade Bola nem uma interação validada com crianças.
