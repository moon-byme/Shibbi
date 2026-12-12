# Trilha 2 — checklist de validação e entrega

Documento operacional da `release/trilha-2`. Ele não altera nem valida o projeto da `main`.

Legenda: `[x]` verificado com evidência registrada; `[~]` implementação presente, mas cenário completo ainda não executado; `[ ]` depende de informação externa ou teste manual ainda pendente.

## Baseline

- Branch: `release/trilha-2`
- Unity: `6000.6.3f1`
- Cena: `Assets/Scenes/SampleScene.unity`
- Plataforma: Windows Standalone 64-bit
- Meta: 20 patinhas; três atividades obrigatórias
- Derrota: três solicitações automáticas expiradas, cada uma com 60 segundos
- Evidência de código versionado: `AffectionActivity.cs`, `AffectionReactionPose.cs` e `HandCursorVisual.cs` estão rastreados pelo Git.

## Play Mode e fluxo principal

- [x] HUD com apenas Descanso, Carinho e Dar patinha; Bola e Música fora do fluxo.
- [x] Clique no ícone inicia diretamente a atividade manual, sem balão.
- [x] Confirmação por permanência de 4 segundos no alvo amplo.
- [x] Primeira conclusão concede 6 patinhas; repetição concede 1.
- [x] Recibo impede duplicação de recompensa.
- [x] Cancelamento, pausa e rearme estão implementados no fluxo comum.
- [x] Primeira solicitação automática de Descanso inicia o contador de 60 segundos.
- [x] Solicitações automáticas de Dar patinha e Carinho iniciam o mesmo contador.
- [x] Expiração mostra `REQUEST MISSED` e não remove patinhas.
- [x] Terceira expiração mostra `SESSION ENDED / 3 REQUESTS MISSED — PRESS R`.
- [x] `R` agora chama o reinício completo em qualquer estado, não apenas depois da derrota.
- [~] Play Mode reaberto em 12/12/2026: cena inicial, balão automático de Descanso e oito `Z` foram observados; o teste do usuário revelou que o Carinho automático não era oferecido depois da pata manual, correção aplicada nesta revisão.
- [~] Executar Play Mode completo: três conclusões, repetição, 20 pontos, pontos adicionais, vitória, pausa/cancelamento e reinício.
- [~] Aguardar 60 segundos reais, repetir até três expirações e confirmar a tela final visualmente.
- [~] Confirmar o fluxo completo em outra máquina Windows.

## Áudio

- [x] O MP3 `Assets/Resources/Trilha2/ActivitySuccess.mp3` toca junto da chegada das patinhas após uma atividade; a conclusão do nível usa `Assets/Resources/Trilha2/Victory.mp3`.
- [x] Clique no ícone, aparição do balão, preenchimento do halo, recompensa intermediária, expiração e encerramento permanecem silenciosos para evitar sobrecarga auditiva.
- [~] A audição dos dois cues ainda precisa ser confirmada no ambiente com o volume do sistema habilitado.

## Build e apresentação

- [x] Scripts recompilados pelo Unity após a correção; a build Windows foi regenerada com sucesso. O ambiente de build registrou apenas mensagens de licenciamento do Unity, sem erros de compilação do projeto.
- [x] Os caracteres Unicode não suportados do overlay de vitória foram substituídos por partículas ASCII, evitando os avisos de fonte observados após a conquista.
- [x] Arte autoral do protótipo arquivada: [Piso com Fundo no Chão](Images/Trilha2/Piso-com-Fundo-no-Chao.png).
- [x] Créditos e classificação de autoria registrados em [Trilha2Credits.md](Trilha2Credits.md).
- [x] Gerar build Windows em `Artifacts/Trilha2Final/ShibbiTrilha2.exe`; proveniência `Artifacts/Trilha2Final/ShibbiTrilha2.provenance.json`; Unity reportou `editorErrors: []`.
- [~] A nova build foi iniciada fora do Editor; o log confirma inicialização do Unity, mas o fluxo visual completo ainda precisa ser repetido após esta correção.
- [ ] Compactar o diretório do build e anexar o arquivo à ficha oficial.
- [ ] Substituir a identificação `camar` pelo nome civil e confirmar eventuais integrantes.
- [ ] Inserir o link real do repositório privado e, se houver, do quadro de tarefas.
- [ ] Demonstrar em 6–10 minutos: mecânica, objetivo, vitória, encerramento, arte, áudio e processo.

## Limites declarados

Esta entrega é um jogo acadêmico geral de interação; não é terapia validada, dispositivo médico ou estudo com crianças. Não há alegação de benefício clínico. Assets preexistentes e dependências de terceiros não são apresentados como autoria da responsável.

## Resultado desta revisão

- Data da revisão: 12/12/2026
- Commit-base da implementação: `53bbf6a`; build gerada após esse commit pelo Unity `6000.6.3f1`.
- Responsável pelo registro: Codex, a partir da solicitação da responsável pela branch
- Status: `Ready with limitations` para revisão acadêmica; ainda falta repetir o fluxo completo de 60 segundos/derrota, confirmar a audição dos cues e preencher os dados externos da ficha.
