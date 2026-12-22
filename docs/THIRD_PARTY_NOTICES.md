# Atribuições da aplicação WPF

A base C# e XAML do [ResetExplode v0.17](https://github.com/GustavoReset/ResetExplode/tree/d5df989fac07141c17aaa3262bddab2ac196cd29) é de Gustavo (GustavoReset), copyright 2026, sob [MIT](licenses/ResetExplode-MIT.txt).

O pacote preserva [avisos](licenses) e metadados NuGet. Veja `licenses/NuGet.csv` para as versões resolvidas e referências aos repositórios de origem. A lista inclui dependências transitivas da restauração e pode exceder os ativos efetivamente carregados no Windows.

- [LibreHardwareMonitor 0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/v0.9.6), sem alterações, MPL 2.0. Os [módulos PawnIO 0.1.6](https://github.com/namazso/PawnIO.Modules/tree/0.1.6) têm avisos LGPL 2.1. O driver PawnIO é separado.
- DiskInfoToolkit, RAMSPDToolkit-NDD e BlackSharp.Core usam MPL 2.0. HidSharp inclui a licença Apache 2.0.
- Os componentes gerenciados TraceEvent, Vortice e SharpGen usam MIT. O pacote [Mono.Posix.NETStandard 1.0.0](https://www.nuget.org/packages/Mono.Posix.NETStandard/1.0.0) referencia [a licença da biblioteca de classes](https://go.microsoft.com/fwlink/?linkid=869050). O aviso MIT está em [Mono.Posix-MIT.txt](licenses/Mono.Posix-MIT.txt).
- O compilador nativo de shaders DXC tem termos específicos de redistribuição em `Vortice.Dxc.Native 1.0.5/LICENSE-MS.txt`. A autorização aplicável a este pacote não foi demonstrada. O CI exclui seus binários, os auxiliares nativos de depuração do TraceEvent, drivers seriais, NVML e o SDK Corsair.

Esses avisos não definem uma licença própria para o Nexus.
