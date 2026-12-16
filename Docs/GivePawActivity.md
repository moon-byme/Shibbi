# Dar patinha

> **Escopo vigente (07/12/2026):** este guia descreve a implementação e os testes históricos. Consulte [Scope.md](Scope.md) para as novas regras de permanência (1,75 s no ícone e 2,75 s no alvo, configuráveis), iniciativa da criança sem clique, pontuação +5/+1 e intervalo automático após Idle. Os valores e resultados históricos abaixo não comprovam implementação das novas regras.


No Play Mode da `SampleScene`, a atividade de descanso mantém o convite inicial. Depois do despertar natural e do intervalo livre, Shibi apresenta automaticamente o convite de Dar patinha uma vez por sessão. O ícone de patinha do menu e a tecla **G** também permitem solicitar a atividade quando disponível. Para testar diretamente, **Esc** cancela o convite inicial de descanso e **G** faz Shibi apresentar o novo pictograma. **Espaço** pausa ou retoma, **Esc** cancela e **G** repete após o intervalo. **R** continua solicitando Descanso. Os atalhos servem ao operador da sessão. A criança movimenta o cursor até o halo e permanece nele por um segundo.

O balão usa uma ilustração original de Shibi sentado, com a pata sobre uma palma aberta. O halo é um anel circular dourado no plano do chão, centrado na região de contato de `LF_toes_jnt.109`, com raio visual de 0,28 unidade Unity e margem acessível independente de 0,40 unidade. A contração suave acompanha o ciclo visual aprovado sem reduzir a área de permanência. A mão substitui temporariamente o ícone de patinha do cursor e acompanha a entrada existente no cumprimento. A permanência usa o seletor e o indicador compartilhados. Sair do halo ou perder a entrada zera o progresso e a retomada requer uma nova aproximação.

## Atualização de 07/12/2026

Após o ajuste de 08/12/2026, a implementação usa 1,75 s no ícone e 2,75 s no halo, configuráveis e sem clique; +5/+1 nas recompensas; halo baixado de 32 para 12 pixels de referência, preservando a implosão local e a mão com manga. O restante deste guia registra a versão histórica. Consulte [ScopeInteraction.md](ScopeInteraction.md) para parâmetros e evidências atuais.

## Animator e recompensas (histórico)

| Clipe original | Quadros da fonte a 24 fps | Duração original |
|---|---|---|
| GivePawEnter | 428–439 | 0,458 s |
| GivePawHold | 439–513 | 3,083 s |
| GivePawExit | 513–534 | 0,875 s |

Os segmentos adjacentes reutilizam as chaves do esqueleto original, incluindo a cadeia esquerda do ombro aos dedos. Os ajustes de velocidade nos estados Enter (0,78) e Exit (0,88) e de mistura com Idle (0,18 s na entrada e 0,20 s no retorno) se aplicam ao cumprimento. O ponto de contato acompanha a projeção de `LF_toes_jnt.109` e a mão desaparece na saída. A expressão vem do clipe e a cauda usa a camada Tail durante o cumprimento.

A entrada em Hold registra uma conclusão com ID único e aciona o feedback do HUD existente. A primeira conclusão concede quatro patinhas, as seguintes concedem uma. O intervalo compartilhado de pelo menos sete segundos começa quando a pata baixa e o Animator confirma `Base Layer.Idle` sem transição na camada base. A recompensa em Hold ocorre durante a atividade. Pausar suspende a contagem, e cancelar depois da recompensa aguarda o retorno a `Idle` para começar o intervalo. O log marca `activity_ended`, `free_interval_started`, `free_interval_finished` e `request_presented` no relógio monotônico do Unity. As duas atividades respeitam esse intervalo e o nível 1 continua exigindo as cinco atividades mandatórias concluídas e 25 patinhas.

## Validação

- Compilação C# local dos scripts de runtime com as referências do Unity 6000.6.3f1.
- `git diff --check` sem erros de whitespace.
- Play Mode e evidências visuais pendentes. O Editor abriu a tela de termos e outra tentativa de inicialização falhou na conexão com o cliente de licenciamento.
- O roteiro em `AgentScripts/ValidateGivePaw.cs` prepara verificações com entrada sintética para permanência, perda de entrada, pausa, cancelamento, repetição, intervalo, recompensas e regressão de descanso. O mesmo roteiro grava a Game View e exporta três PNGs quando executado em Play Mode.

### Validação do intervalo em Play Mode

Execução com entrada sintética na SampleScene. Os tempos são segundos do relógio monotônico do Unity.

| Atividade | Término em Idle | Início do intervalo | Próxima solicitação | Tempo decorrido |
|---|---:|---:|---:|---:|
| Descanso | 79,741 | 79,741 | 88,275 | 8,534 s, incluindo pausa |
| Dar patinha | 94,737 | 94,737 | 101,822 | 7,086 s |

O intervalo permaneceu zerado durante o sono, o levantamento e Hold. A pausa congelou a contagem e a retomada preservou o tempo restante. Cancelar a segunda tentativa de Descanso após a recompensa iniciou o intervalo quando Shibi voltou a Idle. O saldo observado foi 4 + 4 + 1, sem recompensas duplicadas.
