# Nexus

Nexus é um aplicativo desktop de observação e diagnóstico local. A versão Alpha prioriza Windows x64; x86 e Linux permanecem no roadmap. A [matriz de paridade](docs/PARITY_MATRIX.md) mostra o que já foi migrado do ResetExplode e o que ainda falta. Consulte [estado e limitações](docs/STATUS.md).

Inventário WMI parcial adaptado do ResetExplode, dados de referência de GPU identificados como catálogo, leitura parcial da saúde de discos, CPU e RAM, sensores disponíveis via LibreHardwareMonitor, temas, perfis informativos, alertas, histórico e exportação JSON/HTML. A cobertura depende do hardware e das permissões. Alguns sensores exigem PawnIO instalado separadamente; consulte o [projeto oficial PawnIO](https://github.com/namazso/PawnIO) e suas orientações antes de decidir instalá-lo. O Nexus não instala drivers nem solicita elevação. Recursos não disponíveis não são estimados.

Preferências e histórico ficam em SQLite no diretório de dados do usuário. Relatórios omitem nomes de dispositivos e caminhos, mas contagens, horários e valores ainda podem identificar indiretamente um equipamento. Revise antes de compartilhar. Perfis não alteram configurações do sistema.

O instalador é por usuário e o aplicativo é self-contained, sem necessidade de SDK ou runtime .NET separado. A distribuição Alpha não é assinada digitalmente. O ZIP contém os arquivos da aplicação e os avisos de licença; os avisos também acompanham o instalador e estão disponíveis separadamente para a versão portátil. A origem do código adaptado e as licenças ficam em [docs/licenses](docs/licenses) e [auditoria da referência](docs/REFERENCE_AUDIT.md). Os módulos PawnIO incluídos pela biblioteca são de [PawnIO.Modules 0.1.6](https://github.com/namazso/PawnIO.Modules/tree/0.1.6), sob LGPL-2.1; a biblioteca inalterada e seu código-fonte estão disponíveis em [LibreHardwareMonitor v0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/v0.9.6). O driver PawnIO não é distribuído ou instalado pelo Nexus.

## Desenvolvimento

O GitHub Actions usa SDK .NET 10 em Windows x64: `dotnet test tests/Nexus.Tests/Nexus.Tests.csproj -c Release`, `dotnet test tests/Nexus.UiTests/Nexus.UiTests.csproj -c Release` e `dotnet publish src/Nexus.App/Nexus.App.csproj -c Release -r win-x64 --self-contained true`. O pipeline de pacote também testa a inicialização dos executáveis publicados e instalados em um runner descartável. O smoke test não valida hardware físico nem interação manual.
