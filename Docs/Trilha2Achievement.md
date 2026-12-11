# Arte autoral da residência — conquista da barra

## Escopo

Esta implementação pertence exclusivamente à branch `release/trilha-2`, destinada à atividade acadêmica independente da Trilha 2 da residência do IF. Ela não é requisito do artigo e não deve ser integrada à `main`.

## Arte utilizada

O arquivo autoral fornecido para a avaliação é `progression-achievement.png`, derivado do sprite sheet enviado pela autora (`1608×468 px`, 36 frames em grade `6×6`, cada frame `268×78 px`). O importador configura a textura como `Sprite (2D and UI)`, modo `Multiple`, sem mipmaps e com transparência preservada.

## Integração

Os frames são usados no próprio `Image` da barra existente. A animação é acionada uma única vez quando o valor visual chega a 25 pontos; o contador é ocultado, a barra permanece cheia e verde, e pontos adicionais não reiniciam a sequência. O `AnimationClip` é criado em `Assets/Resources/Trilha2/ProgressionAchievement.anim` pelo construtor de assets da Trilha 2.

Nesta versão da residência, as cinco atividades do primeiro nível (`rest`, `play`, `affection`, `give-paw` e `music`) participam da progressão. Cada primeira conclusão concede 5 patinhas e cada repetição concede 1. A meta permanece em 25 pontos; o nível exige as cinco atividades e pelo menos 25 pontos.

Carinho usa o mesmo fluxo de seleção por permanência: o ícone solicita a atividade, o alvo amplo do Shibi recebe a confirmação por dwell e a conclusão registra a recompensa de `affection`. A implementação segue o escopo educacional descrito pelo professor Samuel: protótipo jogável, mecânica compreensível e arte autoral animada, sem alterar o projeto original da `main`.

O protótipo também possui feedback sonoro procedural nas conclusões e recompensas, uma condição de vitória explícita ao concluir as cinco atividades com pelo menos 25 patinhas e um encerramento voluntário da sessão pelo operador. O encerramento não remove pontos nem penaliza a criança.

Bola foi reintegrada usando o prefab e a resposta de Shibi já existentes. Música usa um alvo grande em forma de nota, seleção por permanência e feedback sonoro suave. O HUD apresenta as cinco atividades e permite solicitação por permanência de 2,5 segundos no ícone; os alvos de atividade usam 4 segundos.

O efeito mantém a barra no mesmo RectTransform e aplica uma contração breve e uma iluminação branca temporária no próprio elemento. Não há uma segunda barra nem elementos externos adicionados à interface.

## Evidência e limitações

O sprite sheet foi inspecionado estaticamente. A validação visual em Play Mode deve cobrir a transição para 25, pontos adicionais e reinício de sessão. A arte não representa benefício clínico nem é evidência de validação terapêutica.
