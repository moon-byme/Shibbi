# Plano de testes e evidências — Shibbi

## Execução e cobertura por atividade

### Bola com busca em 24/12/2026

Na versão local com BallFetch, o catálogo real habilita Bola. Em Play Mode, executar ValidateBallContact.Run e ValidateBallContact.Interruptions em sessão técnica livre. O primeiro roteiro usa entrada sintética e pontua de verdade. O segundo usa atalhos de captura e lançamento para isolar as interrupções. Esses scripts externos dependem da implementação de busca, ausente da base da PR de testes. O registro anterior de contato direto foi superado.

Passaram 33 verificações no fluxo de repetição (6 → 7), inclusive a postura Play_Bow, o retorno e a ordem dos eventos. Seis interrupções cobriram os quatro destinos e cinco fases sem alterar os sete pontos. O teste sintético TestDwell.ps1 cobre 504 casos comuns e acrescenta 24 casos com objeto transportado quando a interface existe. O teste de primeira recompensa da nova Bola ainda requer sessão zerada.

ValidateFetchLayout.Rest passou em 1920×1080, 1280×720, 800×600 e 720×1280. Em ValidateFetchLayout.Ball, o alvo saía da tela ao mudar para retrato durante o convite. Após a correção na cópia local de desenvolvimento, ainda fora desta PR, o alvo e o halo ficaram visíveis nos quatro tamanhos. Ao retornar a 1920×1080, a bola recuperou a posição inicial. Conferir Artifacts/BallInteraction/layout.json e Layout-720x1280.png. O teste cobre o convite. Lançamento e retorno em retrato exigem validação própria.

### Registro histórico de 23/12/2026

Na cópia local de desenvolvimento, com alterações de Bola ainda ausentes da base desta PR, o Unity 6000.6.3f1 passou em 24 de 25 testes. AffectionIcon excedeu o tempo e passou isoladamente. O resultado permanece intermitente. Os testes de enquadramento de Dar patinha e Carinho passaram em 1920×1080, 1280×720, 800×600 e 720×1280.

Execute `pwsh -File AgentScripts/TestDwell.ps1` em processo separado. Foram aprovados 336 casos com relógio, tela, alvo e entrada simulados, usando DwellSelector de produção. Não há renderização nem webcam nessa execução.

O roteiro externo `ValidateBallContact.WithTestCatalog` exige a versão de desenvolvimento com BallActivity, BallPawPassPreview e Play_Bow, fora desta PR. Executar somente em Play Mode com sessão nova. Ele habilita play numa cópia temporária do catálogo e restaura o original ao final. As 21 verificações do fluxo passaram, mas a captura na pose final mostrou Shibi sentado. O novo teste adicional reprovou. Deslocamento máximo de 0,132 unidade em 121 ossos para altura de 27,182 unidades. O limite técnico exploratório de 5% detecta movimento insuficiente e não aprova a pose por si só. Revisar início, meio e fim antes de liberar Bola. Os arquivos locais ficam em `Artifacts/BallInteraction`.

Execute `pwsh -File AgentScripts/TestProgression.ps1` na raiz. O script compila o modelo C# de produção em memória e percorre 120 ordens de conclusão com catálogos sintéticos. Cada ordem testa recibos duplicados, repetições, saldo acima de 25 e bloqueio com uma atividade indisponível.

No Test Runner, salve as cenas e execute EditMode. Os cinco casos de CatalogTests leem o catálogo real. ActivityFlowTests entra em Play Mode, carrega SampleScene e usa entrada sintética para simular ausência de resposta, perda, rearme, pausa, cancelamento e nova tentativa. Inspecione os PNGs e events.json de cada execução em `Artifacts/Flows/<atividade>/<execução>`. Exija ordem de eventos, crédito único, Idle e revisão visual antes de aprovar. Uma captura próxima de 100% não prova que o último quadro apareceu.

| Atividade | Evidência a revisar | Limite |
|---|---|---|
| Descanso | Balão, tapete, acomodação lateral, oito Z, despertar | Conferir também ValidateRestFlowEvidence |
| Dar patinha | Halo, mão, contato e Hold antes do crédito | Conferir alinhamento quadro a quadro |
| Carinho | Mão dorsal, movimento vertical, cabeça, olhos e cauda | Idle corporal pode coexistir com a reação |
| Bola | Catálogo e bloqueio de pontos | O fluxo novo de posse e contato depende da versão da atividade ausente nesta PR |
| Música | Catálogo e bloqueio de pontos | Faltam alvos, som e testes de volume e silêncio |

Para cada atividade, repetir por ícone e convite espontâneo em 800×600, 1280×720, 1920×1080 e 720×1280. Registrar tamanho real, sobreposição, alcance, animação e patinhas. Interromper separadamente no convite, progresso, reação e retorno com pausa, stop, cancelamento e desconexão. Verificar restauração, ausência de crédito adicional e intervalo mínimo de sete segundos. Estes casos adicionais exigem execução própria.

A entrada por câmera depende do adaptador real. Verificar lateralidade, calibração independente, latência, oclusão e reconexão sem salvar vídeo. Manter avaliação clínica separada e supervisionada, sujeita à aprovação ética.

O workflow ainda depende de autorização para publicação no GitHub. Um job ignorado não conta como execução.

Este plano transforma a validação do MVP em uma combinação de regras automatizadas,
integração Unity, observação visual e preflight de artefatos. Nenhuma camada substitui
as outras: um teste verde não prova a aparência, e uma captura bonita não prova a ordem
dos eventos ou a ausência de duplicação.

## Objetivo da PR

Criar uma base versionada para detectar regressões no contrato comum das atividades:

- entrada compartilhada e seleção por permanência;
- convite automático com balão e pedido manual sem balão;
- progresso, saída, perda de validade e rearme;
- confirmação única e recompensa separada de `activity_ended`;
- retorno corporal a Idle estável antes de liberar outra atividade;
- evidência visual dos momentos críticos, associada ao trace de eventos.

Esta PR não declara a Bola ou Música validadas em Play Mode. Ela cria a infraestrutura
para que essa validação seja repetível e deixa explícito o que ainda precisa ser
executado no fluxo real.

## Camadas de teste

### 1. Validação estática

Executar em toda PR:

- conferir branch, commit, working tree e arquivos não rastreados;
- verificar `.meta`, assemblies e referências serializadas;
- verificar cenas incluídas no Build Settings;
- procurar referências obrigatórias ausentes;
- confirmar que relatórios históricos não estão sendo usados como aprovação atual.

Resultado mínimo: diff restrito à tarefa, sem alteração acidental em cenário, rig,
Animator, materiais ou configurações do projeto.

### 2. EditMode — regras determinísticas

Os testes EditMode ficam em `Assets/Editor/Tests` e usam a assembly de Editor
predefinida do projeto,
porque o runtime atual não possui um `.asmdef` próprio.

Cobertura inicial versionada:

- `ProgressionModelTests`
  - primeira conclusão concede cinco patinhas;
  - repetição concede uma;
  - recibo repetido é rejeitado;
  - atividade desconhecida, não implementada ou recibo vazio não concede pontos;
  - repetições não desbloqueiam o nível com atividade obrigatória pendente;
  - cinco primeiras conclusões desbloqueiam exatamente em 25.
- `PointerSampleTests`
  - amostra válida e fresca;
  - amostra antiga;
  - timestamp futuro;
  - posição fora de `[0,1]`;
  - NaN, entrada inválida e fonte sintética.
- `InteractionEventLogTests`
  - tentativa, atividade e origem são preservadas;
  - duração de seleção só é aplicável aos eventos corretos;
  - exportação mantém a finalidade técnica e os eventos registrados.

### 3. PlayMode — integração da entrada

O cenário PlayMode inicial é executado por `AgentScripts/ValidateDwellSelector.cs`,
seguindo o padrão de validação existente no projeto. Isso evita alterar a assembly
runtime predefinida, que não referencia `UnityEngine.TestRunner`.

Cobertura inicial versionada em `ValidateDwellSelector`:

- permanência contínua confirma uma única vez;
- sair do alvo zera o progresso e exige reentrada;
- entrada inválida zera e exige rearme;
- amostra antiga não confirma;
- manter a entrada sobre o alvo após confirmar não duplica a seleção.

Próximos testes de integração, a adicionar antes da validação do MVP completo:

- Descanso: balão → halo → dwell → RestSide.Enter → RestSide.Rest → recompensa →
  despertar → Idle estável → intervalo;
- Dar patinha: confirmação satisfatória em `GivePaw.Hold`, recompensa no momento
  correto e retorno sem transição pendente;
- Carinho: reação continua ativa enquanto a camada corporal pode estar em Idle;
- Bola: posse, sombra desativada, `Play_Bow`, contato, recompensa e retorno;
- Música: alvos grandes, som suave, volume independente e silenciamento;
- convite automático bloqueando ícones;
- pedido manual por ícone registrando `child_initiated` sem balão;
- pausa congelando dwell, reação, recompensa e intervalo;
- cancelamento, stop, desabilitação e recarga da cena restaurando estados temporários.

### 4. Trace de eventos

Cada cenário deve exportar `InteractionEventLog.ToJson()` e verificar uma sequência
esperada, não apenas a presença de um evento isolado.

Sequência esperada de Descanso:

```text
request_presented
target_entered
selection_completed
activity_completed
reward_granted
reward_token_arrived (uma vez por patinha)
natural_wake_started
natural_wake_completed
activity_ended
free_interval_started
```

Asserções obrigatórias:

- `reward_granted` ocorre antes de `activity_ended`;
- `activity_ended` ocorre somente após Idle estável;
- uma tentativa possui no máximo uma conclusão e uma recompensa;
- cancelamento sem conclusão não concede pontos;
- tracking loss não é classificado como fracasso motor;
- origem automática e `child_initiated` permanecem distinguíveis.

### 5. Captura visual por checkpoint

As capturas devem ser disparadas por estados/eventos observados, nunca por um atraso
fixo que pode capturar o frame errado. O script `AgentScripts/ValidateRestFlowEvidence.cs`
produz uma pasta ignorada pelo Git com screenshots, metadados e eventos.

Checkpoints de Descanso:

```text
01-initial-idle.png
02-request-bubble.png
03-halo-empty.png
04-halo-partial.png
05-halo-complete.png
06-selection-completed.png
07-rest-loop.png
08-reward-started.png
09-first-reward-arrived.png
10-idle-ended.png
```

Cada checkpoint registra resolução, frame, estado da atividade, estado conhecido do
Animator, visibilidade/opacidade do balão, disponibilidade do alvo, progresso do dwell,
quantidade de eventos e último evento observado. A análise visual deve conferir:

- pictograma correto e balão dentro da área segura;
- halo real alinhado ao alvo;
- preenchimento no cursor/indicador correto;
- transição de entrada e pose de repouso;
- patinhas sem sobreposição indevida e chegando ao indicador;
- ausência de halo, cursor ou Z residuais após o encerramento.

### 6. Falhas injetadas

Executar em uma suíte separada, sem alterar assets de produção:

- pictograma ausente;
- Animator ou clip obrigatório ausente;
- alvo desabilitado;
- componente desabilitado e reabilitado;
- perda de foco;
- amostra antiga, inválida, NaN ou com lacuna de frame;
- pausa durante dwell, entrada, reação, recompensa e intervalo;
- cancelamento antes e depois da recompensa;
- recarga de cena e nova sessão.

Resultado esperado: falha segura, sem recompensa falsa, sem travamento e sem estado
temporário abandonado.

### 7. Resoluções e inspeção humana

Repetir a captura visual em 1920×1080, 1280×720, 800×600 e 720×1280. A inspeção humana
é obrigatória para animação, enquadramento, posição da mão, halo e legibilidade dos
pictogramas. Comparação de pixels pode detectar deslocamentos, mas não substitui a
revisão do fluxo.

### 8. Preflight de compilação e build

Antes de abrir a PR:

- Unity Editor 6000.6.3f1 sem falha de compilação;
- Console sem novos erros ou avisos introduzidos;
- EditMode direcionado e suíte completa executados;
- PlayMode direcionado executado;
- cena e referências serializadas conferidas;
- build Player executado quando a mudança afetar cena, prefab, Animator ou física.

O resultado deve ser classificado como `Ready`, `Ready with limitations`, `Failed`,
`Blocked` ou `Not validated`. “Compilou” não é sinônimo de “fluxo aprovado”.

## Artefatos

Os artefatos locais ficam fora do Git:

```text
Artifacts/Validation/<run-id>/
  *.png
  events.json
  trace.json
```

Um relatório ou captura histórica só pode ser reutilizado se registrar o commit, a
versão do Unity, a resolução, o cenário, o conjunto de testes e os parâmetros vigentes.

## Critério de aceite da infraestrutura

- testes EditMode aparecem no Unity Test Runner e o runner PlayMode direcionado é
  executável de forma repetível;
- os testes direcionados falham quando a regra coberta é quebrada;
- a captura de Descanso usa checkpoints de estado real;
- eventos e screenshots ficam vinculados por um mesmo `run-id`;
- nenhum asset de produção é salvo ou modificado durante a validação;
- a documentação diferencia claramente teste automatizado, Play Mode, inspeção visual
  e validação clínica.
