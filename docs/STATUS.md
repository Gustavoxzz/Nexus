# Estado do projeto

## Não lançado — Fases 0 e 1 incompletas

No commit `f4a9f40`, o CI passou com restauração bloqueada: 33 testes de serviços e 3 testes headless de interface em cada ambiente Windows x64, Windows x86 e Ubuntu x64; builds self-contained para os três RIDs. O job x86 confirmou processo de 32 bits num runner Windows x64, não em sistema operacional de 32 bits. O CI do commit posterior deve ser consultado antes de confiar no estado atual. O teste interativo anterior no computador físico era de um protótipo antigo; a interface atual foi inspecionada por imagem headless com dados DEMO, não validada visualmente em hardware real.

### Parcialmente implementado

- Inventário Windows via WMI (SO, processador, GPU, placa-mãe, BIOS, memória e discos) e Linux via procfs/sysfs (CPU, identificação PCI de GPU, DMI e discos); volumes lógicos via DriveInfo. Dados dependem de permissões/firmware; não é inventário completo e WMI AdapterRAM é uint32 e pode ser truncado.
- CPU e memória física por APIs do SO, CPU por processador lógico no Linux, temperaturas Linux hwmon quando disponíveis; telemetria Linux DRM de GPU/VRAM quando os arquivos do driver estão presentes; GPU/VRAM Windows e temperaturas Windows não implementadas; leituras antigas aparecem como obsoletas e CPU exibe mínimo/média/máximo recentes. GPU Linux em hardware real ainda não validada. Fontes ausentes têm estado explícito.
- Navegação e interface própria, temas, modo DEMO explicitamente indicado, diagnóstico limitado, perfis sem alterações do sistema, busca/favoritos e alertas superiores configuráveis sem ação automática, com lógica e fluxo testados em CI, e opções pt-BR/en-US (tradução incompleta dos dados de inventário).
- Preferências e histórico de CPU/memória em SQLite, coleta limitada a uma amostra por minuto e retenção configurável de 1 a 90 dias, com teto de 129.600 amostras. Backup manual para arquivo novo foi testado com banco temporário no CI; o diálogo nativo não foi validado; migração de schema 1 para 2 com backup prévio está em validação; recuperação de corrupção ainda falta.
- Exportação JSON/HTML com conjunto restrito de dados e sensores sem nomes de dispositivos (amostras de sensores em validação); testes de gravação/leitura de arquivos temporários, escape, tradução e ausência de caminhos dos volumes. O diálogo de arquivo da interface atual ainda não foi validado; identificação indireta continua possível.
- Auditoria estática da referência ampliada, sem executar seus binários; redistribuição de componentes de terceiros e revisão integral de segurança ainda pendentes.

### Bloqueios para v0.1.0

Faltam inventário e sensores da matriz exigida, precisão/validação em hardware real e em Windows 32 bits, navegação e acessibilidade completas, i18n integral, gráficos completos e validação de sensores obsoletos em hardware real, validação do backup, migrações e recuperação, validação end-to-end da exportação, testes de UI/SO e de privacidade, revisão completa de vulnerabilidades/licenças e SBOM. Empacotamento e release para os três RIDs não foram implementados nem verificados. Não existe release v0.1.0. Nenhuma etapa foi considerada concluída nesta rodada.
