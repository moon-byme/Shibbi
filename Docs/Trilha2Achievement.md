# Arte autoral da residência — conquista da barra

## Escopo

Esta implementação pertence exclusivamente à branch `release/trilha-2`, destinada à atividade acadêmica independente da Trilha 2 da residência do IF. Ela não é requisito do artigo e não deve ser integrada à `main`.

## Arte utilizada

O arquivo autoral fornecido para a avaliação é `progression-achievement.png`, derivado do sprite sheet enviado pela autora (`1608×468 px`, 36 frames em grade `6×6`, cada frame `268×78 px`). O importador configura a textura como `Sprite (2D and UI)`, modo `Multiple`, sem mipmaps e com transparência preservada.

## Integração

Os frames são usados no próprio `Image` da barra existente. A animação é acionada uma única vez quando o valor visual chega a 20 pontos; o contador é ocultado, a barra permanece cheia e verde, e pontos adicionais não reiniciam a sequência. O `AnimationClip` é criado em `Assets/Resources/Trilha2/ProgressionAchievement.anim` pelo construtor de assets da Trilha 2.

Nesta versão da residência, as três atividades do primeiro nível (`rest`, `affection` e `give-paw`) participam da progressão. Cada primeira conclusão concede 6 patinhas e cada repetição concede 1. A meta é de 20 pontos; o nível exige as três atividades e pelo menos 20 pontos.

Carinho usa o mesmo fluxo de seleção por permanência: o ícone solicita a atividade, o alvo amplo do Shibi recebe a confirmação por dwell e a conclusão registra a recompensa de `affection`. A apresentação da branch foi alinhada à PR histórica do projeto Shibbi: halo suave em anel na cabeça, área real de seleção ampla e `Assets/Resources/Affection/PettingHand.png` com a mão invertida e inclinada para baixo durante o gesto. A implementação segue o escopo educacional descrito pelo professor Samuel: protótipo jogável, mecânica compreensível e arte autoral animada, sem alterar o projeto original da `main`.

O protótipo também possui feedback sonoro procedural nas conclusões e recompensas, uma condição de vitória explícita ao concluir as três atividades com pelo menos 20 patinhas e um encerramento voluntário da sessão pelo operador. O encerramento não remove pontos nem penaliza a criança.

Bola e Música foram retiradas do escopo desta branch e não aparecem no HUD nem podem ser solicitadas durante a sessão. O HUD apresenta as três atividades; o clique no ícone inicia diretamente a atividade, sem balão de pensamento, e os alvos continuam usando 4 segundos de permanência.

O efeito mantém a barra no mesmo RectTransform e aplica uma contração breve e uma iluminação branca temporária no próprio elemento. O sheet fornecido contém um fundo roxo/azulado opaco; por isso, a animação usa um material de chave de cor somente durante a reprodução para remover esse fundo sem recriar os 36 frames nem introduzir uma segunda barra.

Ao desbloquear o nível, a mensagem simples foi substituída por uma faixa comemorativa animada dentro do mesmo Canvas, com entrada suave, partículas discretas e desaparecimento automático. Carinho também exibe o halo amplo na cabeça e a mão aberta reutilizada de `GivePaw/OpenPalm`, com movimento suave durante a janela de permanência. Depois de concluir uma atividade, o intervalo automático de 7 segundos é iniciado antes de qualquer nova solicitação automática.

## Evidência e limitações

O sprite sheet foi inspecionado estaticamente. A validação visual em Play Mode deve cobrir a transição para 20, pontos adicionais e reinício de sessão. A arte não representa benefício clínico nem é evidência de validação terapêutica.
