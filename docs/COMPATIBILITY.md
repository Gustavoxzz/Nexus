> **Histórico anterior à estabilização WPF.** Para a implementação e os critérios de entrega atuais consulte [PROJECT_STATUS.md](PROJECT_STATUS.md) e [ROADMAP.md](ROADMAP.md).

# Matriz provisória

| Recurso | Windows x64 | Windows x86 | Linux x64 |
|---|---|---|---|
| Build self-contained | CI passou | CI passou | CI passou |
| CPU e memória | API implementada; teste de memória no CI | Processo x86 em runner x64, testes passaram | procfs e CPU por processador lógico; testes em runner |
| Inventário | WMI parcial; CI em VM | WMI compilado; execução pendente | DMI, procfs, PCI/sysfs e volumes parciais; CI em VM |
| Temperatura | Não suportado nesta versão | Não suportado nesta versão | hwmon quando disponível; hardware real pendente |
| GPU/VRAM em tempo real | Não implementado | Não implementado | DRM sysfs quando exposto; teste em hardware pendente |
| SQLite e configurações | Testes em runner x64 | Testes em processo x86 num SO x64 | Testes em runner x64 |
| Interface atual e acessibilidade | Navegação headless; hardware real pendente | Navegação headless em processo x86; SO 32 bits pendente | Navegação e prévia headless; desktop real pendente |
| Instalador | Planejado | Planejado | AppImage planejado |

Compilação e dados de VM não comprovam paridade, instalação ou compatibilidade de hardware real. Windows 10 depende das edições e versões ainda suportadas pela Microsoft/.NET 10; verificar antes de release. Linux depende de bibliotecas gráficas e sessão compatíveis com Avalonia.
