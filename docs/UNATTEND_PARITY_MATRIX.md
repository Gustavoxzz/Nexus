# Schneegans · matriz da biblioteca original

[Revisão cd033fc](https://github.com/cschneegans/unattend-generator/tree/cd033fc466bf3ba68c0799eda70796cbb4b7114d) · [procedimento e CI](UPSTREAM_140.md) · [consumidor direto](../engines/upstream/Managed/Program.cs)

A unidade principal é um parâmetro do construtor público de `Configuration` em Main.cs. Abaixo estão também variantes, perfis de teste, o catálogo de remoções completo e as famílias de modelos. Os indicadores não somam um campo e seus subitens como unidades independentes.

| Indicador | Medição | O que comprova |
|---|---|---|
| A · código incorporado | 78/78, 100% | Gitlink, árvore e arquivos originais sem alterações |
| B · preservação funcional | 73/73, 100% das famílias no contrato de geração | O projeto original inclui 28/28 modificadores, todos os 35 recursos declarados idênticos aos arquivos do checkout e 10 catálogos. A biblioteca altera o XML em cada família. O exemplo oficial e o consumidor geram os mesmos bytes |
| C · disponibilidade interna | 73/73, 100% das entradas principais | `Configuration` consumida diretamente pela DLL x64 no processo .NET 10. Nenhum filtro da WPF nessa via |
| D · teste direto | 73/73, 100% dos campos com ao menos uma variação testada | Além disso, 60/60 opções de remoção, 13/13 edições, 7/7 passes, 16/16 pares fase e tipo de script, incluindo uma rejeição esperada. Sem medição de cobertura de linhas, efeitos no Windows ou produto cartesiano de valores |
| E · instalação real | 0% | Zero famílias homologadas em instalação até o primeiro login |
| F · Integração | Ver matriz do Nexus | O [inventário de 470 campos](UNATTEND_PARITY.md) mede a geração por opção. O exercício dos construtores não certifica configurações aplicadas no Windows. |

## Leitura da matriz

Cada linha S é compilada pelo projeto original em `vendor/Schneegans` e chamada pela DLL sem patches. A origem é o parâmetro em Main.cs e o arquivo em modifier, salvo indicação. **G** indica XML diferente da base, serialização, leitura segura e XSD interno aprovados no teste `option <ID>`. O XSD do projeto não substitui Windows SIM. Cada linha herda a pendência de instalar e conferir o efeito na edição e build de destino. Para opções sensíveis, só houve geração em memória. Nenhum script, credencial, particionamento ou alteração de segurança foi aplicado.

| ID | Campo | Origem e componente | Via interna e teste | Limitação adicional |
|---|---|---|---|---|
| S001 | LanguageSettings | Locales.cs | DLL · G | Conferir efeito no Windows |
| S002 | AccountSettings | Delete.cs, Users.cs | DLL · G | Obscurecimento não é criptografia |
| S003 | LockoutSettings | Lockout.cs | DLL · G | Conferir efeito no Windows |
| S004 | PasswordExpirationSettings | PasswordExpiration.cs | DLL · G | Conferir efeito no Windows |
| S005 | ProcessAuditSettings | Optimizations.cs | DLL · G · WPF XML | Conferir efeito no Windows |
| S006 | ComputerNameSettings | ComputerName.cs, Users.cs | DLL · G | Conferir efeito no Windows |
| S007 | TimeZoneSettings | TimeZone.cs | DLL · G | Conferir efeito no Windows |
| S008 | WifiSettings | Wifi.cs | DLL · G | Sem conectar a redes |
| S009 | AppLockerSettings | AppLocker.cs | DLL · G | Conferir efeito no Windows |
| S010 | ProcessorArchitectures | ProcessorArchitecture.cs | DLL · G | Metadados XML, aplicativo somente x64 |
| S011 | Components | Components.cs, Disk.cs, Order.cs | DLL · G | Somente estrutura dos sete passes, sem semântica SIM |
| S012 | Bloatwares | Bloatware.cs | DLL · G | Ver lista abaixo |
| S013 | ExpressSettings | ExpressSettings.cs | DLL · G | Conferir efeito no Windows |
| S014 | ScriptSettings | Script.cs | DLL · G | Sem execução |
| S015 | LockKeySettings | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S016 | WallpaperSettings | Personalization.cs | DLL · G | Conferir efeito no Windows |
| S017 | LockScreenSettings | Personalization.cs | DLL · G | Conferir efeito no Windows |
| S018 | ColorSettings | Personalization.cs | DLL · G | Conferir efeito no Windows |
| S019 | PESettings | Bypass.cs, Disk.cs, ProductKey.cs | DLL · G | GPT, MBR e automático em memória |
| S020 | ActivationKey | ProductKey.cs | DLL · G | Formato sintético sem ativação |
| S021 | BypassNetworkCheck | Bypass.cs | DLL · G | Conferir efeito no Windows |
| S022 | EnableLongPaths | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S023 | EnableRemoteDesktop | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S024 | HardenSystemDriveAcl | Optimizations.cs | DLL · G · WPF XML | Conferir efeito no Windows |
| S025 | DeleteJunctions | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S026 | AllowPowerShellScripts | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S027 | DisableLastAccess | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S028 | PreventAutomaticReboot | Optimizations.cs | DLL · G · WPF XML | Conferir efeito no Windows |
| S029 | DisableSac | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S030 | DisableUac | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S031 | DisableSmartScreen | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S032 | DisableSystemRestore | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S033 | DisableFastStartup | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S034 | TurnOffSystemSounds | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S035 | DisableAppSuggestions | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S036 | DisableWidgets | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S037 | VBoxGuestAdditions | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S038 | VMwareTools | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S039 | VirtIoGuestTools | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S040 | ParallelsTools | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S041 | PreventDeviceEncryption | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S042 | ClassicContextMenu | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S043 | LeftTaskbar | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S044 | HideTaskViewButton | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S045 | ShowFileExtensions | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S046 | ShowAllTrayIcons | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S047 | HideFiles | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S048 | HideEdgeFre | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S049 | DisableEdgeStartupBoost | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S050 | MakeEdgeUninstallable | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S051 | DeleteEdgeDesktopIcon | Optimizations.cs | DLL · G · WPF XML | Conferir efeito no Windows |
| S052 | LaunchToThisPC | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S053 | DisableWindowsUpdate | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S054 | DisablePointerPrecision | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S055 | DeleteWindowsOld | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S056 | DisableBingResults | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S057 | HidePowerShellWindows | Main.cs / CommandBuilder | DLL · G | Base com scripts para haver diferença |
| S058 | ShowEndTask | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S059 | KeepSensitiveFiles | Delete.cs | DLL · G | Nunca registrar arquivos sensíveis |
| S060 | UseNarrator | Accessibility.cs, Disk.cs | DLL · G · WPF XML | Conferir efeito no Windows |
| S061 | DisableCoreIsolation | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S062 | DisableAutomaticRestartSignOn | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S063 | HideInfoTip | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S064 | DisableWpbt | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S065 | PreventDeviceApps | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S066 | TaskbarSearch | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S067 | StartPinsSettings | Optimizations.cs | DLL · G | JSON truncado pode ser aceito. Validar antes de expor entrada livre |
| S068 | StartTilesSettings | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S069 | TaskbarIcons | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S070 | Effects | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S071 | DesktopIcons | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S072 | StickyKeysSettings | Optimizations.cs | DLL · G | Conferir efeito no Windows |
| S073 | StartFolderSettings | Optimizations.cs | DLL · G | Conferir efeito no Windows |

## Remoções individuais

O ID vem de Bloatware.json e da regra de Bloatware.Id em Main.cs. **G** indica teste `catalog option <ID>` aprovado na DLL com BloatwareModifier. Aplicabilidade declarada pelo catálogo, sem garantia de remoção em cada revisão do sistema. Scripts auxiliares, recursos opcionais, pacotes e capabilities permanecem os originais.

| ID | Entrada original | Windows citados nos passos | Via e teste | Pendente |
|---|---|---|---|---|
| B001 | RemoveInternetExplorer | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B002 | RemoveWindowsMediaPlayer | Windows 10, Windows 11 | DLL · G · WPF XML | Aplicar em VM compatível |
| B003 | RemoveZuneMusic | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B004 | RemoveMediaFeatures | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B005 | RemoveWordPad | Windows 10, Windows 11 | DLL · G · WPF XML | Aplicar em VM compatível |
| B006 | RemoveNotepadClassic | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B007 | RemoveNotepad | Windows 11 | DLL · G | Aplicar em VM compatível |
| B008 | RemoveStepsRecorder | Windows 10, Windows 11 | DLL · G · WPF XML | Aplicar em VM compatível |
| B009 | RemovePaint | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B010 | RemovePaint3D | Windows 10 | DLL · G | Aplicar em VM compatível |
| B011 | RemoveSkype | Windows 10 | DLL · G | Aplicar em VM compatível |
| B012 | RemoveSnippingTool | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B013 | RemoveZuneVideo | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B014 | RemoveXboxApps | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B015 | RemovePhotos | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B016 | RemoveNews | Windows 11 | DLL · G | Aplicar em VM compatível |
| B017 | RemoveWeather | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B018 | RemovePeople | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B019 | RemoveToDo | Windows 11 | DLL · G | Aplicar em VM compatível |
| B020 | RemoveSolitaire | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B021 | RemoveStickyNotes | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B022 | Remove3DViewer | Windows 10 | DLL · G | Aplicar em VM compatível |
| B023 | RemoveMaps | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B024 | RemoveVoiceRecorder | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B025 | RemoveClipchamp | Windows 11 | DLL · G | Aplicar em VM compatível |
| B026 | RemovePowerAutomate | Windows 11 | DLL · G | Aplicar em VM compatível |
| B027 | RemoveWindowsTerminal | Windows 11 | DLL · G | Aplicar em VM compatível |
| B028 | RemoveOneNote | Windows 10 | DLL · G | Aplicar em VM compatível |
| B029 | RemoveClock | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B030 | RemoveCalculator | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B031 | RemoveCamera | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B032 | RemoveYourPhone | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B033 | RemoveGetHelp | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B034 | RemoveFeedbackHub | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B035 | RemoveOffice365 | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B036 | RemoveGetStarted | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B037 | RemoveCortana | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B038 | RemoveMathInputPanel | Windows 10, Windows 11 | DLL · G · WPF XML | Aplicar em VM compatível |
| B039 | RemovePowerShellISE | Windows 10, Windows 11 | DLL · G · WPF XML | Aplicar em VM compatível |
| B040 | RemoveOpenSSHClient | Windows 10, Windows 11 | DLL · G · WPF XML | Aplicar em VM compatível |
| B041 | RemoveOneDrive | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B042 | RemoveTeams | Windows 11, Windows 11 23H2, Windows 11 24H2 | DLL · G | Aplicar em VM compatível |
| B043 | RemoveQuickAssist | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B044 | RemoveFamily | Windows 11 | DLL · G | Aplicar em VM compatível |
| B045 | RemoveMailCalendar | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B046 | RemoveOutlook | Windows 11 23H2, Windows 11 24H2 | DLL · G | Aplicar em VM compatível |
| B047 | RemoveDevHome | Windows 11 23H2, Windows 11 24H2 | DLL · G | Aplicar em VM compatível |
| B048 | RemoveCopilot | Windows 11, Windows 11 25H2 | DLL · G | Aplicar em VM compatível |
| B049 | RemoveBingSearch | Windows 11 24H2 | DLL · G | Aplicar em VM compatível |
| B050 | RemoveMixedReality | Windows 10 | DLL · G | Aplicar em VM compatível |
| B051 | RemoveRecall | Windows 11 24H2 | DLL · G | Aplicar em VM compatível |
| B052 | RemoveRdpClient | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B053 | RemoveWallet | Windows 10 | DLL · G | Aplicar em VM compatível |
| B054 | RemoveWindowsHello | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B055 | RemovePowerShell2 | Windows 10, Windows 11 | DLL · G · WPF XML | Aplicar em VM compatível |
| B056 | RemoveHandwriting | Windows 10, Windows 11 | DLL · G · WPF XML | Aplicar em VM compatível |
| B057 | RemoveSpeech | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |
| B058 | RemoveOneSync | Windows 10, Windows 11 | DLL · G · WPF XML | Aplicar em VM compatível |
| B059 | RemoveGameAssist | Windows 11 27902.1000 | DLL · G | Aplicar em VM compatível |
| B060 | RemoveStore | Windows 10, Windows 11 | DLL · G | Aplicar em VM compatível |

## Catálogos e modificadores

Cada JSON entrou no assembly com bytes conferidos. A contagem vem da leitura das coleções na DLL. O projeto declara 35 recursos, embora a árvore possua 36 arquivos na pasta. TaskbarLayout.xsd permanece disponível na árvore e não é um EmbeddedResource na origem.

| ID | JSON em resource | Entradas | Resultado e limite |
|---|---|---|---|
| C01 | Bloatware.json | 60 | DLL · leitura aprovada, sem testar todas as combinações |
| C02 | Component.json | 84 | DLL · leitura aprovada, sem testar todas as combinações |
| C03 | DesktopIcon.json | 13 | DLL · leitura aprovada, sem testar todas as combinações |
| C04 | GeoId.json | 267 | DLL · leitura aprovada, sem testar todas as combinações |
| C05 | ImageLanguage.json | 38 | DLL · leitura aprovada, sem testar todas as combinações |
| C06 | KeyboardIdentifier.json | 243 | DLL · leitura aprovada, sem testar todas as combinações |
| C07 | StartFolder.json | 9 | DLL · leitura aprovada, sem testar todas as combinações |
| C08 | TimeOffset.json | 144 | DLL · leitura aprovada, sem testar todas as combinações |
| C09 | UserLocale.json | 686 | DLL · leitura aprovada, sem testar todas as combinações |
| C10 | WindowsEdition.json | 13 | DLL · leitura aprovada, sem testar todas as combinações |

Todos os 28 modificadores abaixo são instanciados por GenerateXml em Main.cs. O fluxo concluiu o XSD e a comparação com o exemplo oficial. Isso prova execução do pipeline, sem afirmar que cada ramificação interna foi percorrida.

| ID | Componente | Origem | Via e resultado | Pendência |
|---|---|---|---|---|
| M01 | BuildModifier | modifier/Build.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M02 | AccessibilityModifier | modifier/Accessibility.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M03 | ComputerNameModifier | modifier/ComputerName.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M04 | BypassModifier | modifier/Bypass.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M05 | ProductKeyModifier | modifier/ProductKey.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M06 | LocalesModifier | modifier/Locales.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M07 | DiskModifier | modifier/Disk.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M08 | UsersModifier | modifier/Users.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M09 | BloatwareModifier | modifier/Bloatware.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M10 | ExpressSettingsModifier | modifier/ExpressSettings.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M11 | WifiModifier | modifier/Wifi.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M12 | EmptyElementsModifier | modifier/EmptyElements.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M13 | LockoutModifier | modifier/Lockout.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M14 | PasswordExpirationModifier | modifier/PasswordExpiration.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M15 | OptimizationsModifier | modifier/Optimizations.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M16 | PersonalizationModifier | modifier/Personalization.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M17 | TimeZoneModifier | modifier/TimeZone.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M18 | AppLockerModifier | modifier/AppLocker.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M19 | ScriptModifier | modifier/Script.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M20 | SpecializeModifier | modifier/Specialize.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M21 | UserOnceModifier | modifier/UserOnce.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M22 | DefaultUserModifier | modifier/DefaultUser.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M23 | DeleteModifier | modifier/Delete.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M24 | FirstLogonModifier | modifier/FirstLogon.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M25 | ComponentsModifier | modifier/Components.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M26 | OrderModifier | modifier/Order.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M27 | ProcessorArchitectureModifier | modifier/ProcessorArchitecture.cs | DLL · GenerateXml aprovado | Efeito no destino |
| M28 | PrettyModifier | modifier/Pretty.cs | DLL · GenerateXml aprovado | Efeito no destino |

## Variantes e compatibilidade

Os registros abaixo detalham os testes complementares do consumidor. As linhas não aumentam o denominador principal. Cada resultado se limita à geração e à validação de estrutura. O caso de rejeição é um sucesso quando a biblioteca impede a configuração incompatível.

| ID | Cenário real de teste | Componente | Via e resultado | Limite |
|---|---|---|---|---|
| V001 | WinPE MBR | Disk.cs | DLL · aprovado | Sem execução no alvo |
| V002 | WinPE GPT | Disk.cs | DLL · aprovado | Sem execução no alvo |
| V003 | WinPE Automatic | Disk.cs | DLL · aprovado | Sem execução no alvo |
| V004 | reject invalid name | Main.cs e modifier | DLL · aprovado | Sem execução no alvo |
| V005 | reject invalid key | Main.cs e modifier | DLL · aprovado | Sem execução no alvo |
| V006 | reject invalid WLAN | Main.cs e modifier | DLL · aprovado | Sem execução no alvo |
| V007 | reject invalid AppLocker | Main.cs e modifier | DLL · aprovado | Sem execução no alvo |
| V008 | reject nested component | Main.cs e modifier | DLL · aprovado | Sem execução no alvo |
| V009 | local accounts NoneAutoLogonSettings | Delete.cs | DLL · aprovado | Sem execução no alvo |
| V010 | local accounts OwnAutoLogonSettings | Users.cs | DLL · aprovado | Sem execução no alvo |
| V011 | local accounts BuiltinAutoLogonSettings | Users.cs | DLL · aprovado | Sem execução no alvo |
| V012 | reject duplicate accounts | Main.cs e modifier | DLL · aprovado | Sem execução no alvo |
| V013 | reject missing admin | Main.cs e modifier | DLL · aprovado | Sem execução no alvo |
| V014 | reject invalid disk range | Main.cs e modifier | DLL · aprovado | Sem execução no alvo |
| V015 | reject invalid lockout | Main.cs e modifier | DLL · aprovado | Sem execução no alvo |
| V016 | reject invalid JSON token | Main.cs e modifier | DLL · aprovado | Sem execução no alvo |
| V017 | IME and secondary keyboard | Locales.cs | DLL · aprovado | Sem execução no alvo |
| V018 | WLAN XML roundtrip | Wifi.cs | DLL · aprovado | Sem execução no alvo |
| V019 | edition pro_n | ProductKey.cs | DLL · aprovado | Sem execução no alvo |
| V020 | edition education | ProductKey.cs | DLL · aprovado | Sem execução no alvo |
| V021 | edition pro_workstations | ProductKey.cs | DLL · aprovado | Sem execução no alvo |
| V022 | edition pro | ProductKey.cs | DLL · aprovado | Sem execução no alvo |
| V023 | edition enterprise | ProductKey.cs | DLL · aprovado | Sem execução no alvo |
| V024 | edition home_single | ProductKey.cs | DLL · aprovado | Sem execução no alvo |
| V025 | edition pro_education_n | ProductKey.cs | DLL · aprovado | Sem execução no alvo |
| V026 | edition pro_workstations_n | ProductKey.cs | DLL · aprovado | Sem execução no alvo |
| V027 | edition education_n | ProductKey.cs | DLL · aprovado | Sem execução no alvo |
| V028 | edition home | ProductKey.cs | DLL · aprovado | Sem execução no alvo |
| V029 | edition home_n | ProductKey.cs | DLL · aprovado | Sem execução no alvo |
| V030 | edition enterprise_n | ProductKey.cs | DLL · aprovado | Sem execução no alvo |
| V031 | edition pro_education | ProductKey.cs | DLL · aprovado | Sem execução no alvo |
| V032 | script System Cmd | Script.cs | DLL · aprovado | Sem execução no alvo |
| V033 | script System Ps1 | Script.cs | DLL · aprovado | Sem execução no alvo |
| V034 | script System Reg | Script.cs | DLL · aprovado | Sem execução no alvo |
| V035 | script System Vbs | Script.cs | DLL · aprovado | Sem execução no alvo |
| V036 | script FirstLogon Cmd | Script.cs | DLL · aprovado | Sem execução no alvo |
| V037 | script FirstLogon Ps1 | Script.cs | DLL · aprovado | Sem execução no alvo |
| V038 | script FirstLogon Reg | Script.cs | DLL · aprovado | Sem execução no alvo |
| V039 | script FirstLogon Vbs | Script.cs | DLL · aprovado | Sem execução no alvo |
| V040 | script UserOnce Cmd | Script.cs | DLL · aprovado | Sem execução no alvo |
| V041 | script UserOnce Ps1 | Script.cs | DLL · aprovado | Sem execução no alvo |
| V042 | script UserOnce Reg | Script.cs | DLL · aprovado | Sem execução no alvo |
| V043 | script UserOnce Vbs | Script.cs | DLL · aprovado | Sem execução no alvo |
| V044 | script DefaultUser Cmd | Script.cs | DLL · aprovado | Sem execução no alvo |
| V045 | script DefaultUser Ps1 | Script.cs | DLL · aprovado | Sem execução no alvo |
| V046 | script DefaultUser Reg | Script.cs | DLL · aprovado | Sem execução no alvo |
| V047 | reject incompatible script | Main.cs e modifier | DLL · aprovado | Sem execução no alvo |
| V048 | component pass offlineServicing | Components.cs | DLL · aprovado | Sem execução no alvo |
| V049 | component pass windowsPE | Components.cs | DLL · aprovado | Sem execução no alvo |
| V050 | component pass generalize | Components.cs | DLL · aprovado | Sem execução no alvo |
| V051 | component pass specialize | Components.cs | DLL · aprovado | Sem execução no alvo |
| V052 | component pass auditSystem | Components.cs | DLL · aprovado | Sem execução no alvo |
| V053 | component pass auditUser | Components.cs | DLL · aprovado | Sem execução no alvo |
| V054 | component pass oobeSystem | Components.cs | DLL · aprovado | Sem execução no alvo |
| V055 | variant ScriptComputerNameSettings | ComputerName.cs | DLL · aprovado | Sem execução no alvo |
| V056 | variant PromptComputerNameSettings | ComputerName.cs | DLL · aprovado | Sem execução no alvo |
| V057 | variant DisableLockoutSettings | Lockout.cs | DLL · aprovado | Sem execução no alvo |
| V058 | variant UnlimitedPasswordExpirationSettings | PasswordExpiration.cs | DLL · aprovado | Sem execução no alvo |
| V059 | variant CustomStickyKeysSettings | Optimizations.cs | DLL · aprovado | Sem execução no alvo |
| V060 | variant ScriptWallpaperSettings | Personalization.cs | DLL · aprovado | Sem execução no alvo |
| V061 | variant CustomStartPinsSettings | Optimizations.cs | DLL · aprovado | Sem execução no alvo |
| V062 | variant CustomStartTilesSettings | Optimizations.cs | DLL · aprovado | Sem execução no alvo |
| V063 | variant CustomTaskbarIcons | Optimizations.cs | DLL · aprovado | Sem execução no alvo |
| V064 | variant BestAppearanceEffects | Optimizations.cs | DLL · aprovado | Sem execução no alvo |
| V065 | variant CustomEffects | Optimizations.cs | DLL · aprovado | Sem execução no alvo |
| V066 | variant CustomEditionSettings | ProductKey.cs | DLL · aprovado | Sem execução no alvo |
| V067 | variant ScriptPESetttings | Disk.cs | DLL · aprovado | Sem execução no alvo |
| V068 | variant InteractivePartitionSettings | Disk.cs | DLL · aprovado | Sem execução no alvo |
| V069 | variant IndexInstallFromSettings | Disk.cs | DLL · aprovado | Sem execução no alvo |
| V070 | variant NameInstallFromSettings | Disk.cs | DLL · aprovado | Sem execução no alvo |
| V071 | variant CustomPagingFileSettings | Disk.cs | DLL · aprovado | Sem execução no alvo |
| V072 | variant NoPagingFileSettings | Disk.cs | DLL · aprovado | Sem execução no alvo |
| V073 | variant CustomPartitionSettings | Disk.cs | DLL · aprovado | Sem execução no alvo |
| V074 | variant InteractiveTargetDiskSettings | Disk.cs | DLL · aprovado | Sem execução no alvo |
| V075 | variant FixedTargetDiskSettings | Disk.cs | DLL · aprovado | Sem execução no alvo |
| V076 | variant ScriptTargetDiskSettings | Disk.cs | DLL · aprovado | Sem execução no alvo |
| V077 | reject PE component conflict | Main.cs e modifier | DLL · aprovado | Sem execução no alvo |

## Limite conhecido e opções anteriormente adiadas

A biblioteca usa JsonTextReader em Optimizations.cs. O teste com token inválido foi rejeitado. Um objeto JSON contendo só a chave de abertura foi aceito. O consumidor registra LIMIT e não classifica a aceitação como validação correta. Antes de expor importação livre, usar parser estrito e validar a estrutura do layout. O mesmo cuidado vale para scripts, perfis de rede e XML de terceiros. A exceção da biblioteca pode conter dados da entrada.

As 34 exclusões históricas fazem parte das [470 entradas web mantidas](UNATTEND_PARITY.md). Nenhuma exclusão da interface foi convertida em filtro no assembly. Contas, segredos, alterações de disco, segurança, scripts e recursos dependentes da versão continuam no contrato original. Repetidores de formulário, fluxo web e interações de página não constituem propriedades adicionais dessa biblioteca. Esta medição não atribui paridade visual nem de instalação aos 470 controles.
