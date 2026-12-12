# Trilha 2 — créditos e evidências

Este registro pertence exclusivamente à `release/trilha-2`. Ele separa autoria declarada, reutilização do projeto Petble/Shibbi e dependências externas, sem transferir esses créditos para a `main`.

| Elemento | Classificação | Evidência/localização | Observação |
|---|---|---|---|
| Protótipo inicial do quarto, piso e organização espacial | Autoria declarada da responsável | [Piso com Fundo no Chão](Images/Trilha2/Piso-com-Fundo-no-Chao.png) | Arte de processo, não reivindica autoria integral dos modelos 3D finais. |
| Parte dos móveis e composição do quarto | Autoria declarada parcial | Cena `Assets/Scenes/SampleScene.unity` | Identificar individualmente na ficha final se a equipe exigir granularidade por asset. |
| Ajustes expressivos no Descanso do cão | Autoria declarada parcial da responsável | `Assets/Animations/Shibi/Clips/RestMouthClosed.anim`, `RestFace` e fluxo de Descanso na cena | A responsável modificou a expressão apresentada durante o repouso; as animações originais, o rig e o modelo não são reivindicados integralmente. |
| Mão, halo e reação de Carinho | Reutilização/integração da PR aprovada | `Assets/Activities/AffectionActivity.cs`, `Assets/Resources/Affection/` | Implementação portada para a branch da residência; distinguir criação do asset de integração do código. |
| Modelo do Shibbi, animações base e cenário 3D restante | Preexistente/reutilizado | `Assets/` e cena | Fonte e licença devem ser conferidas na ficha de assets antes da entrega. |
| Unity, URP, Input System e TextMesh Pro | Ferramentas/dependências | `Packages/manifest.json` | Não são arte autoral da equipe. |
| Áudio procedural de feedback da Trilha 2 | Implementação desta branch | `Assets/Activities/Trilha2FeedbackAudio.cs` | Não usa gravação de participante nem arquivo externo. |

## Critério de evidência

A imagem do protótipo é uma evidência formal de processo autoral. A ficha do tópico 5 ainda deve receber o nome civil da responsável e eventuais nomes de integrantes, pois esses dados não foram fornecidos no repositório nem nesta conversa. Nenhum participante, gravação de webcam, EEG, consentimento ou dado identificável foi incluído.

A contribuição autoral de animação declarada nesta branch é a modificação da expressão do Shibbi durante Descanso. Ela deve ser demonstrada na apresentação comparando a expressão de repouso observada no Play Mode com a animação base, deixando claro que a autoria é da alteração expressiva, não do personagem, rig ou conjunto completo de animações.
