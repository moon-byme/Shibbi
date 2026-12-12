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
- [x] `R` reinicia saldo, atividades pendentes, contadores e estado visual.
- [~] Play Mode reaberto em 12/12/2026: cena inicial, balão automático de Descanso e oito `Z` foram observados; o clique manual em Carinho revelou uma regressão de balão, corrigida no commit seguinte.
- [~] Executar Play Mode completo: três conclusões, repetição, 20 pontos, pontos adicionais, vitória, pausa/cancelamento e reinício.
- [~] Aguardar 60 segundos reais, repetir até três expirações e confirmar a tela final visualmente.
- [~] Confirmar o fluxo completo em outra máquina Windows.

## Áudio

- [x] Feedback procedural para conclusão, recompensa, vitória e encerramento.
- [x] Feedback procedural para clique no ícone, aparição do balão, expiração e confirmação do alvo.
- [~] Os oito cues estão ligados aos eventos corretos; a captura de áudio loopback não esteve disponível nesta sessão, portanto a audição no ambiente ainda não foi certificada.

## Build e apresentação

- [x] Scripts e cena recompilados pelo Unity após a correção; durante a sessão visual, o Console mostrou 0 erros e 0 avisos.
- [x] Arte autoral do protótipo arquivada: [Piso com Fundo no Chão](Images/Trilha2/Piso-com-Fundo-no-Chao.png).
- [x] Créditos e classificação de autoria registrados em [Trilha2Credits.md](Trilha2Credits.md).
- [ ] Gerar e executar build Windows em `Artifacts/Trilha2Build/ShibbiTrilha2.exe` (bloqueado enquanto o Editor PID 7940 estiver aberto).
- [ ] Compactar o diretório do build e anexar o arquivo à ficha oficial.
- [ ] Substituir a identificação `camar` pelo nome civil e confirmar eventuais integrantes.
- [ ] Inserir o link real do repositório privado e, se houver, do quadro de tarefas.
- [ ] Demonstrar em 6–10 minutos: mecânica, objetivo, vitória, encerramento, arte, áudio e processo.

## Limites declarados

Esta entrega é um jogo acadêmico geral de interação; não é terapia validada, dispositivo médico ou estudo com crianças. Não há alegação de benefício clínico. Assets preexistentes e dependências de terceiros não são apresentados como autoria da responsável.

## Resultado desta revisão

- Data da revisão: 12/12/2026
- Commit-base: `e3dde52` antes da correção de áudio e documentação
- Responsável pelo registro: Codex, a partir da solicitação da responsável pela branch
- Status: `Blocked for final handoff` até concluir o teste manual de 60 segundos, a execução do build, a captura/audição dos cues e o preenchimento dos dados externos da ficha; a implementação está pronta para essa validação.
