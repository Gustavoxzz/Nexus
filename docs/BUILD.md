# Compilação interna Windows x64

Usar checkout limpo em runner descartável Windows, SDK .NET 10, Windows SDK
com DXC, PowerShell 7, Python 3 e Inno Setup 6. Registrar versões e hashes do
ambiente e dos pacotes. Os jobs usam versões de ferramentas do runner e não
garantem binários idênticos bit a bit.

```powershell
git submodule update --init --recursive
python engines/upstream/verify.py
dotnet restore src/Nexus.Wpf/Nexus.Wpf.csproj -r win-x64
dotnet build src/Nexus.Wpf/Nexus.Wpf.csproj -c Release -r win-x64 --no-restore
dotnet test tests/Nexus.Wpf.Tests/Nexus.Wpf.Tests.csproj -c Release --filter FullyQualifiedName~Engine140Tests
dotnet publish src/Nexus.Wpf/Nexus.Wpf.csproj -c Release -r win-x64 --self-contained true -p:DebugType=none -warnaserror -o artifacts/wpf-win-x64
./packaging/wpf-package.ps1
```

Para a sequência completa usar .github/workflows/wpf-ci.yml em runner hospedado,
incluindo as pré-condições do teste de atualização. packaging/wpf-install-test.ps1
compila InstallGuard e packaging/wpf-setup.iss e instala somente no runner descartável.
Os motores nativos são validados separadamente por upstream-140.yml e native-engines.yml.

Para reproduzir o índice usar checkout de cada entrada de docs/compliance/sources.json
na revisão indicada, em uma pasta com o nome da chave sob um diretório externo,
exceto Rufus e Schneegans já em vendor. Rodar python compliance/inventory.py DIRETORIO.
Sem argumento só atualiza o SBOM. Os gitlinks não integram o ZIP automático de fontes.
Antes de distribuir, montar e testar um pacote de fontes com a árvore exata do Nexus,
fontes cobertas transitivas, modificações, scripts, instruções de instalação e
recomposição e licenças. Não incluir automaticamente drivers ou ferramentas dessas árvores.
