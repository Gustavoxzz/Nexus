# Metadados de licenças das dependências do aplicativo

Consulta ao catálogo NuGet em 2026-12-22; entrada a partir de `src/Nexus.App/packages.lock.json` com grupos dos três RIDs. O hash SHA-256 desse lockfile é `d030287a1e03d85c699f7ff33daa959e91c83bc829542a3267b8297a064c1258`. A tabela lista o grafo de pacotes, que pode incluir ativos não distribuídos em um RID específico. Não é SBOM nem substitui a revisão de avisos e código nativo embarcado.

| Pacote | Versão | Licença declarada no catálogo |
|---|---|---|
| [Avalonia](https://www.nuget.org/packages/Avalonia/12.2.2) | 12.2.2 | MIT |
| [Avalonia.Angle.Windows.Natives](https://www.nuget.org/packages/Avalonia.Angle.Windows.Natives/2.1.27548.20260419) | 2.1.27548.20260419 | Arquivo LICENSE no pacote; termos de redistribuição requerem aviso |
| [Avalonia.BuildServices](https://www.nuget.org/packages/Avalonia.BuildServices/12.0.0) | 12.0.0 | MIT |
| [Avalonia.Desktop](https://www.nuget.org/packages/Avalonia.Desktop/12.2.2) | 12.2.2 | MIT |
| [Avalonia.FreeDesktop](https://www.nuget.org/packages/Avalonia.FreeDesktop/12.2.2) | 12.2.2 | MIT |
| [Avalonia.FreeDesktop.AtSpi](https://www.nuget.org/packages/Avalonia.FreeDesktop.AtSpi/12.2.2) | 12.2.2 | MIT |
| [Avalonia.HarfBuzz](https://www.nuget.org/packages/Avalonia.HarfBuzz/12.2.2) | 12.2.2 | MIT |
| [Avalonia.Native](https://www.nuget.org/packages/Avalonia.Native/12.2.2) | 12.2.2 | MIT |
| [Avalonia.Remote.Protocol](https://www.nuget.org/packages/Avalonia.Remote.Protocol/12.2.2) | 12.2.2 | MIT |
| [Avalonia.Skia](https://www.nuget.org/packages/Avalonia.Skia/12.2.2) | 12.2.2 | MIT |
| [Avalonia.Themes.Fluent](https://www.nuget.org/packages/Avalonia.Themes.Fluent/12.2.2) | 12.2.2 | MIT |
| [Avalonia.Win32](https://www.nuget.org/packages/Avalonia.Win32/12.2.2) | 12.2.2 | MIT |
| [Avalonia.X11](https://www.nuget.org/packages/Avalonia.X11/12.2.2) | 12.2.2 | MIT |
| [HarfBuzzSharp](https://www.nuget.org/packages/HarfBuzzSharp/8.3.1.3) | 8.3.1.3 | MIT |
| [HarfBuzzSharp.NativeAssets.Linux](https://www.nuget.org/packages/HarfBuzzSharp.NativeAssets.Linux/8.3.1.3) | 8.3.1.3 | MIT |
| [HarfBuzzSharp.NativeAssets.macOS](https://www.nuget.org/packages/HarfBuzzSharp.NativeAssets.macOS/8.3.1.3) | 8.3.1.3 | MIT |
| [HarfBuzzSharp.NativeAssets.WebAssembly](https://www.nuget.org/packages/HarfBuzzSharp.NativeAssets.WebAssembly/8.3.1.3) | 8.3.1.3 | MIT |
| [HarfBuzzSharp.NativeAssets.Win32](https://www.nuget.org/packages/HarfBuzzSharp.NativeAssets.Win32/8.3.1.3) | 8.3.1.3 | MIT |
| [MicroCom.Runtime](https://www.nuget.org/packages/MicroCom.Runtime/0.11.7) | 0.11.7 | MIT |
| [Microsoft.Data.Sqlite](https://www.nuget.org/packages/Microsoft.Data.Sqlite/10.0.16) | 10.0.16 | MIT |
| [Microsoft.Data.Sqlite.Core](https://www.nuget.org/packages/Microsoft.Data.Sqlite.Core/10.0.16) | 10.0.16 | MIT |
| [SkiaSharp](https://www.nuget.org/packages/SkiaSharp/3.119.4) | 3.119.4 | MIT |
| [SkiaSharp.NativeAssets.Linux](https://www.nuget.org/packages/SkiaSharp.NativeAssets.Linux/3.119.4) | 3.119.4 | MIT |
| [SkiaSharp.NativeAssets.macOS](https://www.nuget.org/packages/SkiaSharp.NativeAssets.macOS/3.119.4) | 3.119.4 | MIT |
| [SkiaSharp.NativeAssets.WebAssembly](https://www.nuget.org/packages/SkiaSharp.NativeAssets.WebAssembly/3.119.4) | 3.119.4 | MIT |
| [SkiaSharp.NativeAssets.Win32](https://www.nuget.org/packages/SkiaSharp.NativeAssets.Win32/3.119.4) | 3.119.4 | MIT |
| [SQLitePCLRaw.bundle_e_sqlite3](https://www.nuget.org/packages/SQLitePCLRaw.bundle_e_sqlite3/2.1.14) | 2.1.14 | Apache-2.0 |
| [SQLitePCLRaw.core](https://www.nuget.org/packages/SQLitePCLRaw.core/2.1.14) | 2.1.14 | Apache-2.0 |
| [SQLitePCLRaw.lib.e_sqlite3](https://www.nuget.org/packages/SQLitePCLRaw.lib.e_sqlite3/2.1.14) | 2.1.14 | Apache-2.0 |
| [SQLitePCLRaw.provider.e_sqlite3](https://www.nuget.org/packages/SQLitePCLRaw.provider.e_sqlite3/2.1.14) | 2.1.14 | Apache-2.0 |
| [System.CodeDom](https://www.nuget.org/packages/System.CodeDom/10.0.16) | 10.0.16 | MIT |
| [System.Management](https://www.nuget.org/packages/System.Management/10.0.16) | 10.0.16 | MIT |
| [Tmds.DBus.Protocol](https://www.nuget.org/packages/Tmds.DBus.Protocol/0.94.1) | 0.94.1 | MIT |

O pacote ANGLE declara `license type="file"` e contém arquivo LICENSE com termos de redistribuição em fonte e binário; o aviso precisa acompanhar os binários. As expressões MIT e Apache-2.0 são metadados dos pacotes; HarfBuzz, Skia, SQLite, ANGLE e outros ativos nativos podem conter avisos adicionais. Antes de release: gerar SBOM por RID, revisar o conteúdo efetivamente distribuído e incluir todos os textos e avisos requeridos. Dependências exclusivas de teste não constam desta tabela.
