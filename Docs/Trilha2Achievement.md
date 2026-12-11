# Arte autoral da residência — conquista da barra

## Escopo

Esta implementação pertence exclusivamente à branch `release/trilha-2`, destinada à atividade acadêmica independente da Trilha 2 da residência do IF. Ela não é requisito do artigo e não deve ser integrada à `main`.

## Animação da conquista

A primeira versão baseada no sprite sheet foi removida da branch porque o arquivo fornecido continha fundo roxo/azulado opaco e introduzia pixels externos na barra. A versão atual é procedural e autoral: usa o próprio `Image` verde da barra, dois feixes brancos inclinados que percorrem sua extensão, uma contração breve e um contorno branco neon temporário. Não há sprite sheet, Animator ou segunda barra envolvidos.

## Integração

O efeito é acionado uma única vez quando o valor visual chega a 20 pontos; o contador é ocultado, a barra permanece cheia e verde, e pontos adicionais não reiniciam a sequência. A implementação está em `Assets/Activities/Trilha2AchievementAnimation.cs`.

Nesta versão da residência, as três atividades do primeiro nível (`rest`, `affection` e `give-paw`) participam da progressão. Cada primeira conclusão concede 6 patinhas e cada repetição concede 1. A meta é de 20 pontos; o nível exige as três atividades e pelo menos 20 pontos.

Carinho usa o mesmo fluxo de seleção por permanência: o ícone solicita a atividade, o alvo amplo do Shibi recebe a confirmação por dwell e a conclusão registra a recompensa de `affection`. A apresentação da branch foi alinhada à PR histórica do projeto Shibbi: halo suave em anel na cabeça, área real de seleção ampla e `Assets/Resources/Affection/PettingHand.png` com a mão invertida e inclinada para baixo durante o gesto. A implementação segue o escopo educacional descrito pelo professor Samuel: protótipo jogável, mecânica compreensível e arte autoral animada, sem alterar o projeto original da `main`.

O protótipo também possui feedback sonoro procedural nas conclusões e recompensas, uma condição de vitória explícita ao concluir as três atividades com pelo menos 20 patinhas e um encerramento voluntário da sessão pelo operador. O encerramento não remove pontos nem penaliza a criança.

Bola e Música foram retiradas do escopo desta branch e não aparecem no HUD nem podem ser solicitadas durante a sessão. O HUD apresenta as três atividades; o clique no ícone inicia diretamente a atividade, sem balão de pensamento, e os alvos continuam usando 4 segundos de permanência.

O efeito mantém a barra no mesmo RectTransform e aplica uma contração breve e uma iluminação branca temporária no próprio elemento. O sheet fornecido contém um fundo roxo/azulado opaco; por isso, a animação usa um material de chave de cor somente durante a reprodução para remover esse fundo sem recriar os 36 frames nem introduzir uma segunda barra.

Ao concluir o único nível, a mensagem final é `PARABÉNS! VOCÊ CONSEGUIU!`: uma faixa comemorativa central começa pequena, cresce suavemente até ocupar boa parte da tela, exibe partículas discretas e desaparece automaticamente. Carinho também exibe o halo amplo na cabeça e a mão específica de `Affection/PettingHand`, com movimento suave somente depois da confirmação do halo. Depois de concluir uma atividade, o intervalo automático de 7 segundos é iniciado antes de qualquer nova solicitação automática.

## Evidência e limitações

A validação visual em Play Mode deve cobrir a transição para 20, ausência de pixels azuis, pontos adicionais e reinício de sessão. A arte não representa benefício clínico nem é evidência de validação terapêutica.
