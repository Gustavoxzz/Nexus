<div align="center">

# N E X U S

**Monitoramento, diagnóstico e gerenciamento de hardware para Windows.**

![Version](https://img.shields.io/badge/release-1.0.0-2563eb?style=flat-square)
![Platform](https://img.shields.io/badge/Windows-x64-0078D4?style=flat-square)
![Framework](https://img.shields.io/badge/.NET-10%20LTS-512BD4?style=flat-square)
![UI](https://img.shields.io/badge/UI-WPF-334155?style=flat-square)
![Visibility](https://img.shields.io/badge/repositório-privado-64748b?style=flat-square)

**[📥 Downloads e releases](https://github.com/Gustavoxzz/Nexus/releases) · [GitHub Actions](https://github.com/Gustavoxzz/Nexus/actions) · [Roadmap](docs/ROADMAP.md)**

</div>

---

## Visão geral

O Nexus reúne informações do computador em uma interface integrada, com foco em Windows x64, monitoramento e diagnóstico.

| Área | Funcionalidades |
| --- | --- |
| Hardware | Inventário de CPU, GPU, RAM e armazenamento |
| Monitoramento | Utilização, temperaturas e gráficos |
| Diagnóstico | Informações de saúde e ferramentas de análise |
| Interface | Dashboard, temas, favoritos e busca |
| Relatórios | Exportação de informações e configurações persistentes |

## Versão 1.0.0

Primeira versão estável publicada, conforme registro de entrega do projeto. O relatório de entrega informa 100 testes automatizados aprovados e navegação por 21 páginas no runner Windows. A validação física da nova interface e de operações avançadas permanece pendente; aprovação automatizada não equivale a homologação completa.

## Instalação

1. Acesse as [releases privadas](https://github.com/Gustavoxzz/Nexus/releases) com uma conta autorizada.
2. Baixe o pacote Windows x64 da versão desejada e compare o SHA-256 com o valor publicado na respectiva entrega.
3. Extraia todo o ZIP em uma pasta nova.
4. Execute **Nexus.exe** como usuário comum. O runtime .NET está incluído.

```powershell
Get-FileHash .\Nexus-Windows-x64.zip -Algorithm SHA256
```

> O executável 1.0.0 não possui assinatura digital. Mantenha as proteções do Windows ativas. Sensores e operações avançadas dependem de hardware, permissões e drivers compatíveis.

## Próxima versão · 1.1.0

Planejamento: **Windows Enhancement Update**. Prioridade para debloat seguro, simulação, backup e reversão; gerenciamento de software, privacidade, otimização e personalização serão avaliados incrementalmente. Essas funcionalidades são planejadas, não entregues. Consulte o [roadmap](docs/ROADMAP.md).

## Documentação

| Documento | Conteúdo |
| --- | --- |
| [Estado do projeto](docs/PROJECT_STATUS.md) | Histórico técnico e evidências de validação |
| [Roadmap](docs/ROADMAP.md) | Prioridades e próximos passos |
| [Segurança](SECURITY.md) | Cuidados com operações e permissões |
| [Avisos de terceiros](docs/THIRD_PARTY_NOTICES.md) | Dependências e atribuições |

As preferências são armazenadas em `%APPDATA%\Nexus\Wpf\settings.json`. A chave opcional da API utiliza DPAPI. Revise relatórios antes de compartilhar, pois podem identificar a máquina.

## Desenvolvimento em Windows

Com o SDK .NET 10, na raiz do repositório, use PowerShell.

```powershell
dotnet restore src/Nexus.Wpf/Nexus.Wpf.csproj -r win-x64 -warnaserror
dotnet build src/Nexus.Wpf/Nexus.Wpf.csproj -c Release -r win-x64 --no-restore -warnaserror
dotnet test tests/Nexus.Wpf.Tests/Nexus.Wpf.Tests.csproj -c Release
dotnet publish src/Nexus.Wpf/Nexus.Wpf.csproj -c Release -r win-x64 --self-contained true -p:DebugType=none -o artifacts/wpf-win-x64
```

O [workflow WPF](.github/workflows/wpf-ci.yml) verifica licenças, empacota a pasta, confere os arquivos extraídos e testa a navegação antes de disponibilizar o ZIP. A publicação local simples não contém todos os avisos exigidos para distribuição. O [roadmap](docs/ROADMAP.md) registra os próximos passos.

## Créditos

Base ResetExplode v0.17, copyright 2026 Gustavo (GustavoReset), [licença MIT](docs/licenses/ResetExplode-MIT.txt). O código e o XAML adaptados preservam o namespace original. Consulte [avisos de terceiros](docs/THIRD_PARTY_NOTICES.md) e a pasta `licenses` do ZIP. A versão anterior permanece em `backup/avalonia-v0.2.0-alpha.1`.


---

<div align="center">

**Nexus · Windows x64 · Desenvolvimento contínuo**

</div>
