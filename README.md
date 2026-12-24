<div align="center">

# N E X U S

**Monitoramento, diagnóstico e gerenciamento de hardware para Windows.**

![Version](https://img.shields.io/badge/release-1.2.4-2563eb?style=flat-square)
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

## Versão estável 1.2.4 · Updater Hotfix

Criado e desenvolvido por Gustavo Stelzer

Em **Windows → Atualizações → Configurar autenticação**, valide e salve a credencial no cofre do perfil Windows. O Nexus exibe as versões, a data, as notas, o tamanho, a conexão, o acesso e o progresso. [Guia de atualização e diagnóstico](https://github.com/Gustavoxzz/Nexus/blob/main/docs/UPDATER.md).

### Nexus Boost

Abra **Otimização → Nexus Boost** para consultar a RAM, escolher aplicativos em segundo plano e reduzir a memória residente sem encerrá-los. Analise temporários antes de confirmar exclusões. Para jogos, autorize uma sessão por vez e confira as mudanças reversíveis no histórico.

[Operações, limites e compatibilidade](docs/BOOST.md) · [Validação sem carga](docs/BOOST.md#validação-sem-carga)

A seleção de GPU por jogo, HAGS, capturas, Modo de Jogo e P2P abrem as telas oficiais do Windows. Sem perfil Unreal validado. DNS apenas para consulta. A redução de RAM é temporária e pode aumentar falhas de página. A exclusão de arquivos é definitiva. Energia e prioridades podem afetar temperatura ou autonomia. Sem garantia de ganho de FPS ou ping.

A **pré-verificação** mostra as exigências da seleção e permite copiar o diagnóstico sem iniciar carga. CPU e RAM usam a proteção da CPU. O teste gráfico exige leitura própria associada ao adaptador selecionado. O teste combinado verifica ambas.

O [catálogo de imagens](docs/LOGOS.md) informa a origem dos 21 vetores licenciados e as limitações por ID. O **Software Center** reúne 96 aplicativos em 12 categorias, favoritos, listas JSON e pesquisa na fonte WinGet. A fila de desinstalação é limitada a 47 IDs após verificação local. Resultados online fora do catálogo ficam disponíveis para consulta.

Em **Sensores → Diagnóstico CPU**, consulte o serviço PawnIO, a versão e o caminho registrado, o acesso ao dispositivo e as leituras. Copie o relatório sem iniciar uma carga.

**[Instalar Nexus 1.2.4 x64](https://github.com/Gustavoxzz/Nexus/releases/download/v1.2.4/Nexus-Setup-1.2.4-x64.exe)** · [Notas e SHA-256](https://github.com/Gustavoxzz/Nexus/releases/tag/v1.2.4) · [Validação Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/51606320663)

O dashboard oferece cinco atalhos. Temporários abre a área de otimização com a análise de arquivos. Inicialização abre a lista de aplicativos de inicialização. Atualizações e Debloat abrem as respectivas abas do Nexus. Restauração abre a central de recuperação. Nenhum atalho apaga arquivos, altera a inicialização, instala atualizações ou restaura o sistema automaticamente.

Abra **Windows** para consultar o inventário de aplicativos e componentes, simular remoções limitadas, consultar o catálogo WinGet, revisar preferências e acompanhar as operações da central. Os perfis do Debloat apenas selecionam itens. Em Privacidade e Personalização, os ajustes compatíveis têm prévia e histórico. As ferramentas externas continuam identificadas no guia. Consulte o [guia de recursos e limites](docs/WINDOWS_ENHANCEMENT.md).

Capturas do aplicativo instalado no runner Windows · versão 1.2.2

![Software Center em cards](docs/images/nexus-software-1.2.2.png)

![Cards no tema claro](docs/images/nexus-software-light-1.2.2.png)

![Nexus em execução no runner Windows](docs/images/nexus-1.2.2.png)

![Inventário da área Windows no runner](docs/images/nexus-windows-1.2.2.png)

O [CI da versão](https://github.com/Gustavoxzz/Nexus/actions/runs/51606320663) aprovou 239 testes e verificou 22 páginas e 8 abas no Windows. A [versão portátil 1.0.0](https://github.com/Gustavoxzz/Nexus/releases/tag/v1.0.0) continua disponível.

## Instalação

1. Acesse as [releases privadas](https://github.com/Gustavoxzz/Nexus/releases) com uma conta autorizada e baixe o EXE e o SHA-256.
2. Confira a soma, feche o Nexus e execute o instalador. O destino padrão é `C:\Nexus`. O .NET 10 está incluído.
3. Abra o atalho **Nexus** como usuário comum. Se já usa o pacote portátil 1.0.0, mantenha-o em outra pasta para preservar a versão anterior.

```powershell
Get-FileHash .\Nexus-Setup-1.2.4-x64.exe -Algorithm SHA256
```

> O instalador e o executável não possuem assinatura digital. Mantenha as proteções do Windows ativas. Sensores e operações avançadas dependem de hardware, permissões e drivers compatíveis.

[Instalação, atualização privada e desinstalação](docs/INSTALLATION.md) · [Resultados da 1.2.4](docs/RELEASE_1.2.4.md) · [Checklist físico](docs/SENSORES.md)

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

O [workflow WPF](.github/workflows/wpf-ci.yml) verifica licenças, empacota a pasta, confere os arquivos extraídos e testa a instalação, navegação, atualização e desinstalação antes de disponibilizar o EXE. A publicação local simples não contém todos os avisos exigidos para distribuição. O [roadmap](docs/ROADMAP.md) registra os próximos passos.

---

<div align="center">

**Nexus · Windows x64 · Desenvolvimento contínuo**

</div>
