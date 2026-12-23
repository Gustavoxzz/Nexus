# Diagnóstico térmico da CPU

Abra **Sensores → Diagnóstico CPU** sem iniciar uma carga. Use **Copiar relatório** para guardar uma captura em texto. Revise o modelo, caminho do driver e horários antes de compartilhar. O diagnóstico não instala drivers, não altera políticas e não exige elevação para abrir. O botão **Ver opções** no aviso lateral e um início bloqueado por ausência de leitura também solicitam um registro resumido em `%APPDATA%\Nexus\Wpf\sensors.log`.

## Interpretar o resultado

- O serviço registrado no Windows identifica instalações no DriverStore sem depender de desinstalador. A versão é a do arquivo local registrado, quando disponível. O arquivo pode diferir da imagem já carregada. Caminhos externos ao diretório de sistema ficam fora da consulta.
- Running vem do WMI. O teste de acesso abre e fecha o dispositivo com os direitos solicitados pela biblioteca, sem enviar comandos. Acesso negado, dispositivo ausente e abertura bem-sucedida são resultados diferentes. A abertura não valida a leitura MSR.
- CPU e arquitetura do sistema são informações locais. A coleta dos sensores usa [LibreHardwareMonitor 0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/tag/v0.9.6), com módulos PawnIO 2.2. O [provedor Intel](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/blob/v0.9.6/LibreHardwareMonitorLib/Hardware/Cpu/IntelCpu.cs) reconhece Comet Lake e inicializa o módulo IntelMSR na criação da CPU. Uma falha interna pode retornar apenas valor nulo. O Nexus não atribui uma causa sem evidências.
- Dashboard e teste usam o maior valor absoluto disponível da CPU. A margem até TjMax é uma diferença, indicada por Δ°C. Os agregados Core Max e Core Average podem sobreviver à perda das leituras individuais e ficam excluídos. Não se reconstrói uma temperatura a partir da margem.
- Sem amostra válida, com coleta de quatro segundos ou mais ou ao atingir o limite, o Nexus impede a carga ou solicita sua interrupção. O supervisor independente continua ativo. O botão de cancelamento permanece disponível.

## Validação física pendente

No i5-10400T corporativo, aguarde a primeira coleta e compare duas capturas em repouso. Se o serviço iniciou depois do aplicativo, feche e reabra o Nexus. Compare uma sessão comum com uma sessão elevada somente quando a política da organização permitir. Se o acesso funcionar sem temperatura válida, encaminhe o relatório revisado à equipe autorizada. Não desative proteções e não inicie uma carga para testar o diagnóstico.

## Pré-verificação da 1.2.1

No teste de estresse, selecione os componentes, o adaptador gráfico quando necessário e os limites. **Pré-verificação** abre o relatório em repouso. O diagnóstico registra as condições naquele instante. O início da carga depende de confirmação e nova validação. A falta de memória livre pode bloquear a alocação mesmo após aprovação térmica.

| Seleção | Leitura necessária |
| --- | --- |
| CPU, RAM ou ambas | Maior temperatura válida da CPU abaixo do limite, até 95 °C. O controlador de memória e a CPU participam da carga de RAM. A temperatura da GPU não é exigida. |
| GPU | GPU Core da placa selecionada abaixo do limite, até 88 °C. Uma leitura da CPU não libera essa carga. |
| Combinada | Ambas as condições durante toda a execução. |

O teste cruza o nome e os identificadores PCI do WMI e DXGI, rejeita duplicidades e exige correspondência de fabricante e nome com o sensor. O renderizador de estresse não usa mais a placa com maior VRAM quando o alvo não é localizado. Adaptadores com nomes divergentes podem ficar sem leitura. A classificação por identificador tem cobertura parcial. Um ID não reconhecido fica sem classificação. A página de GPU mostra a placa em consulta. O teste tem seu próprio seletor. A visão geral continua usando o primeiro adaptador do inventário.

Com o i5-10400T e PCI 8086:9BC5 ou 8086:9BC8, o painel pode indicar **Ref. CPU** quando há uma única leitura recente CPU Package do modelo e falta sensor próprio. É uma referência do encapsulamento compartilhado, sem garantia quanto ao ponto mais quente da GPU. A indicação aparece também no diagnóstico e nas dicas de temperatura. Não alimenta curvas de GPU nem substitui proteção. Outras combinações ficam sem referência.

Na versão 1.2.0 o teste só de CPU já dispensava temperatura gráfica. A informação de 55 °C não comprova a validade da próxima amostra. No i5 corporativo, compare o relatório sem carga com CPU selecionada e depois com GPU selecionada. Registre o motivo exato de bloqueio, a versão e o horário, sem iniciar uma carga. A compatibilidade física continua pendente.
