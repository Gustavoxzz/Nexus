# Matriz provisória

| Recurso | Windows x64 | Windows x86 | Linux x64 |
|---|---|---|---|
| Build self-contained | CI passou | CI passou | CI passou |
| CPU e memória | API implementada; teste de memória no CI | Build, execução pendente | procfs; teste de memória no CI |
| Inventário | WMI parcial; CI em VM | WMI compilado; execução pendente | DMI, procfs, PCI/sysfs e volumes parciais; CI em VM |
| Temperatura | Não suportado nesta versão | Não suportado nesta versão | hwmon quando disponível; hardware real pendente |
| GPU/VRAM em tempo real | Não implementado | Não implementado | DRM sysfs quando exposto; teste em hardware pendente |
| SQLite e configurações | Testes em runner x64 | Build; execução x86 pendente | Testes em runner x64 |
| Interface atual e acessibilidade | Testes de navegação em preparação; hardware real pendente | Execução pendente | Testes de navegação em preparação; desktop real pendente |
| Instalador | Planejado | Planejado | AppImage planejado |

Compilação e dados de VM não comprovam paridade, instalação ou compatibilidade de hardware real. Windows 10 depende das edições e versões ainda suportadas pela Microsoft/.NET 10; verificar antes de release. Linux depende de bibliotecas gráficas e sessão compatíveis com Avalonia.
