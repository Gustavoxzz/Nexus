# Auditoria do Nexus 1.3.0

Criado e desenvolvido por Gustavo Stelzer. Base publicada 1.2.4, desenvolvimento em `feat/foundation-quality-130` sobre `a08d059`. [Alterações](https://github.com/Gustavoxzz/Nexus/compare/v1.2.4...v1.3.0) · [Execução Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/52288234757)

## Alcance e exposição

O repositório já respondia publicamente no início desta revisão. Não houve alteração de visibilidade, reescrita de histórico ou exclusão de branches. A inspeção inicial cobriu 25 branches, 12 tags, 12 releases e busca por padrões em 147 commits e 983 objetos de conteúdo. Encontramos endereço de e-mail pessoal em 71 commits e contato em aviso de terceiros. A revisão não republica os endereços neste relatório. A remoção histórica exigiria autorização específica e não apagaria cópias externas.

Não encontramos indício de token conhecido, chave privada ou segredo literal nos padrões pesquisados. Busca textual não comprova ausência de segredos. Não houve perícia de cada binário histórico ou log expirado. Não publique diagnósticos contendo nomes de usuário, caminhos e números de série. O CI de validação usa leitura do conteúdo. A publicação separada identifica commit, tag, resultado e hashes dos artefatos. O aplicativo não recebe a credencial temporária de publicação do GitHub.

## Fluxos e evidências

| Área e arquivos em src/Nexus.Wpf | Causa ou risco e intervenção | Alcance da validação |
|---|---|---|
| MainWindow.Updates.cs, Enhancement/OfficialUpdates.cs, App.xaml.cs, packaging/wpf-setup.iss | A implementação privada dependia de credencial. Consulta pública, origem e tamanho restritos, digest, cancelamento, bloqueio do arquivo até abertura, parâmetro de reabertura e conferência da versão. Exclusão da credencial antiga por consentimento. | Cliente online, consulta na janela, instaladores reais e falhas controladas. A 1.2.4 original pode pedir login. Falta aceite interativo completo com UAC. |
| BoostPower.cs, BoostPanel.xaml.cs | O cabeçalho com parênteses de powercfg era interpretado como plano. Lista por GUID, inclui terceiros, releitura após ativação e reversão, divergência bloqueia sucesso. | Consulta real do GUID no runner. Troca, duplicação e restauração em provedor de teste. Confirmar ExitLag e Modern Standby em máquina autorizada. |
| BoostMemory.cs, BoostPanel.xaml | Lista desatualizada e ausência de resposta sem elegíveis. Nova seleção validada por identidade, tentativas consecutivas, diferença residente e disponível separadas. | Testes de lógica, negação e retorno zero. Não foi feita redução em aplicativos do usuário. |
| BoostStorage.cs, BoostPanel.xaml.cs | Resultado antigo após remoção. Nova análise, progresso limitado para evitar excesso de notificações, confirmação de shaders e Lixeira, validação de arquivos. | Diretórios de teste, cancelamento e arquivos bloqueados. Lixeira real e serviços não exercitados. |
| GamePreferences.cs, BoostDns.cs, BoostWindows.cs, BoostPower.cs | Game Boost tem entrada própria. Preferências por usuário, política P2P e DNS restrito. O histórico registra antes da escrita, relê e recusa desfazer sobre valores externos. | Controles, composição de preferências e recuperação lógica. Nem toda opção usa interruptor. Alterações de sistema e efeitos no jogo pendentes. HAGS via Windows. Unreal sem perfil comprovado. |
| FrameMonitor.cs, OverlaySensors.cs | A agregação por PID podia somar apresentações independentes. Pareamento por provedor e thread, filtro de falhas e teste, uma cadeia ativa do PID em primeiro plano. | Duas cadeias sintéticas a 222 FPS, repetições e pausas. Sem confirmação da causa exata no Siege. |
| GpuRtBench.cs, NexusRay.hlsl, packaging/wpf-shader.ps1 | DXC era exigido em runtime e excluído do pacote. Windows SDK compila cs_6_5 no build. DXIL incorporado, teste do dispositivo, suporte DXR 1.1 e pipeline antes da carga. | Compilação, recurso e assinatura de raiz. Falta execução em RTX e em adaptador incompatível. |
| StressPolicy.cs, SensorMonitor.cs, LoadGuard.cs | Regras existentes preservadas. CPU e RAM exigem CPU. GPU exige sensor próprio correspondente. CPU Package pode aparecer como referência para o par i5-10400T e UHD 630. | Cenários controlados, diagnóstico e pré-verificação sem carga. [Roteiro físico](SENSORES.md) com PawnIO 2.2.0 pendente. |
| MainWindow.xaml, AppSettings.cs, Enhancement/*.cs | Retiradas calculadora e previsões, preservando leituras e dados existentes. Campo protegido legado inativo. Catálogo e [21 vetores licenciados](LOGOS.md) mantidos. | Navegação, busca, favoritos, temas, catálogo, atalhos e persistência. Sem executar instalações externas, Debloat, controles administrativos, drivers ou encerramento de processos. |

## Interpretação do overlay

A unidade é uma chamada Present concluída com sucesso. A seleção compara atividade na mesma janela de um segundo. O FPS usa intervalos completos. Os baixos de 1% e 0,1% usam o inverso dos percentis 99 e 99,9 de frametime em até dez segundos, com pelo menos 100 e 1.000 intervalos. Não há fator fixo de correção. O visual original foi preservado.

A revisão consultou o [consumidor ETW do PresentMon](https://github.com/GameTechDev/PresentMon/blob/main/PresentData/PresentMonTraceConsumer.cpp). Compare mesma API, PID, swap chain e período. Não há rastreamento até a exibição física, discriminação confiável de Frame Generation ou garantia de inclusão de frames descartados. Comparar com PresentMon e contador nativo, com geração ligada e desligada, em sessão autorizada.

## Limites da revisão

Não se mediram CPU, RAM e GPU em uso prolongado nem se comprovou ausência de vazamentos. As filas de eventos têm limites e expiração. A liberação dos recursos gráficos e o tratamento de exceções foram revisados nos caminhos modificados. Verificar ciclos de abertura e fechamento, consumo ocioso e sob jogo, exportação CSV, restauração e logs sem dados pessoais em Windows cliente. Navegar não comprova cada efeito no sistema operacional.

## Ensaio de distribuição

A execução aprovada registrou 196 testes WPF, um teste online, 45 testes de núcleo e quatro de interface legada. A navegação abriu 21 páginas e oito abas. No catálogo do runner, seis ícones locais e 17 vetores complementaram 73 monogramas. As imagens de Steam e Battle.net foram verificadas nos cartões.

Na [execução anterior](https://github.com/Gustavoxzz/Nexus/actions/runs/52287649382), os testes passaram, mas o ensaio falhou na reinstalação da 1.2.4 com código 5 da proteção de diretório. A espera só pelo processo inicial permitia a continuação durante a limpeza do desinstalador. O script agora aguarda a árvore de processos e verifica o diretório sem apagar arquivos. Só a atualização com reabertura deixa o processo do Nexus em execução. A proteção do instalador permanece intacta.

## Inventário estático

Arquivos verificados por inventário, referências de eventos, busca de padrões ou compilação. O exame manual concentrou-se nos fluxos da tabela. A contagem de blocos catch vazios indica pontos para revisão, incluindo descarte e sondagens opcionais. Não representa bugs confirmados.

| Arquivo | Linhas | catch vazio |
|---|---:|---:|
| [.github/workflows/ci.yml](../.github/workflows/ci.yml) | 30 | — |
| [.github/workflows/package-windows.yml](../.github/workflows/package-windows.yml) | 63 | — |
| [.github/workflows/reference-wpf.yml](../.github/workflows/reference-wpf.yml) | 27 | — |
| [.github/workflows/refresh-locks.yml](../.github/workflows/refresh-locks.yml) | 20 | — |
| [.github/workflows/wpf-ci.yml](../.github/workflows/wpf-ci.yml) | 93 | — |
| [packaging/Nexus.iss](../packaging/Nexus.iss) | 24 | — |
| [packaging/collect-licenses.ps1](../packaging/collect-licenses.ps1) | 32 | — |
| [packaging/smoke.ps1](../packaging/smoke.ps1) | 16 | — |
| [packaging/wpf-guard.cs](../packaging/wpf-guard.cs) | 76 | 0 |
| [packaging/wpf-install-test.ps1](../packaging/wpf-install-test.ps1) | 71 | — |
| [packaging/wpf-navigation-smoke.ps1](../packaging/wpf-navigation-smoke.ps1) | 247 | — |
| [packaging/wpf-package.ps1](../packaging/wpf-package.ps1) | 87 | — |
| [packaging/wpf-setup.iss](../packaging/wpf-setup.iss) | 64 | — |
| [packaging/wpf-shader.ps1](../packaging/wpf-shader.ps1) | 9 | — |
| [src/Nexus.Wpf/App.xaml](../src/Nexus.Wpf/App.xaml) | 12 | — |
| [src/Nexus.Wpf/App.xaml.cs](../src/Nexus.Wpf/App.xaml.cs) | 69 | 2 |
| [src/Nexus.Wpf/AppInstaller.cs](../src/Nexus.Wpf/AppInstaller.cs) | 252 | 2 |
| [src/Nexus.Wpf/AppSettings.cs](../src/Nexus.Wpf/AppSettings.cs) | 143 | 0 |
| [src/Nexus.Wpf/BatteryInfo.cs](../src/Nexus.Wpf/BatteryInfo.cs) | 153 | 2 |
| [src/Nexus.Wpf/BenchRenderer.cs](../src/Nexus.Wpf/BenchRenderer.cs) | 344 | 0 |
| [src/Nexus.Wpf/BoostAdvanced.cs](../src/Nexus.Wpf/BoostAdvanced.cs) | 69 | 0 |
| [src/Nexus.Wpf/BoostDns.cs](../src/Nexus.Wpf/BoostDns.cs) | 52 | 0 |
| [src/Nexus.Wpf/BoostMemory.cs](../src/Nexus.Wpf/BoostMemory.cs) | 175 | 0 |
| [src/Nexus.Wpf/BoostPanel.xaml](../src/Nexus.Wpf/BoostPanel.xaml) | 166 | — |
| [src/Nexus.Wpf/BoostPanel.xaml.cs](../src/Nexus.Wpf/BoostPanel.xaml.cs) | 619 | 1 |
| [src/Nexus.Wpf/BoostPower.cs](../src/Nexus.Wpf/BoostPower.cs) | 201 | 0 |
| [src/Nexus.Wpf/BoostStorage.cs](../src/Nexus.Wpf/BoostStorage.cs) | 158 | 0 |
| [src/Nexus.Wpf/BoostWindows.cs](../src/Nexus.Wpf/BoostWindows.cs) | 83 | 1 |
| [src/Nexus.Wpf/BrandAssets.cs](../src/Nexus.Wpf/BrandAssets.cs) | 93 | 0 |
| [src/Nexus.Wpf/BrandIndex.cs](../src/Nexus.Wpf/BrandIndex.cs) | 30 | 0 |
| [src/Nexus.Wpf/CatalogView.cs](../src/Nexus.Wpf/CatalogView.cs) | 255 | 0 |
| [src/Nexus.Wpf/CorsairSdk.cs](../src/Nexus.Wpf/CorsairSdk.cs) | 266 | 1 |
| [src/Nexus.Wpf/CorsairSdkInstaller.cs](../src/Nexus.Wpf/CorsairSdkInstaller.cs) | 193 | 2 |
| [src/Nexus.Wpf/CpuDiagnostics.cs](../src/Nexus.Wpf/CpuDiagnostics.cs) | 140 | 0 |
| [src/Nexus.Wpf/DiagnosticsCenter.cs](../src/Nexus.Wpf/DiagnosticsCenter.cs) | 139 | 0 |
| [src/Nexus.Wpf/DiskBench.cs](../src/Nexus.Wpf/DiskBench.cs) | 167 | 1 |
| [src/Nexus.Wpf/DiskHealth.cs](../src/Nexus.Wpf/DiskHealth.cs) | 307 | 1 |
| [src/Nexus.Wpf/DiskSurfaceScan.cs](../src/Nexus.Wpf/DiskSurfaceScan.cs) | 105 | 0 |
| [src/Nexus.Wpf/DriveMap.cs](../src/Nexus.Wpf/DriveMap.cs) | 126 | 1 |
| [src/Nexus.Wpf/DriverManager.cs](../src/Nexus.Wpf/DriverManager.cs) | 458 | 8 |
| [src/Nexus.Wpf/Dxgi.cs](../src/Nexus.Wpf/Dxgi.cs) | 84 | 2 |
| [src/Nexus.Wpf/Enhancement/Control.cs](../src/Nexus.Wpf/Enhancement/Control.cs) | 154 | 2 |
| [src/Nexus.Wpf/Enhancement/Inventory.cs](../src/Nexus.Wpf/Enhancement/Inventory.cs) | 235 | 1 |
| [src/Nexus.Wpf/Enhancement/OfficialUpdates.cs](../src/Nexus.Wpf/Enhancement/OfficialUpdates.cs) | 136 | 0 |
| [src/Nexus.Wpf/Enhancement/Operations.cs](../src/Nexus.Wpf/Enhancement/Operations.cs) | 239 | 0 |
| [src/Nexus.Wpf/Enhancement/Software.cs](../src/Nexus.Wpf/Enhancement/Software.cs) | 90 | 0 |
| [src/Nexus.Wpf/FrameMonitor.cs](../src/Nexus.Wpf/FrameMonitor.cs) | 170 | 1 |
| [src/Nexus.Wpf/GameLauncher.cs](../src/Nexus.Wpf/GameLauncher.cs) | 238 | 4 |
| [src/Nexus.Wpf/GameLibrary.cs](../src/Nexus.Wpf/GameLibrary.cs) | 255 | 11 |
| [src/Nexus.Wpf/GamePreferences.cs](../src/Nexus.Wpf/GamePreferences.cs) | 106 | 0 |
| [src/Nexus.Wpf/GameSimBench.cs](../src/Nexus.Wpf/GameSimBench.cs) | 229 | 0 |
| [src/Nexus.Wpf/GpuBurn.cs](../src/Nexus.Wpf/GpuBurn.cs) | 439 | 1 |
| [src/Nexus.Wpf/GpuGameBench.cs](../src/Nexus.Wpf/GpuGameBench.cs) | 641 | 1 |
| [src/Nexus.Wpf/GpuInfoCollector.cs](../src/Nexus.Wpf/GpuInfoCollector.cs) | 356 | 3 |
| [src/Nexus.Wpf/GpuRtBench.cs](../src/Nexus.Wpf/GpuRtBench.cs) | 676 | 2 |
| [src/Nexus.Wpf/GpuSpecDb.cs](../src/Nexus.Wpf/GpuSpecDb.cs) | 89 | 0 |
| [src/Nexus.Wpf/HardwareErrors.cs](../src/Nexus.Wpf/HardwareErrors.cs) | 7 | 0 |
| [src/Nexus.Wpf/HardwareNames.cs](../src/Nexus.Wpf/HardwareNames.cs) | 26 | 0 |
| [src/Nexus.Wpf/InfoNode.cs](../src/Nexus.Wpf/InfoNode.cs) | 19 | 0 |
| [src/Nexus.Wpf/JournalLog.cs](../src/Nexus.Wpf/JournalLog.cs) | 64 | 0 |
| [src/Nexus.Wpf/LightBackends.cs](../src/Nexus.Wpf/LightBackends.cs) | 370 | 5 |
| [src/Nexus.Wpf/LoadGuard.cs](../src/Nexus.Wpf/LoadGuard.cs) | 79 | 0 |
| [src/Nexus.Wpf/MainWindow.About.cs](../src/Nexus.Wpf/MainWindow.About.cs) | 41 | 0 |
| [src/Nexus.Wpf/MainWindow.Apps.cs](../src/Nexus.Wpf/MainWindow.Apps.cs) | 100 | 0 |
| [src/Nexus.Wpf/MainWindow.Control.cs](../src/Nexus.Wpf/MainWindow.Control.cs) | 134 | 0 |
| [src/Nexus.Wpf/MainWindow.Dash.cs](../src/Nexus.Wpf/MainWindow.Dash.cs) | 413 | 0 |
| [src/Nexus.Wpf/MainWindow.DiskScan.cs](../src/Nexus.Wpf/MainWindow.DiskScan.cs) | 70 | 0 |
| [src/Nexus.Wpf/MainWindow.Disks.cs](../src/Nexus.Wpf/MainWindow.Disks.cs) | 207 | 0 |
| [src/Nexus.Wpf/MainWindow.Driver.cs](../src/Nexus.Wpf/MainWindow.Driver.cs) | 172 | 0 |
| [src/Nexus.Wpf/MainWindow.Enhancement.cs](../src/Nexus.Wpf/MainWindow.Enhancement.cs) | 388 | 0 |
| [src/Nexus.Wpf/MainWindow.Integ.cs](../src/Nexus.Wpf/MainWindow.Integ.cs) | 483 | 7 |
| [src/Nexus.Wpf/MainWindow.Launcher.cs](../src/Nexus.Wpf/MainWindow.Launcher.cs) | 302 | 0 |
| [src/Nexus.Wpf/MainWindow.Maker.cs](../src/Nexus.Wpf/MainWindow.Maker.cs) | 220 | 1 |
| [src/Nexus.Wpf/MainWindow.Metrics.cs](../src/Nexus.Wpf/MainWindow.Metrics.cs) | 84 | 0 |
| [src/Nexus.Wpf/MainWindow.Net.cs](../src/Nexus.Wpf/MainWindow.Net.cs) | 96 | 0 |
| [src/Nexus.Wpf/MainWindow.Oc.cs](../src/Nexus.Wpf/MainWindow.Oc.cs) | 587 | 0 |
| [src/Nexus.Wpf/MainWindow.Overlay.cs](../src/Nexus.Wpf/MainWindow.Overlay.cs) | 131 | 0 |
| [src/Nexus.Wpf/MainWindow.Rt.cs](../src/Nexus.Wpf/MainWindow.Rt.cs) | 113 | 1 |
| [src/Nexus.Wpf/MainWindow.Startup.cs](../src/Nexus.Wpf/MainWindow.Startup.cs) | 91 | 0 |
| [src/Nexus.Wpf/MainWindow.Tools.cs](../src/Nexus.Wpf/MainWindow.Tools.cs) | 113 | 0 |
| [src/Nexus.Wpf/MainWindow.Updates.cs](../src/Nexus.Wpf/MainWindow.Updates.cs) | 210 | 0 |
| [src/Nexus.Wpf/MainWindow.xaml](../src/Nexus.Wpf/MainWindow.xaml) | 2944 | — |
| [src/Nexus.Wpf/MainWindow.xaml.cs](../src/Nexus.Wpf/MainWindow.xaml.cs) | 1730 | 4 |
| [src/Nexus.Wpf/MakerDrivers.cs](../src/Nexus.Wpf/MakerDrivers.cs) | 376 | 4 |
| [src/Nexus.Wpf/MemoryBench.cs](../src/Nexus.Wpf/MemoryBench.cs) | 190 | 0 |
| [src/Nexus.Wpf/NetworkTest.cs](../src/Nexus.Wpf/NetworkTest.cs) | 242 | 8 |
| [src/Nexus.Wpf/Nexus.Wpf.csproj](../src/Nexus.Wpf/Nexus.Wpf.csproj) | 36 | — |
| [src/Nexus.Wpf/NexusRay.hlsl](../src/Nexus.Wpf/NexusRay.hlsl) | 112 | — |
| [src/Nexus.Wpf/Nvml.cs](../src/Nexus.Wpf/Nvml.cs) | 187 | 2 |
| [src/Nexus.Wpf/OcCheck.cs](../src/Nexus.Wpf/OcCheck.cs) | 58 | 1 |
| [src/Nexus.Wpf/Optimizer.cs](../src/Nexus.Wpf/Optimizer.cs) | 164 | 3 |
| [src/Nexus.Wpf/OverlayMetrics.cs](../src/Nexus.Wpf/OverlayMetrics.cs) | 48 | 0 |
| [src/Nexus.Wpf/OverlaySensors.cs](../src/Nexus.Wpf/OverlaySensors.cs) | 45 | 0 |
| [src/Nexus.Wpf/OverlayWindow.xaml](../src/Nexus.Wpf/OverlayWindow.xaml) | 39 | — |
| [src/Nexus.Wpf/OverlayWindow.xaml.cs](../src/Nexus.Wpf/OverlayWindow.xaml.cs) | 165 | 0 |
| [src/Nexus.Wpf/ReportBuilder.cs](../src/Nexus.Wpf/ReportBuilder.cs) | 176 | 0 |
| [src/Nexus.Wpf/SensorMonitor.cs](../src/Nexus.Wpf/SensorMonitor.cs) | 289 | 0 |
| [src/Nexus.Wpf/SensorRow.cs](../src/Nexus.Wpf/SensorRow.cs) | 108 | 0 |
| [src/Nexus.Wpf/StartupManager.cs](../src/Nexus.Wpf/StartupManager.cs) | 239 | 3 |
| [src/Nexus.Wpf/StressPolicy.cs](../src/Nexus.Wpf/StressPolicy.cs) | 96 | 0 |
| [src/Nexus.Wpf/StressTester.cs](../src/Nexus.Wpf/StressTester.cs) | 165 | 2 |
| [src/Nexus.Wpf/SystemInfoCollector.cs](../src/Nexus.Wpf/SystemInfoCollector.cs) | 312 | 3 |
| [src/Nexus.Wpf/Theme.xaml](../src/Nexus.Wpf/Theme.xaml) | 769 | — |
| [src/Nexus.Wpf/ThemeManager.cs](../src/Nexus.Wpf/ThemeManager.cs) | 52 | 0 |
| [src/Nexus.Wpf/ToastWindow.xaml](../src/Nexus.Wpf/ToastWindow.xaml) | 26 | — |
| [src/Nexus.Wpf/ToastWindow.xaml.cs](../src/Nexus.Wpf/ToastWindow.xaml.cs) | 55 | 0 |
| [src/Nexus.Wpf/TrustedPublisher.cs](../src/Nexus.Wpf/TrustedPublisher.cs) | 24 | 0 |
| [src/Nexus.Wpf/UsbCleaner.cs](../src/Nexus.Wpf/UsbCleaner.cs) | 222 | 0 |
| [src/Nexus.Wpf/Vdf.cs](../src/Nexus.Wpf/Vdf.cs) | 133 | 0 |
| [src/Nexus.Wpf/WindowsTweaks.cs](../src/Nexus.Wpf/WindowsTweaks.cs) | 273 | 0 |
| [src/Nexus.Wpf/app.manifest](../src/Nexus.Wpf/app.manifest) | 11 | — |
| [tests/Nexus.Wpf.Tests/BoostGamingTests.cs](../tests/Nexus.Wpf.Tests/BoostGamingTests.cs) | 51 | 0 |
| [tests/Nexus.Wpf.Tests/BoostMemoryTests.cs](../tests/Nexus.Wpf.Tests/BoostMemoryTests.cs) | 41 | 0 |
| [tests/Nexus.Wpf.Tests/BoostPowerTests.cs](../tests/Nexus.Wpf.Tests/BoostPowerTests.cs) | 57 | 0 |
| [tests/Nexus.Wpf.Tests/BoostStorageTests.cs](../tests/Nexus.Wpf.Tests/BoostStorageTests.cs) | 70 | 0 |
| [tests/Nexus.Wpf.Tests/BoostWindowsTests.cs](../tests/Nexus.Wpf.Tests/BoostWindowsTests.cs) | 22 | 0 |
| [tests/Nexus.Wpf.Tests/BrandTests.cs](../tests/Nexus.Wpf.Tests/BrandTests.cs) | 25 | 0 |
| [tests/Nexus.Wpf.Tests/ControlTests.cs](../tests/Nexus.Wpf.Tests/ControlTests.cs) | 167 | 0 |
| [tests/Nexus.Wpf.Tests/DashboardTests.cs](../tests/Nexus.Wpf.Tests/DashboardTests.cs) | 34 | 0 |
| [tests/Nexus.Wpf.Tests/DiagnosticTests.cs](../tests/Nexus.Wpf.Tests/DiagnosticTests.cs) | 77 | 0 |
| [tests/Nexus.Wpf.Tests/EnhancementTests.cs](../tests/Nexus.Wpf.Tests/EnhancementTests.cs) | 189 | 0 |
| [tests/Nexus.Wpf.Tests/FileSafetyTests.cs](../tests/Nexus.Wpf.Tests/FileSafetyTests.cs) | 77 | 0 |
| [tests/Nexus.Wpf.Tests/FoundationTests.cs](../tests/Nexus.Wpf.Tests/FoundationTests.cs) | 110 | 0 |
| [tests/Nexus.Wpf.Tests/Nexus.Wpf.Tests.csproj](../tests/Nexus.Wpf.Tests/Nexus.Wpf.Tests.csproj) | 1 | — |
| [tests/Nexus.Wpf.Tests/PackageProviderTests.cs](../tests/Nexus.Wpf.Tests/PackageProviderTests.cs) | 53 | 0 |
| [tests/Nexus.Wpf.Tests/PhaseTwoTests.cs](../tests/Nexus.Wpf.Tests/PhaseTwoTests.cs) | 179 | 0 |
| [tests/Nexus.Wpf.Tests/StoreViewTests.cs](../tests/Nexus.Wpf.Tests/StoreViewTests.cs) | 80 | 0 |
| [tests/Nexus.Wpf.Tests/StressPolicyTests.cs](../tests/Nexus.Wpf.Tests/StressPolicyTests.cs) | 51 | 0 |
| [tests/Nexus.Wpf.Tests/SupervisorTests.cs](../tests/Nexus.Wpf.Tests/SupervisorTests.cs) | 100 | 0 |
| [tests/Nexus.Wpf.Tests/UpdaterHotfixTests.cs](../tests/Nexus.Wpf.Tests/UpdaterHotfixTests.cs) | 74 | 0 |
| [tests/Nexus.Wpf.Tests/WingetHealthTests.cs](../tests/Nexus.Wpf.Tests/WingetHealthTests.cs) | 61 | 0 |
| [tests/Nexus.Wpf.Tests/WpfCoreTests.cs](../tests/Nexus.Wpf.Tests/WpfCoreTests.cs) | 95 | 0 |
