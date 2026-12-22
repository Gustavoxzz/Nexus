# Estado do projeto

## Migração Windows x64 em validação

A próxima Alpha incorpora código de inventário, catálogo GPU e saúde de discos do ResetExplode, além do monitor de sensores já adaptado. Os limites e módulos pendentes estão em [PARITY_MATRIX.md](PARITY_MATRIX.md). Os dados do catálogo são referência, não medição; saúde de disco pode ser desconhecida quando não há correlação segura. O redesign introduz menu por categorias, filtros e gráfico em memória. Consulte o CI e a release para os resultados do commit distribuído; não há alegação de paridade nem de teste físico da nova interface.

## Alpha Windows x64 anterior

A [v0.1.0-alpha.1](https://github.com/Gustavoxzz/Nexus/releases/tag/v0.1.0-alpha.1) distribui o commit `1a04abb` para Windows x64. O [CI](https://github.com/Gustavoxzz/Nexus/actions/runs/51105424751) passou com 41 testes de serviços, 3 testes headless de interface e build self-contained; a consulta NuGet não apontou pacotes vulneráveis nas fontes utilizadas. O [pipeline de pacote](https://github.com/Gustavoxzz/Nexus/actions/runs/51105419382) passou com verificação de abertura da janela da pasta publicada, do portátil isolado e da instalação por usuário em runner Windows. Os hashes dos cinco arquivos foram comparados com os digests do GitHub. Essas verificações não comprovam funcionamento em hardware físico específico. O teste físico anterior se refere a um protótipo antigo.

O monitor Windows foi adaptado dos arquivos MIT `SensorMonitor.cs` e `SensorRow.cs` do ResetExplode, usando LibreHardwareMonitor 0.9.6. Seu comportamento em hardware físico e permissões reais ainda precisa de validação. Não há instalação automática de drivers; alguns sensores podem exigir PawnIO ou privilégios e devem aparecer indisponíveis quando ausentes.

O inventário WMI, CPU e RAM, interface Avalonia, sensores e alertas, perfis informativos, exportação filtrada JSON/HTML, SQLite e backup estão implementados de forma parcial. A migração SQLite 1→2 cria backup prévio e valida integridade antes de migrar em transação; o CI anterior cobriu migração, banco desconhecido e versão futura. O backup e a exportação são testados com arquivos temporários, mas os diálogos nativos e fluxos interativos ainda não foram validados. As cópias automáticas de migração podem permanecer após falha; concorrência entre processos e recuperação de corrupção não foram validadas.

Compilar ou testar em máquina virtual não garante acesso a sensores em PCs físicos. O modo DEMO é identificado como ilustrativo. A tradução, inventário e cobertura de hardware não são completos. Benchmarks, stress, drivers, otimizações, ferramentas adicionais e histórico completo de sensores ficam para versões futuras. O instalador não é assinado digitalmente.

A release contém instalador por usuário, executável único portátil, ZIP completo, avisos de licenças e hashes. O repositório continua privado; o download exige conta com acesso. Windows x86 e Linux permanecem no roadmap.
