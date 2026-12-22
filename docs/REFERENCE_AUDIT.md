# Auditoria preliminar da referência

Fonte: https://github.com/GustavoReset/ResetExplode commit `d5df989fac07141c17aaa3262bddab2ac196cd29` (main). Análise estática parcial; nenhum binário ou script administrativo executado. README declara v0.16 enquanto csproj e NOVIDADES indicam v0.17. Projeto WPF net8.0-windows, manifesto requireAdministrator, licença MIT Copyright 2026 Gustavo (GustavoReset). Referência não foi copiada.

| Área | Evidência e situação observada | Proposta Nexus / risco |
|---|---|---|
| UI e privilégios | ResetExplode.csproj e app.manifest: WPF e elevação global | Avalonia multiplataforma e shell sem elevação; broker restrito futuro |
| Sensores | SensorMonitor.cs usa LibreHardwareMonitor; verifica elevação/PawnIO | Provedores opcionais; falta de permissão explícita; não instalar driver automaticamente |
| Rede | NetworkTest.cs inclui requests Cloudflare e alguns catch vazios | Teste externo apenas com consentimento e falhas explícitas |
| Drivers | DriverManager.cs inclui páginas oficiais, consulta NVIDIA e instalação via Windows Update; assinatura via WinVerifyTrust | Diferenciar link de instalação real; validar endpoint, compatibilidade e assinatura antes de executar |
| Jogos | README descreve estimativas e medições ETW; HowManyFpsClient.cs tem API e conversão de 1% low ausente em zero | Nunca confundir estimativa com medição, dado ausente não é zero |
| Benchmarks e stress | README e GpuBurn.cs descrevem cargas ativas | Workloads próprios, consentimento, supervisão independente e limites; não executar na auditoria |
| Otimização | WindowsTweaks.cs salva alguns valores e os restaura; GameLauncher.cs tenta restaurar plano em finally, com catch vazio. Registro pode permanecer alterado | Journal, preview e rollback verificado; distinguir mudanças persistentes de ações temporárias e falhas de restauração |
| Armazenamento | DiskHealth.cs lê saúde e SMART via WMI; erros em fontes individuais podem ser ignorados | Leitura com limites, falhas explícitas e priorização de backup; validação pendente |

Auditoria de implementação detalhada, licenças de dependências/binários e compatibilidade ainda pendentes; esta tabela não comprova funcionamento de nenhum recurso da referência.
