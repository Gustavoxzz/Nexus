# Atribuições da aplicação WPF

A base C# e XAML do [ResetExplode v0.17](https://github.com/GustavoReset/ResetExplode/tree/d5df989fac07141c17aaa3262bddab2ac196cd29) é de Gustavo (GustavoReset), copyright 2026, sob [MIT](licenses/ResetExplode-MIT.txt).

O pacote preserva [avisos](licenses) e metadados NuGet. Veja `licenses/NuGet.csv` para as versões resolvidas e referências aos repositórios de origem. A lista inclui dependências transitivas da restauração e pode exceder os ativos efetivamente carregados no Windows.

- [LibreHardwareMonitor 0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/v0.9.6), sem alterações, MPL 2.0. Os [módulos PawnIO 0.2.2](https://github.com/namazso/PawnIO.Modules/tree/e12a858d952461ee2e919897cacbff7f905fe370) têm avisos LGPL 2.1. O driver PawnIO é separado.
- DiskInfoToolkit, RAMSPDToolkit-NDD e BlackSharp.Core usam MPL 2.0. HidSharp inclui a licença Apache 2.0.
- Os componentes gerenciados TraceEvent, Vortice e SharpGen usam MIT. O pacote [Mono.Posix.NETStandard 1.0.0](https://www.nuget.org/packages/Mono.Posix.NETStandard/1.0.0) referencia [a licença da biblioteca de classes](https://go.microsoft.com/fwlink/?linkid=869050). O aviso MIT está em [Mono.Posix-MIT.txt](licenses/Mono.Posix-MIT.txt).
- O Windows SDK compila o shader HLSL derivado da base MIT durante o build. Apenas o shader DXIL resultante é incorporado. O CI exclui dxcompiler.dll, dxil.dll, auxiliares nativos de depuração do TraceEvent, drivers seriais, NVML e SDK Corsair.

Esses avisos não definem uma licença própria para o Nexus.

## Windows Enhancement

O README e a licença do Winhance enviado pelo proprietário foram consultados como referência funcional. A licença PolyForm Shield 1.0.0 não é a licença do Nexus. Não foram incorporados fontes, imagens, scripts ou outros arquivos do Winhance. As integrações utilizam componentes do Windows já disponíveis. O WinGet e os pacotes do seu catálogo não são redistribuídos pelo instalador. A ferramenta de compilação Inno Setup é utilizada no runner sob os [termos do fornecedor](https://jrsoftware.org/files/is/license.txt). O assistente de instalação contém o mecanismo de setup do Inno Setup.

## Catálogo 1.2.0

Nomes e identificadores foram conferidos no índice da fonte comunitária WinGet da Microsoft. A distribuição 1.2.0 não incluía aplicativos, logotipos de fabricantes ou instaladores externos. As licenças e os termos de cada produto continuam aplicáveis. A consulta ao índice não equivale a auditoria dos respectivos pacotes. Não foram adicionadas bibliotecas NuGet neste ciclo.

## Recursos gráficos da 1.2.2

Os [21 vetores identificados por ID](LOGOS.md) incluem Font Awesome Free 6.7.2, © 2024 Fonticons, Inc. sob CC BY 4.0, e quatro ícones do Simple Icons 16.41.0 com licenças individuais. [Atribuições, fontes e licenças](licenses/Nexus-Icons.txt) acompanham o instalador. A exibição altera escala e cor. As marcas identificam os produtos de seus titulares. Não existe indicação de patrocínio ou parceria. Nenhum executável desses aplicativos acompanha a distribuição.

## Incorporação integral em laboratório

A revisão atual mantém o Rufus v4.16 e o UnattendGenerator como [projetos independentes](UPSTREAM_140.md). Consulte a [auditoria dos componentes, licenças e restrições de distribuição](UPSTREAM_LICENSES.md). A referência a outro commit nativo abaixo pertence ao ensaio de leitura anterior.

## Windows Deployment no checkpoint anterior

[UnattendGenerator](https://github.com/cschneegans/unattend-generator/tree/cd033fc466bf3ba68c0799eda70796cbb4b7114d) · Copyright (c) 2024-2026 Christoph Schneegans. [MIT integral](licenses/Schneegans-MIT.txt) incluída na distribuição. Projeto original em vendor/Schneegans, incluindo modificadores, recursos e scripts. Newtonsoft.Json 13.0.4, MIT, James Newton-King, incluído no inventário NuGet do instalador. O submódulo não inclui a aplicação web, cuja licença não foi presumida. Optional.json é o subconjunto adaptado para Debloat. A interface, as escolhas de segurança, a fila e os complementos de XML são do Nexus.

[Rufus](https://github.com/pbatard/rufus/tree/2d3f2ddb06b140c6002cd899bbd63ebe9a1c4cfe) · Pete Batard e demais titulares indicados em cada fonte. [GPL v3](RUFUS_GPL-3.0.txt) ou posterior conforme cabeçalhos. As adaptações nativas em engines/rufus-lab foram introduzidas em 29/12/2026 e se destinam ao laboratório. A compilação aplica o patch ao checkout íntegro e conserva avisos, incluindo os titulares de hash.c, ms-sys, libcdio, bled e demais componentes. Não há oferta de binário Rufus no instalador nem nos artefatos.

[UEFI:NTFS](https://github.com/pbatard/uefi-ntfs/tree/3d4316490dda4f5900415c1f1b3ad732ed0dba16) · Copyright © 2014–2025 Pete Batard, com partes de rEFInd © 2012–2016 Roderick W. Smith. GPL v2 ou posterior segundo boot.c. O loader e gnu-efi foram compilados no laboratório. Drivers EFI e binários assinados têm procedência e termos próprios. Nenhum deles é distribuído.

A revisão de fontes e dependências nativas permanece parcial. Um processo separado não elimina obrigações da GPL. Antes de distribuir, determinar a licença do conjunto, atender à oferta de fonte correspondente com patches e ferramentas de compilação e conferir cada recurso redistribuído. Ver [relatório](INTEGRATION_140.md).

A árvore não define licença geral para o código próprio. Decisão reservada ao proprietário. Alternativas incluem licença proprietária explícita, MIT para código próprio ou GPLv3 se houver intenção de distribuir derivados GPL com fonte correspondente e revisão de todas as dependências. A visibilidade pública não concede por si só uma licença geral. Não houve incorporação de Rufus, drivers ou binários UEFI:NTFS.
