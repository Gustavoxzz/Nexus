> **Histórico anterior à estabilização WPF.** Para a implementação e os critérios de entrega atuais consulte [PROJECT_STATUS.md](PROJECT_STATUS.md) e [ROADMAP.md](ROADMAP.md).

# Plano e evidências de validação

No commit `f4a9f40`, [CI 51051998426](https://github.com/Gustavoxzz/Nexus/actions/runs/51051998426) passou com restauração bloqueada: 33 testes de serviços e 3 headless em cada runner Windows x64, Windows x86 (processo 32 bits num SO 64 bits) e Ubuntu x64. A leitura per-core de `/proc/stat` usou duas amostras reais no runner Linux. Os três `dotnet publish` self-contained passaram; os binários não são instaladores.

Os testes incluem parsing, limites, falta de dados, obsolescência, retenção/reabertura e backup de SQLite, exportação JSON/HTML em arquivo temporário e filtro de identificação, idioma, navegação, favoritos, perfis e alerta com histerese em interface simulada. A verificação NuGet no CI não reportou pacotes vulneráveis nas fontes consultadas; é um retrato temporal. O restore habilita auditoria transitiva e trata avisos como erros, mas isso não substitui revisão de licenças, fontes e código nativo.

A prévia gerada pelo Avalonia Headless usou dados DEMO; não comprova funcionamento de seletor nativo, aparência em desktop real, acessibilidade, instalação ou hardware específico. Pendente: exportação/backup pelo diálogo, variantes de permissões, sensores com/sem hardware e plataformas reais mediante aprovação, acessibilidade, recuperação de dados, arquitetura/instalação/desinstalação dos pacotes e smoke tests dos três instaladores.
