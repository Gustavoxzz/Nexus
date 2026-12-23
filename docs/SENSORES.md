# Diagnóstico térmico da CPU

Abra **Sensores → Diagnóstico CPU** sem iniciar uma carga. Use **Copiar relatório** para guardar uma captura em texto. Revise o modelo, caminho do driver e horários antes de compartilhar. O diagnóstico não instala drivers, não altera políticas e não exige elevação para abrir.
## 1.2.2 · monitoramento e diagnóstico

Em 23/12/2026 o proprietário identificou na 1.2.1 seis núcleos válidos entre 53 e 59 °C, CPU Package a 59 °C, Intel UHD 630 PCI 8086:9BC8 e PawnIO 2.2.0 com serviço ativo e dispositivo acessível. A pré-verificação da CPU passou. O aborto ocorreu próximo de 63 °C com limite de 90 °C, e o benchmark também perdeu a atualização. Isso não demonstra superaquecimento, falha do driver ou falta de sensor gráfico. Não há série temporal para distinguir atraso de agendamento, erro nativo e pressão de memória naquele incidente.

A versão anterior iniciava a leitura em Task.Run a partir do DispatcherTimer. A publicação aguardava o Dispatcher e a renovação do supervisor ocorria depois das atualizações visuais. A falta de sensores na inicialização e o botão de opções podiam solicitar sensors.log em %APPDATA%\Nexus\Wpf. Uma pré-verificação bem-sucedida seguida de aborto não acionava necessariamente a gravação. Uma falha de escrita ficava apenas no Trace.

Agora uma thread é proprietária do único Computer. Ela coleta em ciclos de aproximadamente 900 ms e publica um snapshot com o início monotônico da tentativa, duração e erro. Durante as cargas monitoradas a coleta prioriza CPU e GPUs e suspende a atualização de dispositivos auxiliares. Os valores ausentes deixam de aparecer. O supervisor avalia o snapshot diretamente e uma segunda thread cancela se a coleta bloquear ou o prazo de quatro segundos vencer. A interface não renova esse prazo. O mecanismo não corrige travamentos internos do driver e não garante resposta em tempo real sob falha do Windows.

O stress reserva um processador lógico quando possível. Para alocação de RAM preserva pelo menos 1 GiB livre no cálculo inicial e limita a fração a 80%. O benchmark de memória confere 3 GiB livres antes de iniciar e antes da fase de banda. Outras aplicações podem consumir memória após essas verificações.

### Roteiro sem carga

1. Confira a versão em Sobre. Abra o teste de estresse, deixe apenas CPU marcada e escolha **Pré-verificação**. Não pressione Iniciar.
2. Verifique a placa selecionada, o modelo da CPU, a versão do driver, acesso, idades e duração da coleta. Repita após 10 segundos e confira se o horário mudou.
3. Confira as leituras da GPU no painel e no relatório. A referência de pacote não entra no histórico de temperaturas gráficas. Com a GPU selecionada na pré-verificação, a carga gráfica deve continuar bloqueada se não houver sensor próprio confiável.
4. Em **Logs e WinGet**, filtre por sensors e escolha **Ler logs**. Para consultar o WinGet, use uma sessão comum. Não é necessário alterar serviços, fontes ou política. Revise o conteúdo antes de exportar.
5. Se um aborto voltar a ocorrer durante uso autorizado, consulte stress ou benchmark e ERRO. Compare a idade da última amostra, o último valor registrado e a duração. Não repita cargas no computador corporativo para produzir evidência.

A central usa %LOCALAPPDATA%\Nexus\Logs\nexus.log e nexus.log.1 do perfil efetivo, inclusive se outra conta iniciar o processo elevado. Cada arquivo tem limite de 512 KiB. A fila de 512 entradas é assíncrona. Eventos ainda pendentes podem se perder em encerramento abrupto. A central mostra até 500 eventos filtrados e o caminho efetivo. O botão de limpeza exclui os dois arquivos após confirmação. O histórico de recuperação e o log antigo não são apagados.

## Interpretar o resultado

- O serviço registrado no Windows identifica instalações no DriverStore sem depender de desinstalador. A versão é a do arquivo local registrado, quando disponível. O arquivo pode diferir da imagem já carregada. Caminhos externos ao diretório de sistema ficam fora da consulta.
- Running vem do WMI. O teste de acesso abre e fecha o dispositivo com os direitos solicitados pela biblioteca, sem enviar comandos. Acesso negado, dispositivo ausente e abertura bem-sucedida são resultados diferentes. A abertura não valida a leitura MSR.
- CPU e arquitetura do sistema são informações locais. A coleta dos sensores usa [LibreHardwareMonitor 0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/tag/v0.9.6), com módulos PawnIO 2.2. O [provedor Intel](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/v0.9.6/LibreHardwareMonitorLib/Hardware/Cpu/IntelCpu.cs) reconhece Comet Lake e inicializa o módulo IntelMSR na criação da CPU. Uma falha interna pode retornar apenas valor nulo. O Nexus não atribui uma causa sem evidências.
- Dashboard e teste usam o maior valor absoluto disponível da CPU. A margem até TjMax é uma diferença, indicada por Δ°C. Os agregados Core Max e Core Average podem sobreviver à perda das leituras individuais e ficam excluídos. Não se reconstrói uma temperatura a partir da margem.
- Sem amostra válida, com coleta de quatro segundos ou mais ou ao atingir o limite, o Nexus impede a carga ou solicita sua interrupção. O supervisor independente continua ativo. O botão de cancelamento permanece disponível.

## Validação física pendente

No i5-10400T corporativo, aguarde a primeira coleta e compare duas capturas em repouso. Se o serviço iniciou depois do aplicativo, feche e reabra o Nexus. Compare uma sessão comum com uma sessão elevada somente quando a política da organização permitir. Se o acesso funcionar sem temperatura válida, encaminhe o relatório revisado à equipe autorizada. Não desative proteções e não inicie uma carga para testar o diagnóstico.

## Requisitos por componente

No teste de estresse, selecione os componentes, o adaptador gráfico quando necessário e os limites. **Pré-verificação** abre o relatório em repouso. O diagnóstico registra as condições naquele instante. O início da carga depende de confirmação e nova validação. A falta de memória livre pode bloquear a alocação mesmo após aprovação térmica.

| Seleção | Leitura necessária |
| --- | --- |
| CPU, RAM ou ambas | Maior temperatura válida da CPU abaixo do limite, até 95 °C. O controlador de memória e a CPU participam da carga de RAM. A temperatura da GPU não é exigida. |
| GPU | GPU Core da placa selecionada abaixo do limite, até 88 °C. Uma leitura da CPU não libera essa carga. |
| Combinada | Ambas as condições durante toda a execução. |

O teste cruza o nome e os identificadores PCI do WMI e DXGI, rejeita duplicidades e exige correspondência de fabricante e nome com o sensor. O renderizador de estresse não usa mais a placa com maior VRAM quando o alvo não é localizado. Adaptadores com nomes divergentes podem ficar sem leitura. A classificação por identificador tem cobertura parcial. Um ID não reconhecido fica sem classificação. A página de GPU mostra a placa em consulta. O teste tem seu próprio seletor. A visão geral continua usando o primeiro adaptador do inventário.

Com o i5-10400T e PCI 8086:9BC5 ou 8086:9BC8, o painel pode indicar **Ref. CPU** quando há uma única leitura recente CPU Package do modelo e falta sensor próprio. É uma referência do encapsulamento compartilhado, sem garantia quanto ao ponto mais quente da GPU. A indicação aparece também no diagnóstico e nas dicas de temperatura. Não alimenta curvas de GPU nem substitui proteção. Outras combinações ficam sem referência.

Na versão 1.2.0 o teste só de CPU já dispensava temperatura gráfica. A informação de 55 °C não comprova a validade da próxima amostra. No i5 corporativo, compare o relatório sem carga com CPU selecionada e depois com GPU selecionada. Registre o motivo exato de bloqueio, a versão e o horário, sem iniciar uma carga. A compatibilidade física continua pendente.
