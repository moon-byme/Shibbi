# Protótipo básico da bola

Este arquivo registra a origem visual do primeiro passo da interação da bola.
O componente `BallPawPassPreview` agora é uma apresentação pertencente a
`BallActivity`; ele não inicia sozinho e não pode ser usado em paralelo com a
atividade. Assim, a bola só é capturada quando o convite da Bola está ativo,
mantendo a sequência, a pontuação e o encerramento sob a máquina comum.

## Revisão

1. Abra `Assets/Scenes/SampleScene.unity`.
2. Entre em Play Mode e aguarde o convite automático ou solicite Bola pelo
   ícone com permanência de 1,75 s. Não use o menu `Shibbi/Preview Ball
   Paw-Pass`: ele não cria mais uma segunda instância.
3. No convite, a bola fica visível em área segura do tapete, com halo dourado
   3D projetado no contorno da bola e progresso compartilhado de 2 s.
4. Após a captura, a bola permanece 3D, gira, acompanha a entrada e perde a
   sombra de contato. A posse é seguida pela pose em pé e pela prontidão de
   lançamento.

O lançamento usa `Rigidbody` cinemático durante a posse e não cinemático no
arco, com `ContinuousSpeculative` e `ForceMode.VelocityChange`; ao cancelar ou
encerrar, a posição, rotação, collider, sombra e estado transitórios são
restaurados. A pose em pé é uma camada procedural reversível e não move nem
escala a raiz.

## Limites

O controlador atual do projeto possui recursos de `TailWag`; a reação curta
os reutiliza sem substituir os estados existentes do Animator. A validação
visual dos quatro momentos (sentado, inclinação, quadril elevado e em pé),
captura, lançamento sem clique, perda de entrada, pausa, cancelamento e
retorno a Idle ainda precisa ser concluída em Play Mode. Esta documentação não
representa validação clínica.
