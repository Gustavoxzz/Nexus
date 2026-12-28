# Nexus Boost · PC Boost Update

Criado e desenvolvido por Gustavo Stelzer. Implementação independente em C#, WPF e .NET 10 para Windows x64. Sem novo driver, dependência ou licença de terceiros. Acesse **Otimização → Nexus Boost**. A ferramenta anterior de fechamento de aplicativos continua embaixo, com seleção própria. Abrir o Nexus não aplica ajustes.

## Compatibilidade e riscos

| Área | Operação e limite |
| --- | --- |
| RAM | Abra com conta comum. Busque e selecione janelas em segundo plano das instalações reconhecidas de Chrome, Edge, Firefox, OneDrive, Dropbox, VLC ou Notepad++ em Arquivos de Programas. Somente o processo com janela. O processo em primeiro plano e os de mesmo nome ficam fora. O Nexus não encerra processos ao reduzir a memória residente. |
| Medição | Amostras físicas, cache do sistema, memória comprometida e gráfico. A diferença de memória residente pode divergir da RAM disponível por compartilhamento de páginas ou outras atividades. Valores negativos são possíveis. A lista standby não é esvaziada. Novos acessos podem causar falhas de página. Paginação, compressão e contadores do Windows são preservados. |
| Armazenamento | Analise antes de selecionar. Padrão de sete dias desde criação e gravação. A opção de recentes requer nova análise. Raízes Temp local e Windows, logs temporários, caches D3D, NVIDIA e AMD, relatórios WER locais e cache JS reconhecido do Teams, Chrome e Edge. A análise é limitada a 50 mil entradas e seis níveis. O relatório mostra até 200 ocorrências. Arquivos em uso, protegidos, redirecionados ou modificados ficam de fora. |
| Exclusão | A confirmação aceita exclusão definitiva. Os bytes lógicos não equivalem necessariamente ao espaço livre recuperado. Cancelar não restaura itens apagados. Remover shaders pode causar recompilações e travamentos temporários. Lixeira de todas as unidades exige confirmação independente. |
| Entrega | Cache separado via módulo DeliveryOptimization do Windows, com administrador, apenas quando há métricas e sem transferência ativa reportada. O Windows controla a exclusão. Não inclui arquivos fixados nem altera os serviços do Windows Update. O diálogo de compartilhamento abre a tela oficial. Desative downloads de outros PCs para usar as fontes oficiais. |
| Energia | O Nexus enumera os planos registrados pelo Windows, inclusive os personalizados. Identifique pelo GUID, confirme e confira o ativo. Os planos comuns precisam existir. Ultimate usa o modelo e9a42b02-d5df-448d-aa00-03f14749eb61. Nexus Gaming deriva de Alto desempenho. Guarda os GUIDs criados e não apaga planos. O Windows pode recusar em equipamentos com Modern Standby ou sob política. CPMinCores afeta apenas o Nexus Gaming ativo, na tomada. Consumo, temperatura e autonomia podem piorar. |
| Gaming | Adicione o EXE na Biblioteca, volte ao Boost e selecione o jogo. Gaming reduz a frequência de atualização do dashboard. Desempenho máximo também solicita Ultimate. Personalizado permite escolher. Padrão pede confirmação para restaurar o histórico reversível do Boost. Cada autorização vale uma sessão com o Nexus aberto. A detecção exige caminho e sessão correspondentes. Um launcher que se encerra pode terminar a sessão cedo. |
| Prioridades | Opções manuais para janela de jogo na árvore Steam e processos da seleção RAM. Exigem prioridade Normal, conta comum, mesma sessão e proprietário. Acima ou abaixo do normal, sem tempo real. Enquanto testa, não escolha programas com tarefas críticas. |
| GPU e jogos | Em **Game Boost**, selecione um jogo da Biblioteca. Use o perfil sem elevação para preferências de GPU, otimização em janela no Windows 11 compatível, Modo de Jogo e captura histórica. O indicador mostra o valor explícito ou o padrão do Windows. Reabra o jogo. HAGS fica na tela de gráficos e pode exigir reinicialização. Não há perfil Unreal validado. |
| Teclado | Atraso de 0 a 3 e velocidade de 0 a 31 via SystemParametersInfo. O ajuste é da repetição, sem garantia de menor latência física ou mais FPS. |
| Avançado | Administrador. SysMain e WSearch permitem mudar o estado sem mudar o tipo de inicialização. O Windows pode reiniciar os serviços. Pode prejudicar cache, busca e Menu Iniciar. Último acesso NTFS só nos modos de usuário 0 e 1. Afeta todos os volumes e pode impactar auditoria e backup. Os modos de sistema são preservados. |
| Rede | Consulta de DNS das interfaces ativas. Suspensão seletiva apenas em adaptador físico compatível, administrador no console local. A interface pode reiniciar. Não execute durante VPN ou acesso remoto. A detecção de túneis não abrange todos os produtos. A mudança manual de DNS IPv4 exige interface única, DHCP ou um único endereço estático reconhecido e console administrativo. O novo provedor recebe as consultas. Restaure pelo histórico. Não há garantia de ganho de ping. |

## Recuperação

O histórico por usuário fica em `%LOCALAPPDATA%\Nexus\Boost.dat`, protegido por DPAPI. Até 150 eventos e registros pendentes com valor anterior, solicitado e horário. Se uma sessão for interrompida, reabra o Nexus com a mesma conta e revise **Histórico e restauração**. Escolha a entrada mais recente do ajuste ou restaure o conjunto em ordem inversa. Um valor divergente bloqueia a reversão daquele ajuste. Reative o plano Nexus Gaming para restaurar seus núcleos. Confira os resultados individuais depois de uma falha. Uma sessão de jogo precisa ser encerrada antes de fechar o Nexus. Não apague o histórico enquanto houver pendências.

## Alterações na 1.3.0

A cada tentativa de otimização o Nexus atualiza a seleção de RAM e informa inclusive resultado zero. A limpeza de temporários refaz a análise. Os cartões de jogo consultam novamente a preferência gravada. O driver e o jogo decidem se ela será usada. Para bloquear P2P o Nexus pode definir DODownloadMode em zero no console administrativo local sem política prévia. Restaure pelo histórico. Não use DNS ou P2P em dispositivos gerenciados.

## Validação sem carga

1. Abra Otimização nos dois temas e confira o gráfico e a atualização dos valores. Não autorize reduções.
2. Confira as categorias e a prévia sem confirmar exclusão. Teste cancelamento de análise.
3. Consulte o plano ativo, a lista de jogos, os valores de teclado e DNS. Não aplique ajustes em ambiente de trabalho.
4. Confira o histórico após reabrir. Verifique favoritos e configurações da instalação anterior.
5. Reserve um Windows cliente descartável para validar restauração, privilégios, energia, seletividade de cache, prioridades, adaptadores e sessões interrompidas. Não use o computador anfitrião.

## Referências técnicas

[EmptyWorkingSet](https://learn.microsoft.com/windows/win32/api/psapi/nf-psapi-emptyworkingset) · [GetPerformanceInfo](https://learn.microsoft.com/windows/win32/api/psapi/nf-psapi-getperformanceinfo) · [GlobalMemoryStatusEx](https://learn.microsoft.com/windows/win32/api/sysinfoapi/nf-sysinfoapi-globalmemorystatusex) · [Powercfg](https://learn.microsoft.com/windows-hardware/design/device-experiences/powercfg-command-line-options) · [SystemParametersInfo](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-systemparametersinfow)
