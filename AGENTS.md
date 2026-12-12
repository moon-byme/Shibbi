# AGENTS.md — Pediatric BCI Interface / Petble

## Escopo separado da residência IF — Trilha 2

Esta branch (`release/trilha-2`) é um projeto acadêmico independente da residência do IF, solicitado pelo professor Samuel. Ela reutiliza partes do Petble/Shibbi para reduzir esforço de implementação, mas não precisa preservar todas as decisões de game design, restrições clínicas ou requisitos do artigo.

- `main` permanece exclusivamente destinada ao projeto original relacionado ao artigo.
- Alterações específicas da residência devem permanecer em `release/trilha-2` e não devem ser integradas à `main`.
- Documentação, arte autoral, protótipos e critérios de avaliação desta residência devem ser identificados como Trilha 2.
- Antes de reutilizar ou alterar funcionalidades, confirmar se o requisito pertence ao artigo ou à residência; em caso de conflito, manter o escopo separado.
- Esta branch pode aproveitar código, cenas e assets existentes, mas qualquer comportamento novo para a avaliação da residência deve ser documentado aqui e não tratado como requisito validado do artigo.

### Escopo visual e público da Trilha 2

Na `release/trilha-2`, Shibbi é apresentado como um jogo geral de interação e acessibilidade para a avaliação acadêmica. A branch não implementa uma sessão clínica, não é direcionada exclusivamente a crianças e não deve fazer alegações de terapia, reabilitação ou benefício clínico. O contexto pediátrico, a população-alvo e as hipóteses de pesquisa abaixo pertencem ao projeto original da `main`; eles não são critérios de aceitação desta entrega da residência.

Para a entrega da residência, os critérios observáveis são: três atividades jogáveis, clique nos ícones, confirmação por permanência, feedback visual/sonoro, progressão, vitória, encerramento por solicitações automáticas ignoradas e documentação de autoria. Qualquer alteração que retorne ao escopo clínico deve ser feita somente na `main`, mediante decisão própria do projeto original.

## Research purpose
Research title: **Interface Cérebro-Máquina para Neuro-Habilitação de Membros Superiores em Crianças com Paralisia Cerebral**.

Petble is a playful 3D research interface, not a conventional pet simulator. The project proposes natural, accessible and eventually coadaptive brain-computer interaction (BCI/ICC) for upper-limb neuro-habilitation. A child-friendly virtual agent presents visual/auditory stimuli, computer vision measures motor interactions, and future EEG integration supports investigation of individualized sensorimotor cortical patterns. Reducing continuous verbal prompting does not remove human supervision. Neuroplasticity, clinical efficacy and semi-supervised/coadaptive learning are research goals, not established outcomes.

Use Brazilian Portuguese for user-facing communication and research documentation; English for code, identifiers, filenames and commits. O escopo funcional vigente está na seção Escopo do MVP — revisão de 07/12/2026.

## Provisional target population
- Children aged 2–5 years with unilateral spastic cerebral palsy (hemiparesis), levels II–III of Mini-MACS/MACS according to age and clinician assessment.
- GMFCS and communication characteristics may be recorded for characterization. MACS measures habitual manual ability, not global severity or isolated arm range.
- Accommodate verbal/nonverbal communication, different cognitive and motor abilities, and independent limb calibration. Do not assume bilateral symmetry or fine finger dexterity.
- This is a working design scope, subject to supervisor, clinical and ethics review; formal eligibility and intervention parameters remain open.

## Shibi and gameplay
Shibi, a friendly Shiba Inu, is the proactive virtual agent. Shibi expresses a simulated need or playful intention and can initiate a task within a supervised session plan. The child may also choose the next available activity through dwell on the activity icons, without clicking. Neither initiative interrupts an ongoing activity. The child responds through accessible upper-limb interaction, may choose among objects or rewards, and can request help, repetition, pause, refuse or stop. Never use simulated suffering, hunger penalties, blame or pressure to continue.

### Need presentation — approved design direction
A large pictorial thought bubble above Shibi is the primary communication mechanism, inspired by virtual pet games for preschool children. Shibi initiates the activity by showing a recognizable picture of the current need (e.g. paw, play/ball, affection, rest, music). The child identifies the pictured need and responds by selecting or interacting with the corresponding accessible object in the environment. Use clear, consistent illustrations matching the actual objects where possible; do not require reading, speech or color recognition alone. The bubble serves as a cue, not the primary selection target. Natural dog behavior (e.g. looking toward a toy, wagging its tail, play bow if available) and brief Portuguese narration may reinforce the cue, depending on the child's needs. Inspect actual animation clips first. Avoid rapid flashing. Begin with one need and one accessible object; introduce alternatives gradually and provide graded visual/audio guidance as needed. Exact timing, artwork, animation clips and cue sequence remain to be implemented and validated. Preserve the child's ability to request help, repeat, pause or stop.

### Escopo do MVP — revisão de 07/12/2026

O primeiro nível desta branch deve conter três atividades obrigatórias: dar patinha, carinho e descanso. Bola e música estão fora do escopo da residência nesta versão. A amiga humana fica para expansão futura. Alimentação, banho, água e outras atividades de cuidado permanecem no backlog, não são requisitos deste MVP.

| Atividade | Fluxo previsto | Reutilização / limite atual |
|---|---|---|
| Dar patinha (GivePaw) | Shibi apresenta o pictograma de cachorro oferecendo a pata à mão humana; halo próximo à pata dianteira; a criança aproxima a mão virtual e confirma por permanência; só então Shibi levanta a pata, cumprimenta e retorna a Idle. | Animator já possui GivePawEnter/Hold/Exit; validar sincronização com a janela de seleção; não exigir contato físico preciso. |
| Carinho (Affection) | Pictograma de carinho; região ampla indicada junto à cabeça; cursor em forma de patinha; interação acessível de aproximação/permanência ou movimento simples, configurável. | Reaproveitar TailWag como feedback; não exigir gesto de dedos ou trajetória precisa. |
| Descanso (Rest) | Shibi solicita repouso; criança confirma por alvo acessível; Shibi deita e depois retorna a Idle por tempo configurável ou nova interação. Pausa real continua disponível e não depende de completar a atividade. | RestMode 1/2 e transições já documentados; não presumir sono clínico nem penalizar interrupção. |

### Core loop

1. Iniciar sessão supervisionada com rastreamento ativo quando disponível; durante o desenvolvimento, utilizar mouse/debug pelo mesmo contrato de entrada.
2. Shibi apresenta uma solicitação no balão pictográfico quando inicia uma atividade automaticamente. Na solicitação manual da residência, a criança clica diretamente em um dos ícones; o clique inicia a atividade e não exibe balão. Uma solicitação pendente pode ser substituída com segurança; uma atividade em execução não pode ser interrompida por outra.
3. Destacar o alvo acessível da atividade. O cursor principal é uma patinha virtual; durante Dar patinha, usar temporariamente a mão humana de palma aberta, com manga curta e desvanecimento suave do punho. Ocultar a seta nativa enquanto o cursor personalizado estiver ativo e restaurá-la ao perder foco ou sair. Usar guias contextuais apenas quando úteis.
4. Receber tentativa motora, validar entrada e progressão. Na `release/trilha-2`, usar clique nos ícones para solicitar e manter a confirmação por permanência de 4 s no halo/alvo. Exibir progresso, reiniciar ao sair ou perder entrada válida, exigir rearme e evitar ativações duplicadas.
5. Oferecer assistência graduada e possibilidade de repetir, recusar, pausar ou parar. Distinguir ausência de resposta e perda de rastreamento.
6. Confirmar uma única conclusão, oferecer feedback positivo, registrar o resultado e creditar patinhas conforme as regras do MVP.
7. Mostrar patinhas indo ao indicador como feedback visual. Registrar sucesso motor e recompensa no momento adequado à atividade (repouso acomodado ou GivePaw.Hold, por exemplo), separadamente de activity_ended. O intervalo automático mínimo de 7 s inicia somente após retorno estável a Idle, sem transição; pausa congela a contagem. A criança pode solicitar manualmente por dwell no ícone durante esse intervalo se Shibi estiver disponível; nova atividade não pode interromper outra em execução. Após o encerramento da nova atividade, reiniciar o intervalo automático.

### Motivation and progression — MVP

- Primeira conclusão de cada uma das três atividades: +6 patinhas; cada repetição concluída da mesma atividade: +1 patinha. Com três atividades, a meta de 20 é alcançada após as primeiras conclusões e pode ser completada com repetições conforme a ordem das ações.
- Ao alcançar pelo menos 20 patinhas e concluir as três atividades obrigatórias ao menos uma vez, desbloquear um acessório de Shibi e o nível 1. Repetições isoladas não liberam o nível. Desbloqueio único e registro por atividade; definir aparência do acessório e persistência entre sessões em etapa própria. Não cobrar por necessidades básicas.
- Ao atingir 20 patinhas, a barra fica totalmente preenchida em verde suave e o contador numérico deixa de ser exibido. Patinhas adicionais continuam sendo creditadas internamente e animadas até o indicador; a barra não excede 100%. A meta visual de pontos concluída não equivale à conclusão do nível: manter nível 0 e exclamações das atividades pendentes até que as três obrigatórias sejam concluídas. Não limitar o saldo interno a 20 nem suprimir recompensas válidas.
- A sessão da residência não possui cronômetro global. Cada solicitação automática exibida no balão possui prazo configurável de 60 segundos; ao expirar, o pedido é recolhido sem remover patinhas. Após três solicitações automáticas ignoradas, exibir `SESSION ENDED / 3 REQUESTS MISSED — PRESS R` e permitir reinício com `R`. Cancelar ou sair do halo não conta como solicitação ignorada.
- Separar pontos recreativos de métricas científicas. Não deduzir pontos, impor competição, usar penalidades de velocidade ou pressão. Valorizar tentativas com feedback amigável, sem alterar a regra de pontuação definida.
- Prevenir duplicação por callbacks, permanência contínua, pausa/resume e eventos repetidos. Uma confirmação válida por tentativa; testar primeira conclusão, repetição e limiar 20.

### Ordem de implementação recomendada

Primeiro incrementar a interação comum com mouse/debug e dwell; usar Descanso como prova técnica mais simples (alvo único e RestMode existente). Dar patinha é a primeira atividade motora recomendada após a base, usando GivePaw e um alvo amplo, antes de Carinho. A ordem de implementação é uma recomendação técnica, não uma restrição da sessão infantil. Reutilizar a comunicação existente e não introduzir sistemas de interação independentes.

### Expansões posteriores

Alimentação com contagem, busca com conceitos espaciais, cuidados diários, reconhecimento de emoções, comunicação inspirada em CAA e cooperação com cuidador/amiga humana são possibilidades posteriores; não compõem o primeiro nível. Não alegar benefícios clínicos ou sociais sem validação.

### Independent adaptations
- Motor: individual comfortable workspace, gain/sensitivity, target size, distance, position, smoothing, dwell and response window.
- Educational: number of alternatives, concept complexity, memory and sequencing.
- Communication: pictograms, brief instructions, repetition, demonstrations and visual/audio cues.
Start with transparent configurable rules and approved bounds before ML. Example assistance: request → static highlight → directional cue → demonstration → easier target. Log configuration and changes with reason/time; allow supervisor override. Preserve comparable experimental conditions when required. Do not automatically change all dimensions at once or infer cognitive deficits from unsuccessful movement.

Music should be gentle, optional and independently adjustable from narration/effects. Log stimulus onsets and control auditory/visual conditions for EEG. Always support pause/stop.

## Current repository and proposed distributed architecture

Estado verificado na main em 07/12/2026 (commit 11871a5): o repositório privado moon-byme/Petble contém o projeto Unity (Assets, Packages, ProjectSettings), SampleScene, o quarto e Shibi. A documentação registra clipes e Animator preparados e validados, incluindo Idle, RestSide, RestBelly, GivePaw, Roll, LookAround e TailWag. Descanso e Dar patinha estão integrados à main pelas PRs #1 e #2; as alterações restantes da interface da PR #3 foram integradas à main pela PR #5, com PetHud.cs confirmado. A integração não equivale à validação de novos requisitos em Play Mode. A bola possui protótipo anterior, desativado no fluxo atual. Carinho e Música continuam pendentes. As novas regras de dwell e recompensa deste documento são requisitos, não implementação validada. Consultar [ShibiAnimations](Docs/ShibiAnimations.md), [ShibiCommunication](Docs/ShibiCommunication.md) e respectivos relatórios de validação. Não confundir documentação de etapas anteriores com o escopo vigente.

O protótipo Python de visão computacional é separado e não está presente na árvore main consultada. Preservar seu MediaPipe Pose Landmarker/OpenCV, rastreamento de ombros, cotovelos e punhos, calibração, trajetórias e métricas. Verificar a localização e o estado do código antes de integração; não presumir execução ou integração existentes.

### Responsabilidades dos componentes (arquitetura alvo)

| Componente | Responsabilidade |
|---|---|
| Python / Tracking | Webcam, inferência de pose, calibração por braço, coordenadas, qualidade/validade, trajetórias e medidas motoras. |
| TrackingBridge | Transporte local versionado entre processos Python e Unity; contrato de mensagem, timestamp, validade, rejeição de amostras antigas, desconexão/reconexão. Protocolo concreto ainda a decidir e testar. |
| Unity / Input + Interaction | Adaptadores mouse/debug e tracking; cursor-patinha, alvo, dwell e cancelamento; interface de entrada comum para todas as atividades. |
| Unity / Pet + Activities | Máquina de estados de sessão/atividade, balão, Animator, regras de conclusão, assistência, feedback, recompensas, pausa/stop. |
| Telemetry | IDs de sessão/tentativa, marcadores de eventos, configuração e sincronização de relógios; persistência e análise de dados anonimizados. |
| EEG (futuro) | Aquisição e processamento separados, sincronizados com estímulos e eventos comportamentais; ainda não implementado. |

Fluxo planejado: webcam → Python → TrackingBridge → adaptador Unity → cursor e atividade → feedback/telemetria. O adaptador mouse permite validar a lógica sem webcam. Não tratar o protótipo mouse/webcam como ICM baseada em EEG já concluída.

Preservar lateralidade anatômica, processar quadros não espelhados e espelhar somente apresentação/interação quando apropriado. Calibrar cada braço em espaço confortável individual, suavizar coordenadas, tratar baixa confiança, oclusão e perda de conexão sem completar automaticamente uma tarefa ou atribuir fracasso. Não exigir simetria ou gestos finos. Rastreamento ativo durante a sessão prevista, exceto pausa/stop e condições de privacidade/segurança; não gravar vídeo por padrão. Separar coordenadas brutas de cursor ajustado. O protocolo deve documentar versão, timestamp, braço, origem/intervalo de coordenadas e qualidade; persistência e transporte ainda não foram escolhidos.

Não misturar o protótipo Python e o projeto Unity no Git sem decidir o layout. Preservar LFS, .meta/GUIDs, modelos e configurações; excluir Library, Temp, Logs, Obj, builds e dados sensíveis.

## Research data and safeguards
Candidate records: anonymized session/trial identifiers, arm, calibration/configuration, tracking quality, raw/mapped coordinates, target, instruction/stimulus onsets, movement onset/offset, response time, movement duration, trajectory length, amplitude, velocity, movement regularity, dwell, success, assistance, pauses and adaptations. Document units, coordinate frames and thresholds. Distinguish refusal, timeout, tracking loss, assisted and unassisted completion. Missing is not zero. Cursor speed is not physical arm velocity. Trunk compensation is exploratory and requires suitable tracking/validation.

Webcam estimates require validation before clinical interpretation. Never classify MACS/Mini-MACS/GMFCS automatically, diagnose or infer comprehension, fatigue or neural reorganization from isolated measurements. Keep game score independent from research outcomes.

Future EEG: explore mu/beta ERD/ERS relative to a defined baseline, synchronize behavioral/stimulus events and document artifacts/confounds. Typically developing children's cortical patterns are a research reference, not a normalization target. Semi-supervised/coadaptive modeling is a later exploratory stage with validation and researcher oversight.

Research prototype only; no validated therapy or medical device claims. Obtain ethics approval, guardian consent, age-appropriate assent where applicable, and qualified clinical supervision before involving children. Respect withdrawal, comfort and data minimization. Regardless of repository visibility, never commit identifiable participant information, webcam recordings, EEG recordings, consent documents or secrets. Use synthetic test data and review data handling before real collection.

## Incremental plan

1. Base Unity, Animator, balões, entrada comum, Descanso e Dar patinha já desenvolvidos; verificar integração e regressões.
2. Consolidar o HUD final, clique nos ícones, confirmação por permanência de 4 s no alvo, halo de Dar patinha e exceção manual ao intervalo automático.
3. Consolidar Carinho com a mesma infraestrutura até completar as três atividades; Bola e Música permanecem fora do escopo desta branch.
4. Atualizar progressão para +6/+1, meta de 20, desbloqueio condicionado a todas as obrigatórias, e validar eventos e recompensas sem duplicação.
5. Implementar configurações motoras, educativas e comunicativas independentes e assistência por regras com supervisão.
6. Integrar Python via contrato local versionado; validar coordenadas, lateralidade, validade, latência, desconexão e equivalência da entrada.
7. Consolidar telemetria, testes e análise de sessão; revisar protocolos de pesquisa, segurança e privacidade.
8. Expandir atividades, personalização e EEG/coadaptação somente após pré-requisitos e aprovação.

Critérios mínimos de aceitação do primeiro incremento: alvo acessível, progresso visual, confirmação única, cancelamento ao sair, sem pontos duplicados, controle de pausa/stop e retorno seguro do Animator. Validar Play Mode e Console; testar seleção inválida, repetição, cancelamento e perda de entrada quando aplicável. Não relatar testes ou funcionalidade como concluídos antes de verificação.

## Agent workflow
- Inspect current branch and existing code before edits. Use Unity and Unity Essentials plugins if available; verify their capabilities rather than assuming direct editor access.
- Make small reviewable changes; preserve working tracking, calibration, materials, geometry, rig, animations and transforms unless changes are explicitly requested and justified.
- Preserve Unity .meta files and GUIDs; use supported editor workflows for scenes/prefabs.
- Use English identifiers, modular code, explicit states, configurable parameters, documented contracts. Avoid unnecessary dependencies, additional motion sensors, mandatory fine-hand gestures and large refactors.
- Test normal path, tracking loss, wrong target, repeat selection, no response, assisted completion, pause/reset/stop, missing asset and input substitution. Report actual tests and anything not run.
- Report changed files, assumptions, limitations and next steps. Do not claim proposed or untested functionality is implemented. Ask before changing clinical scope or collecting real participant data.

## Diretrizes vigentes de interface e atividades (07/12/2026)

- HUD compacto: três ícones no canto inferior esquerdo, nível e patinhas na posição superior original, sem retrato, nome vertical ou painel grande. Manter os pictogramas e acabamento aprovados, sem contornos extras ou marcas de confirmação. Exclamação identifica atividade ainda não concluída e desaparece após a primeira conclusão.
- Na `release/trilha-2`, os ícones são acionados por clique. O halo e a confirmação da atividade continuam usando a infraestrutura de permanência existente; teclas/Inspector podem existir exclusivamente para testes do operador.
- Solicitação por ícone inicia convite e halo, não concede recompensa. Diferenciar origem automática e iniciativa da criança nos registros. Apenas uma atividade em execução por vez.
- Descanso: preservar tapete, RestSide, entrada suavizada, mandíbula relaxada, oito Z, despertar natural e retorno a Idle.
- Dar patinha: preservar pictograma original de cumprimento e mão humana contextual. A usuária observa implosão no jogo local; confirmar versão publicada. Manter contração suave, perceptível, sem desaparecer nem piscar. Aproximar o halo da pata dianteira (baixar a posição atual); alinhar efeito e alvo acessível, sem reduzir a área real durante a contração. Validar enquadramento, contato e alcance em Play Mode.
- Progressão: +6 na primeira conclusão e +1 em repetição, recibo único; três atividades obrigatórias e saldo mínimo 20 liberam o nível 1. Mostrar seis patinhas na primeira conclusão e uma na repetição, preservando estilo, distribuição e trajetória até o indicador.
- Recompensa pode ocorrer durante a atividade no momento visual adequado; activity_ended é separado e inicia o intervalo automático somente ao retornar a Idle estável. Solicitações pela criança podem ocorrer durante esse intervalo se o cachorro estiver disponível.
- Não confundir requisito vigente com implementação atual. Consultar [escopo e critérios de aceitação](Docs/Scope.md); documentos de implementação e relatórios históricos registram versões anteriores.
- Não alterar cenário, câmera, modelos ou animações aprovadas sem autorização. Commit e PR para revisão; não realizar merge automático.
