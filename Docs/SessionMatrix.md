# Regressão das quatro atividades

## Execução local

Use a SampleScene na versão de desenvolvimento com a Bola integrada. Os scripts ficam fora de Assets e dependem da API dessa versão. A PR de testes isolada não contém a implementação local completa da Bola. Use uma sessão nova de Play Mode para cada comando. Mantenha a Game View ativa, com execução em segundo plano habilitada durante o teste.

```powershell
unity command script run --file AgentScripts/ValidateBallInteraction.cs --entry ValidateBallInteraction.Run --timeout 150
pwsh -File AgentScripts/TestFirstFetchTrace.ps1
```

Em tests.json, confira initialScore 0, expectedCredit 5 e total 5. O segundo comando verifica a primeira tentativa de Bola em events-synthetic.json, incluindo a chegada das cinco patinhas e o intervalo automático. Ele deve rejeitar duplicação, antecipação, ausência de uma patinha e ausência de captura. Guarde a pasta Artifacts/BallInteraction antes de repetir a execução, pois os nomes são reutilizados.

## Matriz em Play Mode

Execute cada linha em uma nova sessão zerada. Use a entrada sintética somente em testes técnicos.

```powershell
unity command script run --file AgentScripts/ValidateSessionMatrix.cs --entry ValidateSessionMatrix.Run --timeout 600
unity command script run --file AgentScripts/ValidateSessionMatrix.cs --entry ValidateSessionMatrix.Automatic --timeout 300
unity command script run --file AgentScripts/ValidateSessionMatrix.cs --entry ValidateSessionMatrix.Interruptions --timeout 300
```

| Entrada | Critérios de aprovação |
|---|---|
| Run | 20 conclusões por ícone na mesma sessão, 16 pares consecutivos distintos, primeira recompensa e repetições, 25 na nona conclusão, 36 no final, nível 0 e Música pendente. |
| Automatic | Descanso → Dar patinha → Carinho → Bola → Descanso, balão visível, intervalo mínimo de sete segundos e saldo 21. |
| Interruptions | Em cada atividade, aguardar sem responder, depois testar perda de validade, pausa, saída e desativação do controlador durante o progresso. Não conceder pontos. |

Em Artifacts/SessionMatrix, selecione a pasta da execução. Leia status em report.json antes de considerar o resultado. Cada captura registra o quadro da solicitação, o instante, o saldo e o identificador da tentativa. Use attemptId para localizar os eventos em events.json. O PNG é gravado ao fim do quadro. Examine o contato, o alvo, o cursor, a animação e a volta ao Idle. A presença de um arquivo não comprova qualidade visual. A desativação do controlador é uma simulação técnica de stop. Os testes não cobrem todas as fases de interrupção nem a webcam.

## Evidências e limites

A execução local da Bola em sessão zerada passou nas 33 verificações, com saldo de 0 para 5. O histórico passou na verificação independente e os quatro casos adulterados foram rejeitados. A matriz compilou com as referências do projeto. A execução conjunta inicial perdeu a entrada durante Descanso. O teste passou a exigir saída e reentrada após a invalidação. A execução completa da revisão permanece pendente de Play Mode.

Os relatórios anteriores em 1920×1080, 1280×720, 800×600 e 720×1280 verificam os convites. Em retrato, parte da mão contextual ficou fora da tela com a entrada de teste junto à borda direita em Patinha e Carinho. Avaliar também a mão sobre o alvo. A verificação geométrica do halo não cobre o cursor ou a trajetória da Bola.

O workflow Shibbi validation executa TestProgression e TestDwell em processos separados e publica os resultados. Um resultado verde no GitHub cobre esses dois scripts. Play Mode, inspeção visual, webcam e validação clínica continuam fora desse workflow.
