# AGENTS.md — Shibbi / Pediatric BCI Interface

## Research purpose
Research title: **Interface Cérebro-Máquina para Neuro-Habilitação de Membros Superiores em Crianças com Paralisia Cerebral**.

Shibbi (formerly Petble) is a playful 3D research interface, not a conventional pet simulator. The project proposes natural, accessible and eventually coadaptive brain-computer interaction (BCI/ICC) for upper-limb neuro-habilitation. A child-friendly virtual agent presents visual/auditory stimuli, computer vision measures motor interactions, and future EEG integration supports investigation of individualized sensorimotor cortical patterns. Reducing continuous verbal prompting does not remove human supervision. Neuroplasticity, clinical efficacy and semi-supervised/coadaptive learning are research goals, not established outcomes.

Use Brazilian Portuguese for user-facing communication and research documentation; English for code, identifiers, filenames and commits. Shibbi é o nome atual do projeto; preservar os identificadores técnicos existentes salvo alteração explicitamente solicitada. O escopo funcional vigente está na seção Escopo do MVP e em [Docs/Scope.md](Docs/Scope.md), alinhados nesta revisão documental de 12/12/2026.

## Provisional target population
- Children aged 2–5 years with unilateral spastic cerebral palsy (hemiparesis), levels II–III of Mini-MACS/MACS according to age and clinician assessment.
- GMFCS and communication characteristics may be recorded for characterization. MACS measures habitual manual ability, not global severity or isolated arm range.
- Accommodate verbal/nonverbal communication, different cognitive and motor abilities, and independent limb calibration. Do not assume bilateral symmetry or fine finger dexterity.
- This is a working design scope, subject to supervisor, clinical and ethics review; formal eligibility and intervention parameters remain open.

## Shibi and gameplay
Shibi, a friendly Shiba Inu, is the proactive virtual agent. Shibi expresses a simulated need or playful intention and can initiate a task within a supervised session plan. The child may also choose the next available activity through dwell on the activity icons, without clicking. Neither initiative interrupts an ongoing activity. The child responds through accessible upper-limb interaction, may choose among objects or rewards, and can request help, repetition, pause, refuse or stop. Never use simulated suffering, hunger penalties, blame or pressure to continue.

### Need presentation — approved design direction
A large pictorial thought bubble above Shibi is the primary communication mechanism, inspired by virtual pet games for preschool children. Shibi initiates the activity by showing a recognizable picture of the current need (e.g. paw, play/ball, affection, rest, music). The child identifies the pictured need and responds by selecting or interacting with the corresponding accessible object in the environment. Use clear, consistent illustrations matching the actual objects where possible; do not require reading, speech or color recognition alone. The bubble serves as a cue, not the primary selection target. Natural dog behavior (e.g. looking toward a toy, wagging its tail, play bow if available) and brief Portuguese narration may reinforce the cue, depending on the child's needs. Inspect actual animation clips first. Avoid rapid flashing. Begin with one need and one accessible object; introduce alternatives gradually and provide graded visual/audio guidance as needed. Implementation status and validation evidence are recorded below and in the activity guides; planned cues must not be presented as implemented. Preserve the child's ability to request help, repeat, pause or stop.

### Escopo do MVP — revisão documental de 12/12/2026

O primeiro nível deve conter cinco atividades obrigatórias: dar patinha, bola, carinho, descanso e música. A amiga humana fica para expansão futura. Alimentação, banho, água e outras atividades de cuidado permanecem no backlog, não são requisitos deste MVP.

As cinco atividades compartilham entrada, seleção por permanência, comunicação pictográfica, controle da sessão e progressão. A tabela descreve a interação e os recursos específicos de cada atividade; as regras de encerramento estão no contrato comum abaixo. O estado de implementação é informado separadamente, na seção de estado do repositório.

| Atividade | Interação específica | Recursos reutilizados e limites |
|---|---|---|
| Dar patinha (GivePaw) | Pictograma de cumprimento; halo próximo à pata dianteira; aproximação e confirmação por permanência antes de Shibi levantar a pata e cumprimentar. | Reutilizar os clipes GivePawEnter/Hold/Exit e a mão humana contextual. Preservar a sincronização entre confirmação e cumprimento, sem exigir contato físico preciso. |
| Bola (Fetch) | Pictograma da bola; seleção do objeto destacado por permanência e resposta positiva. Cor, tamanho e posição podem ser introduzidos depois. | Preservar o prefab, a aparência e o protótipo de seleção existentes; reintegrá-los ao fluxo comum. Caminhada, corrida e busca não estão implementadas; não criar nova mecânica de lançamento ou busca nesta integração. |
| Carinho (Affection) | Pictograma de carinho; região ampla junto à cabeça; aproximação e permanência, com mão contextual de palma para baixo e movimento vertical automático após confirmar. | Reutilizar a mão compartilhada e o clipe próprio Response.anim, derivado dos recursos existentes de cabeça, orelhas, pálpebras e cauda. Preservar os clipes originais; não exigir gesto de dedos nem trajetória de carinho da criança. |
| Descanso (Rest) | Pictograma de repouso; confirmação no alvo do tapete; acomodação, repouso por tempo configurável ou nova interação e despertar natural. | Reutilizar RestMode 1/2 e os clipes de repouso preparados. Preservar a apresentação lateral aprovada: entrada suavizada, mandíbula relaxada e oito Z. Repouso lúdico não representa sono clínico. |
| Música (Music) | Pictograma musical; seleção de alvos grandes, como notas, produzindo som suave. Padrões e sequências são opcionais para etapas posteriores. | Reutilizar a infraestrutura comum de alvos, permanência, comunicação e recompensas. Os alvos e a resposta sonora ainda precisam ser implementados; prever volume independente e silenciamento, sem exigir ritmo. |

### Contrato comum de encerramento e disponibilidade

- Toda atividade deve encerrar sua interação e sua reação, restaurar os estados temporários que controla e deixar Shibi em Idle estável, sem transição corporal pendente, antes de liberar outra atividade. O retorno seguro a Idle é uma regra das cinco atividades.
- Idle corporal, isoladamente, não indica disponibilidade: Carinho já mantém a camada corporal em Idle durante sua reação; Música e outras atividades também podem permanecer nessa pose enquanto ainda estão ativas. Verificar o ciclo de atividade e o convite pendente além do Animator.
- Separar confirmação, sucesso/recompensa e encerramento efetivo. Creditar patinhas no momento satisfatório da resposta não libera o menu nem inicia o intervalo automático; este começa após activity_ended e o retorno estável a Idle.
- Pausa, retomada, cancelamento, stop e perda de entrada seguem o mesmo contrato de sessão. Restaurar com segurança as animações, expressões, cursores e alvos temporários de cada atividade. Pausa real continua disponível independentemente de concluir Descanso ou qualquer outra atividade.

### Core loop

1. Iniciar sessão supervisionada com rastreamento ativo quando disponível; durante o desenvolvimento, utilizar mouse/debug pelo mesmo contrato de entrada.
2. Shibi apresenta uma solicitação no balão pictográfico, ou a criança solicita uma atividade disponível permanecendo sobre seu ícone por 1,75 s. O balão é uma pista, não o alvo. Enquanto houver solicitação no balão, os ícones não iniciam nem substituem atividades. Pausa e cancelamento continuam disponíveis; uma atividade em execução não pode ser interrompida por outra.
3. Destacar o alvo acessível da atividade. O cursor principal é uma patinha virtual; durante Carinho, usar uma variação da mão de Dar patinha com palma para baixo e manga à direita. Após confirmar, o movimento suave de carinho é automático, sem exigir gesto adicional da criança. Durante Dar patinha, usar temporariamente a mão humana de palma aberta, com manga curta e desvanecimento suave do punho. Ocultar a seta nativa enquanto o cursor personalizado estiver ativo e restaurá-la ao perder foco ou sair. Usar guias contextuais apenas quando úteis.
4. Receber tentativa motora, validar entrada e progressão. Usar seleção por permanência (dwell) configurável: 1,75 s no ícone para solicitar e 2 s no halo/alvo para confirmar, como valores iniciais de desenvolvimento sujeitos a validação. Exibir progresso, reiniciar ao sair ou perder entrada válida, exigir rearme e evitar ativações duplicadas; não exigir clique, arrastar ou destreza fina.
5. Oferecer assistência graduada e possibilidade de repetir, recusar, pausar ou parar. Distinguir ausência de resposta e perda de rastreamento.
6. Confirmar uma única conclusão, oferecer feedback positivo, registrar o resultado e creditar patinhas conforme as regras do MVP.
7. Mostrar patinhas indo ao indicador como feedback visual. Registrar sucesso motor e recompensa no momento adequado à atividade (repouso acomodado ou GivePaw.Hold, por exemplo), separadamente de activity_ended. O intervalo automático mínimo de 7 s inicia somente após retorno estável a Idle, sem transição; pausa congela a contagem. A criança pode solicitar manualmente por dwell no ícone durante esse intervalo se Shibi estiver disponível; nova atividade não pode interromper outra em execução. Após o encerramento da nova atividade, reiniciar o intervalo automático.

### Motivation and progression — MVP

- Primeira conclusão de cada uma das cinco atividades: +5 patinhas; cada repetição concluída da mesma atividade: +1 patinha. As cinco primeiras conclusões somam 25, sem exigir repetições.
- Ao alcançar pelo menos 25 patinhas e concluir as cinco atividades obrigatórias ao menos uma vez, desbloquear um acessório de Shibi e o nível 1. Repetições isoladas não liberam o nível. Desbloqueio único e registro por atividade; definir aparência do acessório e persistência entre sessões em etapa própria. Não cobrar por necessidades básicas.
- Ao atingir 25 patinhas, a barra fica totalmente preenchida em verde suave e o contador numérico deixa de ser exibido. Patinhas adicionais continuam sendo creditadas internamente e animadas até o indicador; a barra não excede 100%. A meta visual de pontos concluída não equivale à conclusão do nível: manter nível 0 e exclamações das atividades pendentes até que as cinco obrigatórias sejam concluídas. Não limitar o saldo interno a 25 nem suprimir recompensas válidas.
- Separar pontos recreativos de métricas científicas. Não deduzir pontos, impor competição, usar penalidades de velocidade ou pressão. Valorizar tentativas com feedback amigável, sem alterar a regra de pontuação definida.
- Prevenir duplicação por callbacks, permanência contínua, pausa/resume e eventos repetidos. Uma confirmação válida por tentativa; testar primeira conclusão, repetição e limiar 25.

### Ordem dos próximos incrementos

Descanso, Dar patinha e Carinho já constituem a base de interação comum. Preservá-la ao reintegrar Bola e implementar Música, sem introduzir sistemas independentes de entrada, permanência ou progressão. A ordem técnica dos incrementos não restringe a escolha da criança entre atividades disponíveis durante a sessão.

### Expansões posteriores

Alimentação com contagem, busca com conceitos espaciais, cuidados diários, reconhecimento de emoções, comunicação inspirada em CAA e cooperação com cuidador/amiga humana são possibilidades posteriores; não compõem o primeiro nível. Não alegar benefícios clínicos ou sociais sem validação.

### Independent adaptations
- Motor: individual comfortable workspace, gain/sensitivity, target size, distance, position, smoothing, dwell and response window.
- Educational: number of alternatives, concept complexity, memory and sequencing.
- Communication: pictograms, brief instructions, repetition, demonstrations and visual/audio cues.
Start with transparent configurable rules and approved bounds before ML. Example assistance: request → static highlight → directional cue → demonstration → easier target. Log configuration and changes with reason/time; allow supervisor override. Preserve comparable experimental conditions when required. Do not automatically change all dimensions at once or infer cognitive deficits from unsuccessful movement.

Music should be gentle, optional and independently adjustable from narration/effects. Log stimulus onsets and control auditory/visual conditions for EEG. Always support pause/stop.

## Current repository and proposed distributed architecture

Estado conferido em 12/12/2026 sobre a main abaca7f, que integrou a PR #7: o repositório público [moon-byme/Shibbi](https://github.com/moon-byme/Shibbi) contém o projeto Unity, a SampleScene com somente o quarto e o agente Shibi. Nomes técnicos, namespaces, arquivos e caminhos legados não devem ser renomeados apenas para acompanhar a mudança de nome do projeto.

O catálogo marca **Descanso, Dar patinha e Carinho como implementados**. Bola está reintegrada em código na mesma máquina de sessão, mas permanece como não implementada no catálogo até a validação Play Mode do fluxo completo; Música permanece sem implementação. O preview não inicia mais sozinho: `BallActivity` é a única dona do convite, permanência, captura, pose, lançamento, recompensa e encerramento. A base comum já contém os tempos de 1,75 s no ícone e 2 s no alvo, bloqueio de ícones durante convites e atividades, intervalo automático após Idle e progressão +5/+1 com saldo crescente após 25. O acessório visual e a persistência entre sessões permanecem para etapa própria.

Esta conferência é documental e estática; não executa nova validação em Play Mode. Implementação, testes técnicos e validação clínica são estados distintos. As evidências existentes e seus limites estão em [ScopeInteraction](Docs/ScopeInteraction.md), [AffectionActivity](Docs/AffectionActivity.md), [ShibiAnimations](Docs/ShibiAnimations.md), [ShibiCommunication](Docs/ShibiCommunication.md) e respectivos relatórios. Consultar esses documentos para histórico de commits, alterações visuais e resultados; não tratar versões históricas como requisitos vigentes.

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

1. Preservar a base implementada: entrada e permanência comuns, HUD, balões, Descanso, Dar patinha, Carinho, retorno seguro e progressão +5/+1. Executar regressões proporcionais a cada alteração.
2. Reintegrar a bola existente e implementar Música pela mesma infraestrutura até completar as cinco atividades obrigatórias. Validar os critérios de cada atividade e o desbloqueio conjunto no fluxo real.
3. Definir e implementar a aparência/equipagem do acessório e a persistência entre sessões em etapa própria; preservar as regras de crédito e desbloqueio já existentes.
4. Implementar configurações motoras, educativas e comunicativas independentes e assistência por regras com supervisão.
5. Integrar Python via contrato local versionado; validar coordenadas, lateralidade, validade, latência, desconexão e equivalência da entrada.
6. Consolidar telemetria, testes e análise de sessão; revisar protocolos de pesquisa, segurança e privacidade.
7. Expandir atividades, personalização e EEG/coadaptação somente após pré-requisitos e aprovação.

Critérios mínimos de aceitação de cada incremento: alvo acessível, progresso visual, confirmação única, cancelamento ao sair, sem pontos duplicados, controle de pausa/stop e encerramento seguro conforme o contrato comum. Validar Play Mode e Console quando houver mudança funcional; testar seleção inválida, repetição, cancelamento e perda de entrada quando aplicável. Não relatar testes ou funcionalidade como concluídos antes de verificação.

## Agent workflow
- Inspect current branch and existing code before edits. Use Unity and Unity Essentials plugins if available; verify their capabilities rather than assuming direct editor access.
- Make small reviewable changes; preserve working tracking, calibration, materials, geometry, rig, animations and transforms unless changes are explicitly requested and justified.
- Preserve Unity .meta files and GUIDs; use supported editor workflows for scenes/prefabs.
- Use English identifiers, modular code, explicit states, configurable parameters, documented contracts. Avoid unnecessary dependencies, additional motion sensors, mandatory fine-hand gestures and large refactors.
- Test normal path, tracking loss, wrong target, repeat selection, no response, assisted completion, pause/reset/stop, missing asset and input substitution. Report actual tests and anything not run.
- Report changed files, assumptions, limitations and next steps. Do not claim proposed or untested functionality is implemented. Ask before changing clinical scope or collecting real participant data.

## Diretrizes vigentes de interface e atividades (revisão documental de 12/12/2026)

- HUD compacto: cinco ícones no canto inferior esquerdo, nível e patinhas na posição superior original, sem retrato, nome vertical ou painel grande. Manter os pictogramas e acabamento aprovados, sem contornos extras ou marcas de confirmação. Exclamação identifica atividade ainda não concluída e desaparece após a primeira conclusão.
- Ícones são alvos de permanência pela mesma fonte de entrada que os demais alvos. Não usar botão do mouse como requisito; teclas/Inspector podem existir exclusivamente para testes do operador.
- Solicitação por ícone inicia convite e halo, não concede recompensa. Diferenciar origem automática e iniciativa da criança nos registros. Apenas uma atividade em execução por vez.
- Descanso: preservar tapete, RestSide, entrada suavizada, mandíbula relaxada, oito Z e despertar natural.
- Dar patinha: preservar pictograma de cumprimento, mão contextual e halo próximo à pata dianteira. Manter contração suave e perceptível, sem desaparecer nem piscar; a área real não deve encolher com o efeito. Validar enquadramento, contato e alcance em Play Mode quando forem alterados.
- Carinho: preservar mão dorsal com dedos voltados para baixo e manga à direita, gesto vertical automático e reação com cabeça, orelhas, olhos e cauda. Configuração e limites de validação em [AffectionActivity](Docs/AffectionActivity.md).
- Bola: permanece obrigatória; preservar prefab, aparência e mecânica existente. Reativar e integrar com o fluxo comum quando apropriado, sem criar nova bola ou novo sistema de busca.
- Progressão: +5 na primeira conclusão e +1 em repetição, recibo único; cinco primeiras conclusões totalizam 25. Nível 1 requer todas as cinco e saldo mínimo 25. Mostrar cinco patinhas na primeira conclusão e uma na repetição, preservando estilo, distribuição e trajetória até o indicador.
- Recompensa pode ocorrer durante a atividade no momento visual adequado; activity_ended é separado e inicia o intervalo automático somente ao retornar a Idle estável. Solicitações pela criança podem ocorrer durante esse intervalo se o cachorro estiver disponível.
- Não confundir requisito vigente com implementação atual. Consultar [escopo e critérios de aceitação](Docs/Scope.md); documentos de implementação e relatórios históricos registram versões anteriores.
- Não alterar cenário, câmera, modelos ou animações aprovadas sem autorização. Commit e PR para revisão; não realizar merge automático.

### Cenário aprovado

Preservar o quarto, a câmera, Shibi, meshes e materiais compartilhados. Os outros cômodos foram retirados apenas da instância da casa na SampleScene; a fonte GLB permanece reutilizável. Configuração e evidências em [BedroomOnlyScene](Docs/BedroomOnlyScene.md).
