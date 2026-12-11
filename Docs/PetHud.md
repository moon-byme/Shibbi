# Barra de atividades do Shibi

Na SampleScene da `release/trilha-2`, três ícones circulares ficam em uma fileira no canto inferior esquerdo, com margem da área segura. A ordem é Descanso, Carinho e Dar patinha. O pictograma de Carinho usa o sprite `Heart` da `main` no balão correspondente.

O selo dourado com exclamação indica uma atividade pendente. Ele some quando a primeira conclusão é registrada na sessão e volta ao reiniciar o progresso da sessão. Os botões usam o acabamento do próprio sprite, sem contorno adicional por estado.

Carinho permanece visual e Bola/Música ficam fora do HUD e do fluxo desta branch. Clicar em Descanso ou Dar patinha abre o convite correspondente e mostra o halo da atividade. O clique pode trocar um convite pendente e abrir outro assim que Shibi retornar a Idle. O intervalo de sete segundos continua valendo para os convites automáticos. O menu respeita pausas e atividades em andamento.

O indicador de nível e patinhas usa o objeto original no canto superior esquerdo, com escala e ancoragem originais. A trajetória das recompensas continua acompanhando o centro do círculo de patinhas. Os balões do Shibi seguem acima dele.

## Validação

O roteiro ValidatePetHud verifica composição e área segura em 1280×720, 800×600 e 720×1280, selos originais, ausência de contorno adicional, balões, cancelamento, repetição e chegada das recompensas ao indicador. O relatório e as capturas da Game View são gerados em Artifacts/PetHudSimplified.
