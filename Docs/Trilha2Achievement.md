# Arte autoral da residência — conquista da barra

## Escopo

Esta implementação pertence exclusivamente à branch `release/trilha-2`, destinada à atividade acadêmica independente da Trilha 2 da residência do IF. Ela não é requisito do artigo e não deve ser integrada à `main`.

## Animação da conquista

A primeira versão baseada no sprite sheet foi removida da branch porque o arquivo fornecido continha fundo roxo/azulado opaco e introduzia pixels externos na barra. A barra atual apenas completa o preenchimento em verde suave ao atingir a meta; não há feixes, contração, contorno neon ou segunda barra.

## Integração

## Autoria declarada — registro preliminar

Conforme declaração da responsável pela residência, devem ser reconhecidas como contribuições autorais:

- a primeira visualização/conceito do quarto, registrada na evidência formal [Piso com Fundo no Chão](Images/Trilha2/Piso-com-Fundo-no-Chao.png);
- parte dos móveis e elementos de composição do quarto;
- ajustes expressivos autorais realizados pela responsável na animação de Descanso do cão, sem reivindicar autoria integral do personagem, rig ou de todas as animações;
- a implementação visual e animada específica de Carinho descrita neste documento.

Este registro é preliminar. A ficha definitiva do tópico 5 deverá identificar os arquivos finais, os assets preexistentes e os materiais de terceiros, além de confirmar quais elementos autorais estão efetivamente integrados à cena entregue.

### Evidência formal de autoria visual

O arquivo [Piso com Fundo no Chão](Images/Trilha2/Piso-com-Fundo-no-Chao.png) é o protótipo visual autoral do ambiente do quarto, criado pela responsável pela residência antes da composição final em 3D. Ele documenta a proposta inicial de piso, móveis, janela, tapete e organização espacial. A imagem é evidência de processo e autoria do protótipo; não implica autoria integral dos modelos 3D, materiais ou animações que foram reaproveitados de outras fontes.

Ao atingir 20 pontos, o contador é ocultado e a barra permanece cheia e verde; pontos adicionais não alteram esse estado. A apresentação de conquista do nível está em `Assets/Activities/Trilha2VictoryOverlay.cs`.

Nesta versão da residência, as três atividades do primeiro nível (`rest`, `affection` e `give-paw`) participam da progressão. Cada primeira conclusão concede 6 patinhas e cada repetição concede 1. A meta é de 20 pontos; o nível exige as três atividades e pelo menos 20 pontos.

Carinho usa o mesmo fluxo de seleção por permanência: o ícone solicita a atividade, o alvo amplo do Shibi recebe a confirmação por dwell e a conclusão registra a recompensa de `affection`. A apresentação da branch foi alinhada à PR histórica do projeto Shibbi: halo suave em anel na cabeça, área real de seleção ampla e `Assets/Resources/Affection/PettingHand.png` com a mão invertida e inclinada para baixo durante o gesto. A implementação segue o escopo descrito pelo professor Samuel: protótipo jogável, mecânica compreensível e arte autoral animada, sem alterar o projeto original da `main`.

O protótipo também possui feedback sonoro procedural nas conclusões e recompensas, uma condição de vitória explícita ao concluir as três atividades com pelo menos 20 patinhas e encerramento após três solicitações automáticas ignoradas. O encerramento não remove pontos.

Bola e Música foram retiradas do escopo desta branch e não aparecem no HUD nem podem ser solicitadas durante a sessão. O HUD apresenta as três atividades; o clique no ícone inicia diretamente a atividade, sem balão de pensamento, e os alvos continuam usando 4 segundos de permanência.

A barra mantém o mesmo RectTransform e, ao atingir 20, passa diretamente para o preenchimento verde completo. Não há sprite sheet, material de chave de cor ou segunda barra envolvidos.

Ao concluir o único nível, a mensagem final é `CONGRATULATIONS!` com `LEVEL COMPLETE`: uma faixa comemorativa central começa pequena, cresce suavemente até ocupar boa parte da tela, usa uma paleta quente de madeira/creme com detalhes dourados e partículas discretas, e desaparece automaticamente. Carinho também exibe o halo amplo na cabeça e a mão específica de `Affection/PettingHand`, com movimento suave somente depois da confirmação do halo. Depois de concluir uma atividade, o intervalo automático de 7 segundos é iniciado antes de qualquer nova solicitação automática.

## Evidência e limitações

A validação visual em Play Mode deve cobrir a transição para 20, ausência de pixels azuis, pontos adicionais e reinício de sessão. A arte não representa benefício clínico nem é evidência de validação terapêutica.
