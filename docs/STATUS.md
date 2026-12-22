# Estado do projeto

## Preparação de Alpha Windows x64

Nova prioridade: uma entrega utilizável para Windows x64, sem esperar a paridade com x86/Linux. No commit `4f4b088`, o CI Windows x64 passou com 40 testes de serviços e 3 testes headless de interface, build self-contained e sem vulnerabilidades apontadas pela consulta NuGet nas fontes usadas. A publicação seguinte deve ser consultada para verificar os testes e artefatos do commit distribuído. O teste físico anterior se refere a um protótipo antigo.

O monitor Windows foi adaptado dos arquivos MIT `SensorMonitor.cs` e `SensorRow.cs` do ResetExplode, usando LibreHardwareMonitor 0.9.6. Seu comportamento em hardware físico e permissões reais ainda precisa de validação. Não há instalação automática de drivers; alguns sensores podem exigir PawnIO ou privilégios e devem aparecer indisponíveis quando ausentes.

O inventário WMI, CPU e RAM, interface Avalonia, sensores e alertas, perfis informativos, exportação filtrada JSON/HTML, SQLite e backup estão implementados de forma parcial. A migração SQLite 1→2 cria backup prévio e valida integridade antes de migrar em transação; o CI anterior cobriu migração, banco desconhecido e versão futura. O backup e a exportação são testados com arquivos temporários, mas os diálogos nativos e fluxos interativos ainda não foram validados. As cópias automáticas de migração podem permanecer após falha; concorrência entre processos e recuperação de corrupção não foram validadas.

Compilar ou testar em máquina virtual não garante acesso a sensores em PCs físicos. O modo DEMO é identificado como ilustrativo. A tradução, inventário e cobertura de hardware não são completos. Benchmarks, stress, drivers, otimizações, ferramentas adicionais e histórico completo de sensores ficam para versões futuras. O instalador não é assinado digitalmente.

O pipeline Windows gera pasta self-contained, executável único, instalador por usuário, ZIP e hashes; requer CI verde e smoke de execução em runner antes de publicar. Consulte a release para status e artefatos efetivamente publicados.
