# Devlog — Shibbi Trilha 2

Registro cronológico das decisões, implementações e validações da versão da residência. Este documento não descreve o projeto original da `main`.

## 1. Separação de escopo

- A branch de entrega é `release/trilha-2`.
- A `main` continua reservada ao projeto original relacionado ao artigo.
- Bola e Música foram retiradas do MVP da residência.
- O primeiro nível ficou com Descanso, Carinho e Dar patinha.
- A meta vigente é 20 patinhas, conforme decisão da responsável pela branch.

## 2. Protótipo visual e autoria

- A responsável criou o protótipo inicial do quarto, do piso e da composição espacial. A evidência está em [Piso com Fundo no Chão](Images/Trilha2/Piso-com-Fundo-no-Chao.png).
- Parte dos móveis e da composição do quarto também é declarada como contribuição autoral parcial.
- A responsável modificou a expressão do Shibbi durante Descanso. A contribuição é a alteração expressiva integrada à animação, não a autoria integral do modelo, rig ou das animações preexistentes.
- Carinho foi integrado a partir da PR aprovada do projeto original, preservando a distinção entre reutilização e autoria.

## 3. Mecânicas implementadas

- Clique em um dos três ícones inicia a atividade manual sem balão.
- O alvo é confirmado por permanência de quatro segundos.
- A primeira conclusão de cada atividade concede seis patinhas; repetições concedem uma.
- A meta visual de 20 completa a barra em verde e oculta o contador.
- A vitória exige as três atividades obrigatórias e pelo menos 20 patinhas.
- Solicitações automáticas expiram em 60 segundos; três solicitações ignoradas encerram a sessão e `R` reinicia o estado.

## 4. Feedback e apresentação

- O HUD mantém três ícones, halo contextual, mão de Carinho/Dar patinha, recompensa animada e overlay final.
- O overlay final usa paleta quente compatível com o quarto.
- O áudio procedural foi inicialmente conectado a vários eventos; após a validação, a decisão de interface foi restringi-lo a dois marcos: `ActivitySuccess.mp3` sincronizado à chegada das patinhas e `Victory.mp3` na conclusão do nível.

## 5. Validação registrada

- Play Mode foi reaberto e a cena inicial, o balão automático de Descanso e os oito `Z` foram observados.
- O Console visualmente apresentou 0 erros e 0 avisos durante essa sessão.
- A correção do Carinho manual foi feita depois de observar que o clique ainda aguardava o balão.
- Uma nova build Windows foi gerada com sucesso após este registro: `Artifacts/Trilha2Final/ShibbiTrilha2.exe`. O Unity reportou `editorErrors: []`; a proveniência está em `Artifacts/Trilha2Final/ShibbiTrilha2.provenance.json`.
- A captura de áudio loopback não esteve disponível no ambiente de validação, portanto a audição dos cues permanece pendente.

## 6. Correções após a validação da responsável

- O pedido automático de Carinho passou a ser oferecido depois que Dar patinha é concluído, independentemente de a pata ter sido iniciada automaticamente ou pelo ícone.
- `R` passou a reiniciar sempre a sessão inteira, incluindo saldo, histórico de atividades, barra, solicitações, overlays e contadores.
- A barra restaura a cor e o preenchimento iniciais no reinício.
- O feedback sonoro passou a usar uma fonte 2D persistente no HUD, evitando a atenuação do áudio 3D em uma posição fixa.
- Os demais cues foram silenciados para evitar sobrecarga auditiva; somente `ActivitySuccess` e `Victory` permanecem audíveis.
- As partículas textuais da conquista foram limitadas a caracteres ASCII para eliminar os avisos de fonte ausente no Console.
- A build foi recompilada em `Artifacts/Trilha2Final/ShibbiTrilha2.exe`; a execução completa desses fluxos ainda precisa ser repetida no Editor e na build.

## 7. Próxima evidência de entrega

Executar o fluxo completo de vitória/encerramento na build atual, registrar a validação no checklist, anexar a build compactada e preencher os dados externos da ficha oficial.
