# Dependências e avisos preliminares

- Avalonia Desktop e Fluent 12.2.2: projeto informa MIT, https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md.
- Microsoft.Data.Sqlite 10.0.16: projeto EF Core MIT, https://github.com/dotnet/efcore/blob/main/LICENSE.txt; SQLite e pacotes nativos transitivos requerem documentação própria.
- System.Management 10.0.16: componente .NET; verificar metadados e licença do pacote e os transitivos para cada runtime antes da distribuição.
- xUnit e Microsoft.NET.Test.Sdk são dependências de teste, não recursos do aplicativo.

O [inventário de metadados de licença](DEPENDENCY_LICENSES.md) cobre o grafo travado do aplicativo, incluindo ANGLE. Não é SBOM nem identifica todos os avisos de ativos nativos; a revisão de redistribuição por RID e os textos de licença para distribuição ainda estão pendentes. Nenhum driver, SDK ou asset do ResetExplode foi incorporado.
