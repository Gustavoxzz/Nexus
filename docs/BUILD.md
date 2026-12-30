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

## Reconstrução e conferência

Executar `.github/workflows/source-check.yml` em Windows x64 descartável. O fluxo usa os commits de `docs/compliance/sources.json` e o compilador Pawn fixado em `compliance/rebuild.py`. O compilador temporário omite o recurso pawncc.rc ausente. O utilitário de compressão do DiskInfoToolkit é compilado para .NET 10 e RAMSPDToolkit usa Release_NDD. Os arquivos dessas árvores são lidos do Git antes dos ajustes na cópia de trabalho.

`python compliance/source_kit.py DIRETORIO CAMINHO_NOVO.tar` usa os diretórios dos quatro projetos MPL e PawnIO.Modules nas respectivas revisões e submódulo Schneegans. O índice registra os SHA-256 e exclusões. O pacote é para revisão interna. O restore requer NuGet. Os módulos assinados vêm do pacote LibreHardwareMonitorLib e não são substituídos pelo resultado da compilação local. O teste de recomposição substitui DLLs na pasta de teste e verifica as políticas térmicas. Não executa drivers. O instalador não inclui o componente nativo de laboratório. Para esse componente consultar separadamente native-engines.yml, engines/rufus-lab e UPSTREAM_LICENSES.md.

`compliance/origins.py` compara os 111 arquivos de pacote restaurados ao inventário em docs/compliance/origins.json. Preservar a distinção entre SHA-512 do arquivo e contentHash do restore. Uma atualização exige revisão dos bytes, licenças, mudanças e avisos antes de renovar o inventário. O SBOM instalado mede também os binários da publicação, sem tentar calcular um hash recursivo dele próprio.

O teste de instalação usa [Inno Setup 6.7.1](https://github.com/jrsoftware/issrc/releases/tag/is-6_7_1) em modo portátil no diretório temporário exclusivo do runner hospedado. Confere o SHA-256 da distribuição oficial antes da execução, compara a licença instalada à cópia do projeto e registra o hash de ISCC.exe. Não usa o compilador global do runner nem inclui o instalador do compilador no produto.
