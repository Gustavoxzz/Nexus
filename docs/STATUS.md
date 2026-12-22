# Estado do projeto

## Não lançado — Fases 0 e 1 incompletas

No commit `71ef506`, o CI passou: testes no Windows x64 e Ubuntu, incluindo navegação headless, e builds self-contained nos RIDs win-x64, win-x86 e linux-x64. A execução dos novos testes de interface e as alterações posteriores precisam de confirmação pelo CI correspondente. O teste interativo em Windows x64 da rodada anterior se referiu ao protótipo antigo, não valida a interface atual.

### Parcialmente implementado

- Inventário Windows via WMI (SO, processador, GPU, placa-mãe, BIOS, memória e discos) e Linux via procfs/sysfs (CPU, identificação PCI de GPU, DMI e discos); volumes lógicos via DriveInfo. Dados dependem de permissões/firmware; não é inventário completo e WMI AdapterRAM é uint32 e pode ser truncado.
- CPU e memória física por APIs do SO; temperaturas Linux hwmon quando disponíveis; telemetria Linux DRM de GPU/VRAM quando os arquivos do driver estão presentes; GPU/VRAM Windows e temperaturas Windows não implementadas; leituras antigas aparecem como obsoletas e CPU exibe mínimo/média/máximo recentes. GPU Linux em hardware real ainda não validada. Fontes ausentes têm estado explícito.
- Navegação e interface própria, temas, modo DEMO explicitamente indicado, diagnóstico limitado, perfis sem alterações do sistema e opções pt-BR/en-US (tradução incompleta dos dados de inventário).
- Preferências e histórico de CPU/memória em SQLite, coleta limitada a uma amostra por minuto e retenção configurável de 1 a 90 dias, com teto de 129.600 amostras. Backup manual para arquivo novo foi implementado e aguarda validação do CI e do diálogo; migrações futuras e recuperação de corrupção ainda faltam.
- Exportação JSON/HTML com conjunto restrito de dados; testes de fluxo para stream e escape. O diálogo de arquivo e gravação end-to-end na interface atual ainda não foram validados; identificação indireta continua possível.
- Auditoria estática da referência ampliada, sem executar seus binários; redistribuição de componentes de terceiros e revisão integral de segurança ainda pendentes.

### Bloqueios para v0.1.0

Faltam inventário e sensores da matriz exigida, precisão/validação em hardware e x86, navegação e acessibilidade completas, i18n integral, gráficos e validação dos estados de sensor obsoleto, validação do backup, migrações e recuperação, validação end-to-end da exportação, testes de UI/SO e de privacidade, lockfiles, revisão completa de vulnerabilidades/licenças e SBOM. Empacotamento e release para os três RIDs não foram implementados nem verificados. Não existe release v0.1.0. Nenhuma etapa foi considerada concluída nesta rodada.
