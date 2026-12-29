# Desenvolvimento do Nexus

Consulte [estado da integração e evidências](docs/INTEGRATION_140.md). Execute `git submodule update --init vendor/Schneegans` antes do build. Não recupere ramos flutuantes. Mantenha o gerador original como fonte de verdade. Atualize as duas matrizes com testes reproduzíveis. Preserve a trava de escrita física em BootEngine e na WPF. O worker GPL só pode ser compilado em laboratório isolado. Não redistribua binários nativos ou drivers enquanto a cadeia de licenças continuar aberta.

Na linha 1.4.0, continue `feat/full-integration-140`. Consulte [segurança de mídia](docs/DISK_SAFETY.md), [matriz](docs/TEST_MATRIX.md) e [licenças](docs/THIRD_PARTY_NOTICES.md). A autorização do proprietário cobre o VHDX novo e isolado do workflow hospedado. Não execute preparação de disco local, instalação do Windows ou a fila de destino no anfitrião. Preserve os checkpoints. Publicação bloqueada até homologação e aprovação do proprietário.

- Leia [estado e retomada](docs/PROJECT_STATUS.md), [prioridades](docs/ROADMAP.md) e o histórico da branch antes de editar. Confira também arquivos locais, branches remotas e logs do Actions do SHA em questão.
- Inicie a próxima versão em branch própria a partir da main. A 1.1.0 foi desenvolvida em `feat/windows-enhancement-1.1.0`. A base é ResetExplode v0.17, em C#, WPF e .NET 10 LTS para Windows x64. Preserve o namespace histórico para a ligação com o XAML. A branch de segurança é `backup/avalonia-v0.2.0-alpha.1`. Não desenvolva a implementação Avalonia nem refaça a importação.
- Fase 2 autorizada. Preserve a base aprovada em `backup/wpf-v0.3.0-alpha.1`. Windows x86 e Linux seguem adiados. O proprietário autorizou a integração à main e a Release privada v1.0.0 condicionadas aos critérios de segurança, estabilidade e distribuição.
- Trate falta de evidência, leituras inválidas ou incompletas e associações ambíguas como indisponíveis ou inconclusivas. Separe estimativas, catálogos, dados externos e medições locais.
- Inicie com privilégios do usuário. Exija prévia, consentimento específico, proteção contra sobrescrita e recuperação antes de operações sensíveis. Preserve backups pendentes em caso de erro. Não desative proteções do Windows, não versione segredos e não acesse dados de instalações ResetExplode.
- Não execute cargas intensas, testes destrutivos ou instalações de drivers. Limite operações administrativas aos ensaios autorizados de instalador e imagens descartáveis no CI hospedado. Use testes de lógica, arquivos temporários e navegação sem acionar operações. Registre o que exige hardware físico.
- O fluxo de entrega é [wpf-ci.yml](.github/workflows/wpf-ci.yml). Restaure, compile Release, teste `tests/Nexus.Wpf.Tests`, publique `src/Nexus.Wpf` self-contained para win-x64 e valide o EXE instalado, atalhos, atualização, reabertura e desinstalação no runner Windows. O ZIP é intermediário. Confira logs, soma SHA-256 e artefato da mesma revisão. Não aprove pela prévia ou por um workflow legado.
- Preserve as licenças, créditos e fontes. Não inclua drivers, SDKs ou bibliotecas sem permissão de redistribuição confirmada. Não altere o repositório original.
- Faça commits incrementais, atualize o estado e o changelog, publique a branch sem force push. Trate os artefatos de teste como públicos. Qualquer release, declaração de estabilidade ou mudança da branch principal requer autorização do proprietário.

Na 1.1.0, instale, atualize e desinstale apenas o Nexus no runner Windows descartável. Não automatize o computador anfitrião. Simule ações administrativas e não modifique outros aplicativos no CI. Preserve a tag v1.0.0 e a apresentação de febc59d. A autorização para v1.1.0 é condicionada à validação da distribuição EXE, segurança, documentação e testes.

## Continuidade após a 1.2.0

Leia o guia em docs/WINDOWS_ENHANCEMENT.md e docs/SENSORES.md. Mantenha separadas a descoberta de um pacote e a autorização para executá-lo. Confira a identidade na fonte, as proteções, o limite da fila e os testes em ControlTests.cs. Não habilite a expansão de escopos administrativos com base apenas na existência de um desinstalador. Teste operações sensíveis com provedores isolados. Nunca valide uma carga com margem térmica ou média antiga. Cada nova entrega precisa de autorização própria.

## Continuidade após a 1.2.2

A lógica térmica está em SensorMonitor, LoadGuard e StressPolicy. O Dispatcher só aplica snapshots para exibição. Não renovar o prazo com callbacks de tela. Não introduzir um segundo Computer. Testar falhas pela fonte controlada em SupervisorTests. Não iniciar carga no CI. A captura física de 59 °C em repouso e o aborto próximo de 63 °C são evidências da 1.2.1, sem comprovação da causa nativa. Registrar nova evidência por perfil e versão.

Verificar a presença efetiva de imagens na árvore WPF e nas capturas. Incluir licença e hash por ID ao ampliar BrandIndex. Nunca passar saídas livres do WinGet, segredos ou argumentos de usuário ao JournalLog. O histórico de operações protegido e os logs de diagnóstico são independentes. Preservar os limites de operação registrados no guia do Windows.

## Continuidade da 1.3.0

Leia docs/AUDIT_1.3.0.md, docs/BOOST.md e docs/UPDATER.md. O repositório já é público. Não introduza tokens no cliente ou em logs e não reescreva o histórico. Preserve o teste anônimo, a reabertura, o shader compilado no Windows SDK e os limites térmicos. Diferencie preferências gravadas, efeitos no jogo e medições físicas. A 2.0 segue no planejamento.
