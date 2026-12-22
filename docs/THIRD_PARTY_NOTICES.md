# Dependências e avisos preliminares

- Avalonia Desktop e Fluent 12.2.2: projeto informa MIT, https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md.
- Microsoft.Data.Sqlite 10.0.16: projeto EF Core MIT, https://github.com/dotnet/efcore/blob/main/LICENSE.txt; SQLite e pacotes nativos transitivos requerem documentação própria.
- System.Management 10.0.16: componente .NET; verificar metadados e licença do pacote e os transitivos para cada runtime antes da distribuição.
- xUnit e Microsoft.NET.Test.Sdk são dependências de teste, não recursos do aplicativo.

A lista completa de dependências transitivas, SBOM, avisos de redistribuição e verificação de vulnerabilidades ainda precisa ser gerada e revisada por RID antes da release. Nenhum driver, SDK ou asset do ResetExplode foi incorporado.
