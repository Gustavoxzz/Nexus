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
