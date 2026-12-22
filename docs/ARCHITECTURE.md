> **Histórico anterior à estabilização WPF.** Para a implementação e os critérios de entrega atuais consulte [PROJECT_STATUS.md](PROJECT_STATUS.md) e [ROADMAP.md](ROADMAP.md).

# Arquitetura atual

`Nexus.Core` define leituras, inventário, amostras, preferências e relatório com campos permitidos. `Nexus.Platform` coleta dados por APIs Windows/WMI ou procfs/sysfs Linux; não usa shell nem instala drivers. `Nexus.Persistence` armazena preferências e agregados CPU/RAM em SQLite num diretório próprio do usuário. `Nexus.App` apresenta navegação e aciona coleta em background; os provedores e o armazenamento podem ser injetados para testes, e há uma operação de atualização por vez.

Amostras persistidas são limitadas a uma por minuto, 1–90 dias e 129.600 linhas. A inicialização de schema é transacional com `user_version=1` e versões futuras são recusadas; backup manual usa a API SQLite e recusa arquivos existentes; falta validar o fluxo do seletor. Migrações reais e recuperação ainda não estão implementadas. Preferências selecionam perfil, idioma, tema, intervalo, favoritos e limites de alerta e não aplicam otimizações. Séries de sensores ficam somente em memória, limitadas a 60 amostras por até 400 sensores. Alertas superiores têm histerese, preservam o estado quando a leitura está ausente/obsoleta, não executam ações e reiniciam ao abrir o aplicativo.

O relatório exclui identificadores explícitos, mas o conteúdo agregado ainda pode identificar indiretamente um equipamento. A exportação não inclui inventário detalhado. Ainda não há broker, worker de carga, telemetria de GPU, biblioteca de sensores de baixo nível ou módulo mutável. A UI ainda não está separada em ViewModels e o controle de concorrência da persistência precisa de revisão.
