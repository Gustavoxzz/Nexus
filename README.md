# Nexus para Windows x64

Alpha privada para diagnóstico e monitoramento de computadores. A aplicação WPF usa C# e .NET 10 LTS e deriva do [ResetExplode v0.17](src/Nexus.Wpf/IMPORT.md). A branch de trabalho é `feat/wpf-reset-v017`.

## Executar

1. Consulte o [estado da validação](docs/PROJECT_STATUS.md) e abra a execução indicada do [Nexus WPF Windows x64](https://github.com/Gustavoxzz/Nexus/actions/workflows/wpf-ci.yml?query=branch%3Afeat%2Fwpf-reset-v017). Use uma conta com acesso ao repositório.
2. Em **Artifacts**, baixe **Nexus-Windows-x64.zip**. Compare o SHA-256 com o resumo da execução usando `Get-FileHash .\Nexus-Windows-x64.zip -Algorithm SHA256`.
3. Extraia todo o conteúdo em uma pasta nova. Abra **Nexus.exe** como usuário comum, mantendo DLLs, recursos e licenças no lugar. O .NET já está incluído. A Alpha não tem assinatura digital. Mantenha as proteções do Windows ativas.
4. Siga o [roteiro de validação física](docs/PROJECT_STATUS.md#teste-em-hardware-físico). Comece pelas leituras passivas.

O aplicativo guarda preferências e histórico em `%APPDATA%\Nexus\Wpf\settings.json`. A chave opcional da API usa DPAPI do usuário. Relatórios HTML e JSON podem identificar a máquina. Revise-os antes de compartilhar. O acesso a sensores depende do equipamento, de permissões e de drivers existentes. A janela oferece elevação opcional e ações que alteram o sistema. Consulte [segurança](SECURITY.md).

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
