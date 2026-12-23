# Inventário de interação

Revisão estática da janela principal. A presença de um manipulador não comprova a execução. Ver cenários manuais e riscos em BUG_TRACKER.md. Os itens criados em C# e os modelos compartilhados também exigem inspeção manual.

## Janela e navegação

- Button PinTool · Click → PinTool_Click
- Button SOBRE · Click → About_Click
- Button ADMIN · Click → Elevate_Click
- Button BtnTheme · Click → Theme_Click
- Button  · Click → Min_Click
- Button BtnMax · Click → Max_Click
- Button  · Click → Close_Click
- TextBox ToolSearch · TextChanged → ToolSearch_Changed, KeyDown → ToolSearch_KeyDown
- Button VER OPÇÕES · Click → BtnFixCpuSensors_Click
- RadioButton NavDash · Checked → Nav_Checked
- ToggleButton GrpExplode · estado / associação
- RadioButton NavSystem · Checked → Nav_Checked
- RadioButton NavSensors · Checked → Nav_Checked
- RadioButton NavGpu · Checked → Nav_Checked
- RadioButton NavDisks · Checked → Nav_Checked
- RadioButton NavEnergy · Checked → Nav_Checked
- RadioButton NavNet · Checked → Nav_Checked
- ToggleButton GrpGames · estado / associação
- RadioButton NavLauncher · Checked → Nav_Checked
- RadioButton NavGames · Checked → Nav_Checked
- RadioButton NavBottleneck · Checked → Nav_Checked
- RadioButton NavOverlay · Checked → Nav_Checked
- ToggleButton GrpPerf · estado / associação
- RadioButton NavBench · Checked → Nav_Checked
- RadioButton NavStress · Checked → Nav_Checked
- RadioButton NavOc · Checked → Nav_Checked
- ToggleButton GrpTools · estado / associação
- RadioButton NavOptimize · Checked → Nav_Checked
- RadioButton NavStartup · Checked → Nav_Checked
- RadioButton NavApps · Checked → Nav_Checked
- RadioButton NavDriver · Checked → Nav_Checked
- RadioButton NavInteg · Checked → Nav_Checked
- ToggleButton GrpMaker · estado / associação
- RadioButton NavMakerPorts · Checked → Nav_Checked
- RadioButton NavMakerDrv · Checked → Nav_Checked

## PageDash

- Button ExportMetrics · Click → ExportMetrics_Click
- Button PageSensors · Click → DashGo_Click
- Button PageGpu · Click → DashGo_Click
- Button PageSystem · Click → DashGo_Click
- Button PageDisks · Click → DashGo_Click
- RadioButton 1 MIN · Checked → DashOption_Checked
- RadioButton 5 MIN · Checked → DashOption_Checked
- RadioButton 15 MIN · Checked → DashOption_Checked
- RadioButton MetricTemp · Checked → DashOption_Checked
- RadioButton MetricLoad · Checked → DashOption_Checked
- RadioButton Consumo · Checked → DashOption_Checked
- Canvas DashChart · SizeChanged → DashChart_SizeChanged
- Button RODAR BENCHMARK · Click → DashBench_Click
- Button  · Click → DashGo_Click
- Button NEXUS OTIMIZA · Click → DashOptimize_Click

## PageSystem

- Button BtnReport · Click → BtnReport_Click
- ListBox InfoCategories · SelectionChanged → InfoCategories_Changed

## PageDisks

- Button BtnDiskRefresh · Click → BtnDiskRefresh_Click

## PageEnergy

- Button BtnEnergyRefresh · Click → BtnEnergyRefresh_Click

## PageNet

- Button BtnNetTest · Click → BtnNetTest_Click

## PageDriver

- Button BtnDrvScan · Click → BtnDrvScan_Click
- CheckBox DrvStudio · estado / associação
- Button BtnDrvInstall · Click → BtnDrvInstall_Click
- Button BtnDrvGpuPage · Click → BtnDrvGpuPage_Click
- Button BtnDrvBoardPage · Click → BtnDrvBoardPage_Click
- Button BtnDrvWuSearch · Click → BtnDrvWuSearch_Click
- Button BtnDrvWuInstall · Click → BtnDrvWuInstall_Click
- Button BtnDrvBackup · Click → BtnDrvBackup_Click

## PageInteg

- Button BtnLightConnect · Click → BtnLightConnect_Click
- Button BtnLightSdk · Click → BtnLightSdk_Click
- Button BtnOrgbOpen · Click → BtnOrgbOpen_Click
- CheckBox modelo · estado / associação
- RadioButton Cor fixa · Checked → LightFx_Checked
- RadioButton Respiração · Checked → LightFx_Checked
- RadioButton Arco-íris · Checked → LightFx_Checked
- RadioButton Temperatura da CPU · Checked → LightFx_Checked
- RadioButton Temperatura da GPU · Checked → LightFx_Checked
- RadioButton Carga da CPU · Checked → LightFx_Checked
- RadioButton Apagar · Checked → LightFx_Checked
- Slider LightR · ValueChanged → LightColor_Changed
- Slider LightG · ValueChanged → LightColor_Changed
- Slider LightB · ValueChanged → LightColor_Changed
- Slider LightBright · ValueChanged → LightColor_Changed
- Slider LightSpeed · ValueChanged → LightColor_Changed
- CheckBox LightExclusive · estado / associação
- Button BtnLightRun · Click → BtnLightRun_Click
- TextBox LightDiag · estado / associação

## PageLauncher

- TextBox LGameSearch · TextChanged → LGameSearch_Changed
- Button BtnScanGames · Click → BtnScanGames_Click
- Button + ADICIONAR .EXE · Click → BtnAddExe_Click
- ListBox LGameList · SelectionChanged → LGameList_Changed
- Button BtnPlay · Click → BtnPlay_Click
- RadioButton Normal · Checked → LProfile_Changed
- RadioButton Acima do normal · Checked → LProfile_Changed
- RadioButton Alta · Checked → LProfile_Changed
- CheckBox LChkPlan · Click → LProfile_Changed
- CheckBox LChkGpu · Click → LProfile_Changed
- CheckBox LChkFso · Click → LProfile_Changed
- Button ESCOLHER O .EXE · Click → BtnPickExe_Click
- Button PERFIL PARA MAIS FPS · Click → BtnRecommended_Click
- RadioButton Padrão do jogo · Checked → LProfile_Changed
- RadioButton Tela cheia · Checked → LProfile_Changed
- RadioButton Sem bordas · Checked → LProfile_Changed
- RadioButton Janela · Checked → LProfile_Changed
- RadioButton Padrão · Checked → LProfile_Changed
- RadioButton 1280x720 · Checked → LProfile_Changed
- RadioButton 1920x1080 · Checked → LProfile_Changed
- RadioButton 2560x1440 · Checked → LProfile_Changed
- RadioButton 3840x2160 · Checked → LProfile_Changed
- RadioButton Padrão · Checked → LProfile_Changed
- RadioButton 60 · Checked → LProfile_Changed
- RadioButton 120 · Checked → LProfile_Changed
- RadioButton 144 · Checked → LProfile_Changed
- RadioButton 165 · Checked → LProfile_Changed
- RadioButton 240 · Checked → LProfile_Changed
- RadioButton Source / CS2 · Checked → LProfile_Changed
- RadioButton Unity · Checked → LProfile_Changed
- RadioButton Unreal · Checked → LProfile_Changed
- TextBox LExtra · TextChanged → LExtra_Changed
- Button BtnSteamApply · Click → BtnSteamApply_Click
- Button REMOVER · Click → BtnRemoveHelper_Click
- Button + ADICIONAR PROGRAMA · Click → BtnAddHelper_Click
- CheckBox LHelperClose · estado / associação

## PageSensors

- TextBox SensorSearch · TextChanged → SensorSearch_Changed
- DataGrid SensorGrid · estado / associação

## PageGpu


## PageGames

- TextBox GameSearch · TextChanged → GameSearch_Changed
- RadioButton 1080p · Checked → GameOption_Changed
- RadioButton 1440p · Checked → GameOption_Changed
- RadioButton 4K · Checked → GameOption_Changed
- RadioButton Baixo · Checked → GameOption_Changed
- RadioButton Médio · Checked → GameOption_Changed
- RadioButton Alto · Checked → GameOption_Changed
- RadioButton Ultra · Checked → GameOption_Changed
- RadioButton Nativo · Checked → GameOption_Changed
- RadioButton Qualidade · Checked → GameOption_Changed
- RadioButton Desempenho · Checked → GameOption_Changed
- PasswordBox ApiKeyBox · PasswordChanged → ApiKeyBox_Changed
- Button BtnApiKey · Click → BtnApiKey_Click

## PageBottleneck

- Canvas BnBalanceCanvas · SizeChanged → BnBalanceCanvas_SizeChanged
- RadioButton 1 min · estado / associação
- RadioButton 3 min · estado / associação
- RadioButton 5 min · estado / associação
- Button BtnBnSession · Click → BtnBnSession_Click

## PageOverlay

- CheckBox ChkOverlay · Checked → ChkOverlay_Changed, Unchecked → ChkOverlay_Changed
- RadioButton Superior esquerdo · Checked → OvOption_Changed
- RadioButton Superior direito · Checked → OvOption_Changed
- RadioButton Inferior esquerdo · Checked → OvOption_Changed
- RadioButton Inferior direito · Checked → OvOption_Changed
- RadioButton Pequeno · Checked → OvOption_Changed
- RadioButton Médio · Checked → OvOption_Changed
- RadioButton Grande · Checked → OvOption_Changed
- Button SÓ FPS · Click → OvPreset_Click
- Button PADRÃO · Click → OvPreset_Click
- Button TUDO · Click → OvPreset_Click

## PageBench

- RadioButton Render (CPU) · Checked → BenchTest_Checked
- RadioButton Cena de jogo (GPU) · Checked → BenchTest_Checked
- RadioButton Ray tracing (GPU) · Checked → BenchTest_Checked
- RadioButton Simulação de jogo (CPU) · Checked → BenchTest_Checked
- RadioButton Memória e carregamento · Checked → BenchTest_Checked
- RadioButton Disco · Checked → BenchTest_Checked
- RadioButton Multi-core · estado / associação
- RadioButton Single-core · estado / associação
- RadioButton Ambos · estado / associação
- RadioButton 1 passada · estado / associação
- RadioButton Mínimo 10 min · estado / associação
- Button BtnBench · Click → BtnBench_Click
- RadioButton 1080p · estado / associação
- RadioButton 1440p · estado / associação
- RadioButton 4K · estado / associação
- RadioButton 30 s · estado / associação
- RadioButton 60 s · estado / associação
- Button BtnGpuBench · Click → BtnGpuBench_Click
- RadioButton 1080p · estado / associação
- RadioButton 1440p · estado / associação
- RadioButton 4K · estado / associação
- RadioButton Normal · estado / associação
- RadioButton Alta · estado / associação
- RadioButton Extrema · estado / associação
- RadioButton Padrão · estado / associação
- RadioButton Rápido · estado / associação
- Button BtnRtBench · Click → BtnRtBench_Click
- RadioButton 20 s · estado / associação
- RadioButton 60 s · estado / associação
- Button BtnSimBench · Click → BtnSimBench_Click
- Button BtnMemBench · Click → BtnMemBench_Click
- RadioButton 512 MB · estado / associação
- RadioButton 1 GB · estado / associação
- RadioButton 4 GB · estado / associação
- Button BtnDiskBench · Click → BtnDiskBench_Click
- RadioButton Rápido (10%) · estado / associação
- RadioButton Completo · estado / associação
- Button BtnDiskScan · Click → BtnDiskScan_Click

## PageOptimize

- CheckBox TrimMemory · estado / associação
- CheckBox PurgeStandby · estado / associação
- Button BtnOptimize · Click → BtnOptimize_Click
- Button ATUALIZAR · Click → BtnRefreshApps_Click
- CheckBox modelo · estado / associação
- Button RESTAURAR ORIGINAIS · Click → BtnRestoreTweaks_Click
- CheckBox {Binding} · Click → Tweak_Click

## PageStartup

- Button ATUALIZAR · Click → BtnStartupScan_Click
- Button BtnStartupRestore · Click → BtnStartupRestore_Click
- CheckBox {Binding} · Click → StartupToggle_Click
- Button REMOVER · Click → StartupRemove_Click

## PageApps

- Button BtnAppsInstall · Click → BtnAppsInstall_Click
- Button MARCAR TODOS · Click → BtnAppsAll_Click
- Button DESMARCAR · Click → BtnAppsNone_Click
- CheckBox modelo · estado / associação
- Button BtnAppsStore · Click → BtnAppsStore_Click

## PageMakerPorts

- Button PROCURAR · Click → BtnUsbScan_Click
- CheckBox modelo · estado / associação
- Button BtnUsbRemove · Click → BtnUsbRemove_Click
- Button LIBERAR NÚMEROS COM PRESOS · Click → BtnComDb_Click
- Button BtnComDbRestore · Click → BtnComDbRestore_Click
- CheckBox UsbShowAll · Checked → UsbShowAll_Changed, Unchecked → UsbShowAll_Changed

## PageMakerDrv

- Button BtnMakerScan · Click → BtnMakerScan_Click
- Button REINSTALAR · Click → MakerReinstall_Click
- Button PÁGINA OFICIAL · Click → MakerOfficial_Click
- Button BtnMakerBundleAll · Click → BtnMakerBundleAll_Click
- Button INSTALAR · Click → MakerInstallBundled_Click
- Button BtnMakerRestore · Click → BtnMakerRestore_Click
- Button REMOVER · Click → MakerRemovePackage_Click
- Button BtnMakerIde · Click → BtnMakerIde_Click
- Button FECHAR PROGRAMAS QUE PRENDEM A PORTA · Click → BtnMakerHolders_Click
- Button LIMPAR CACHE DA IDE · Click → BtnMakerCache_Click

## PageOc

- Slider OcPower · ValueChanged → OcPower_Changed
- Button BtnOcApply · Click → BtnOcApply_Click
- Button BtnOcReset · Click → BtnOcReset_Click
- TextBox OcLabel · estado / associação
- RadioButton CPU + RAM · estado / associação
- RadioButton GPU · estado / associação
- RadioButton Ambos · estado / associação
- RadioButton 5 min · estado / associação
- RadioButton 15 min · estado / associação
- RadioButton 30 min · estado / associação
- Button BtnOcCheck · Click → BtnOcCheck_Click

## PageStress

- CheckBox ChkCpu · estado / associação
- CheckBox ChkRam · Checked → ChkRam_Click, Unchecked → ChkRam_Click
- CheckBox ChkGpu · Checked → ChkGpu_Click, Unchecked → ChkGpu_Click
- RadioButton 40% · estado / associação
- RadioButton 60% · estado / associação
- RadioButton 80% · estado / associação
- TextBox TempLimit · estado / associação
- TextBox GpuTempLimit · estado / associação
- TextBox TxtDuration · estado / associação
- RadioButton 720p · estado / associação
- RadioButton 1080p · estado / associação
- RadioButton 1440p · estado / associação
- RadioButton Tela cheia · estado / associação
- RadioButton Off · estado / associação
- RadioButton 4x MSAA · estado / associação
- RadioButton 8x MSAA · estado / associação
- RadioButton Normal · estado / associação
- RadioButton Alta · estado / associação
- RadioButton Extrema · estado / associação
- Button BtnStress · Click → BtnStress_Click
- Canvas TempChart · SizeChanged → TempChart_SizeChanged
- ListBox StressLog · estado / associação
