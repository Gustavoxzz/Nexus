# Changelog

## 0.3.0-alpha.1 — em desenvolvimento

- Base WPF do ResetExplode v0.17 importada, com as correções do ZIP e identidade Nexus.
- Diretório de configurações próprio, elevação opcional, confirmação para ações sensíveis e mitigação de sobrescritas.
- Drivers seriais de terceiros não são distribuídos enquanto licença e autenticidade não forem verificadas.

## 0.2.0-alpha.1

- Migração inicial dos coletores WMI e do catálogo GPU da base ResetExplode, com correções para incerteza e atribuição preservada.
- Nova paleta, menu por categorias, tabela de sensores com filtros e dashboard com gráfico de CPU/GPU e intervalos selecionáveis.
- Adaptação da leitura de saúde de discos, com associação conservadora e estado desconhecido quando faltam evidências.

## 0.1.0-alpha.1

- Prioridade Windows x64, com outras plataformas no roadmap.
- Adaptação do monitor LibreHardwareMonitor do ResetExplode para leituras de sensores; não instala drivers.
- Inventário WMI parcial, CPU/RAM, interface Avalonia, temas, perfis informativos e alertas.
- Exportação filtrada JSON/HTML, histórico SQLite, backup e migração com cópia prévia.
- Pipeline de build self-contained, aplicativo portátil, instalador por usuário e arquivos de integridade.

Versão Alpha: cobertura de sensores e inventário varia por hardware; benchmarks, stress e mudanças de sistema não estão implementados. Consulte docs/STATUS.md para o estado e limitações.
