# Nexus 1.4.0 • conformidade e integração

## Instalador privado do proprietário · 02/01/2027

Retomada em d891ab9. [Empacotamento 1988763](https://github.com/Gustavoxzz/Nexus/commit/1988763d804a8cbd70d9f9d2e828fd361b9b48ee), sem mudanças no produto e nas revisões fixadas. [Comando validado](PREVIEW_140.md) com os parâmetros `-PortableInno -OwnerCopy` em Windows x64. [Resultado do runner](https://github.com/Gustavoxzz/Nexus/actions/runs/53260031972/job/164936712259) com 431 arquivos de publicação conferidos, versão Inno 1.4.0-preview sem assinatura e cópia de 61.174.023 bytes em `C:\Nexus-Builds\Nexus-Setup-1.4.0-preview-x64.exe`. SHA-256 do exemplar descartável `2ad35384b62a5ce2a5e123f7f10acd77005bc28c9449e3f15c91695a85e29adc`. Nenhum instalador foi publicado ou executado. Para homologação, compilar na VM do proprietário e usar a soma gerada localmente. O motor nativo permanece separado e as restrições de montagem descritas abaixo continuam. [P0](https://github.com/Gustavoxzz/Nexus/actions/runs/53260031989) aprovado na verificação dos controles, com redistribuição bloqueada.

## Preview privado e montagem em VHDX · 02/01/2027

**Publicação bloqueada.** Retomada das duas branches em `d2e2312cc9615a1af3535b3f4a31976100e1e5ad`, posterior a e48a331. Produto fixado em `e0b2030307de477143ed77e5ecf4434feb127e69`, script em `5bdc5913bc1a867f789b4243b011f290a0700a39`. Compare os HEADs de `compliance/gplv3-p0` e `checkpoint/legal-140` antes de continuar. Não reverter a árvore ao commit do produto. [v1.3.0](https://github.com/Gustavoxzz/Nexus/releases/tag/v1.3.0) permanece Latest.

### Execução e limites

- [Falha recuperada](https://github.com/Gustavoxzz/Nexus/actions/runs/53166927105). O Rufus trata bootx64.efi com menos de 256 bytes como possível link quebrado e pode descartá-lo. cbe59ad usa 1.120 bytes sintéticos. O teste parou depois em “Isolated volume unavailable”. a4298dd normaliza o rótulo FAT32 e aceita diferenças de caixa no caminho da unidade, mantendo a identificação pelo arquivo virtual.
- Rufus 4.16.2445 em `bed2c33669048a432c7135441d8cbcae72fd315f`. O [processo separado](INTEGRATION_140.md) verifica executável e localização por SHA-256. O preview privado permite inspeção e cópia DD somente para novo arquivo com releitura. a7de588 acrescenta pré-análise de ISO x64 com SHA-256 informado antes de chamar o motor. Não autentica a assinatura da Microsoft. Sem extração arbitrária, acesso físico ou gravação USB.
- [Matriz Rufus](RUFUS_PARITY.md). 5/161 completos em laboratório (3,11%), 104 parciais, 13 ausentes, 39 bloqueados. Nenhum item homologado em produção. O EXE nativo não integra o instalador.
- Schneegans em `cd033fc466bf3ba68c0799eda70796cbb4b7114d`. [Matriz XML](UNATTEND_PARITY.md) de 390 para 392/470 (83,40%) com modo completo de cores e remoção Game Assist limitada ao build 10.0.27902.1000. Faltam 50 parciais, 7 ausentes e 21 bloqueados. Não há equivalência comprovada no Windows instalado.
- [Regressão Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/53252302396) em a7de588 com 483 aprovados, zero falhas ou saltos. 260 verificações diretas do Schneegans, contadas separadamente. e0b2030 ajustou apenas o script de preparação do componente privado. O ensaio local direcionado teve 178 aprovações e não substitui a execução Windows.
- [Compilação privada](https://github.com/Gustavoxzz/Nexus/actions/runs/53252516785) gerou Nexus-Setup-1.4.0-preview-x64.exe e conferiu 431 arquivos de publicação. SHA-256 desse exemplar efêmero sem assinatura `786834c41417666a6fbbc290e7d45692577aadd0b1468317b3428887c5ae3e84`. Sem upload. [Guia e roteiro](PREVIEW_140.md) para obter o hash da própria compilação. A receita pessoal usa pasta por usuário, diferente do provisionamento do CI.
- [Verificação P0](https://github.com/Gustavoxzz/Nexus/actions/runs/53252516557) e [fontes internas](https://github.com/Gustavoxzz/Nexus/actions/runs/53167055791). A reprodução em d2e2312 gerou SHA-256 `729ad70c013c03d2feaef3b311e79b2faaaf07117c34be7ab8be0fe2b32631b5`. Não representa o pacote final. Os [sete bloqueios](../compliance/blockers.json) permanecem. Não aplicar GPL global nem publicar.

### Evidência instalada

[Windows x64](https://github.com/Gustavoxzz/Nexus/actions/runs/53252361868/job/164912430993) em e0b2030 aprovado. Instalação limpa e atualização de 1.3.0 verificaram 431 arquivos e 150 avisos/metadados em cada passagem. Navegação e desinstalação passaram. O instalador desse ensaio tem 61.174.823 bytes, sem assinatura, SHA-256 `5e005123e9fbaccac548de631bdc4660298cc1049984dfc7f2cd1e437e017803`. É uma variante com imagem de ensaio fixada, distinta do preview privado.

Em ambas as passagens a DLL instalada gerou a resposta pelo Schneegans, validou IMG/DD, rejeitou localização ausente ou adulterada, cancelou durante a extração após escrita confirmada pelo Rufus e comprovou limpeza do estágio. A nova extração com ExtractISO e inserção sem sobrescrita passou pela releitura de EFI, GRUB, WIM e XML em VHDX GPT FAT32. Isso confirma a correção do teste bootx64.efi, sem certificar o arquivo sintético como inicializável. A chamada usou a DLL instalada, sem ensaio de cada clique. [Motores fixados e firmware](https://github.com/Gustavoxzz/Nexus/actions/runs/53252302333) aprovados com saídas 85, 87 e 87.

### Próxima ação

Obter ISO legítima x64 e o digest específico da Microsoft para testar a inspeção somente leitura na VM. A execução atual não dispunha de ISO oficial local nem /dev/kvm. Antes de ampliar a extração, validar a lista completa de destinos reais do Rufus, aliases, links, fluxos alternativos, colisões, respostas em Panther, espaço e falha de gravação no volume isolado. O manifesto atual de quatro arquivos é exclusivo da imagem sintética. Seguir o [roteiro](DEPLOYMENT.md) para verificar separadamente mídia, Secure Boot com cadeia assinada, Setup, OOBE, primeiro login e configurações. Não liberar USB nem distribuir antes da homologação e do fechamento de P0.

## Integração instalada · 01/01/2027

**Distribuição bloqueada.** As branches `compliance/gplv3-p0` e `checkpoint/legal-140` estavam em `5fb0f7e2f1bb53d4679c8b1b4829547747ae67ec`. A árvore de código avaliada é `b10bb6d1c77fd77f0ca6228331f75585d91ebd1b`. Comparar os HEADs antes de continuar. A versão [v1.3.0](https://github.com/Gustavoxzz/Nexus/releases/tag/v1.3.0) continua Latest.

- ec2954e e 7e6c6f1 · [componente independente](INTEGRATION_140.md) do Rufus `bed2c33669048a432c7135441d8cbcae72fd315f` com hash do executável e da localização gravado na DLL, leitura de imagem e WriteDrive de IMG para arquivo novo. Na [primeira execução](https://github.com/Gustavoxzz/Nexus/actions/runs/53156299636) o verificador de instalação falhou por análise de reflexão com AOT. O verificador usa o runtime gerenciado.
- a6a0acd e b10bb6d · biblioteca Schneegans `cd033fc466bf3ba68c0799eda70796cbb4b7114d`. Mantida a recusa de remoções de Family e Windows Hello por perfil. Seleção adicional só em sessão. Modo manual preservado e layouts gerados para QEMU com confirmação, restrição de alvo e pausa. [390 de 470](UNATTEND_PARITY.md) implementados na geração, 51 parciais, 8 ausentes e 21 bloqueados. Faltam 80. Em Windows instalado, 0 homologados.
- [Rufus](RUFUS_PARITY.md) · cinco completos em laboratório, 104 parciais, 13 ausentes, 39 bloqueados. Nenhum executável Rufus dentro do Inno. Sem escrita física. O modo DD preserva a imagem e não incorpora XML. A gravação de ISO com XML segue restrita ao executor de laboratório.
- [Firmware](https://github.com/Gustavoxzz/Nexus/actions/runs/53157085781) · códigos de saída observados no convidado 85 em SeaBIOS e 87 nas duas rotas OVMF com a resposta esperada. O ensaio de Secure Boot com aplicativo de diagnóstico não assinado foi negativo (Access Denied em FAT32 e Security Violation via NTFS). Sem execução de Windows Setup, OOBE ou validação física. Ambiente isolado sem /dev/kvm, sem ISO fornecida e com menos de 3 GiB livres. [Roteiro em VM](DEPLOYMENT.md).
- [Schneegans](https://github.com/Gustavoxzz/Nexus/actions/runs/53157085796) · 260 verificações diretas, 102 testes selecionados. Localmente passaram 193 casos de geração e serviços fora de WPF. [Reconstrução](https://github.com/Gustavoxzz/Nexus/actions/runs/53157085805) · 12 payloads AMX iguais sem assinaturas, 10 testes de políticas e 35 de sessão, e leitura da base USB alternativa. As suítes se sobrepõem.
- [Conformidade](https://github.com/Gustavoxzz/Nexus/actions/runs/53157085768) · 7 testes do bloqueio, 425 arquivos externos rastreados, 111 hashes de arquivos NuGet, 21 SVG e 15 correspondências EFI. Nenhuma alteração nas permissões ou nas releases históricas. [Bloqueios](../compliance/blockers.json) e [procedimento de proteção das tags](COMPLIANCE-AUDIT.md). Não aplicar licença principal até resolver titularidade e compatibilidade.
- Revisão de documentação `bc8abb38bf51256b069a7d9b082348258a583f40` · 2.389 registros no inventário. SBOM de referência CycloneDX 1.5 validado por esquema. TAR interno com 1.352 arquivos e 29 exclusões, SHA-256 `53e30dbca0503c3024f989da279ec5fece69ca99ceb6565c93abb53825649341`. Reconstrução cruzada Release Windows x64 da aplicação a partir do TAR extraído com DXC e SDK 10.0.405 concluída sem avisos. O TAR não inclui a árvore nativa do Rufus e não está liberado para entrega.

[Regressão Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/53157085796/job/164609034050) · 414 WPF, 1 consulta e download público anônimo, 45 Core e 4 de UI anterior. Total 464 aprovados, nenhuma falha ou salto. Nenhum ensaio em computador físico.

[Instalação Windows x64](https://github.com/Gustavoxzz/Nexus/actions/runs/53157085788/job/164609034120) · instalação limpa, atualização da 1.3.0, navegação, preservação de dados, reabertura e desinstalação aprovadas. Em ambos os casos foram conferidos 431 arquivos e 150 avisos/metadados. A DLL instalada gerou e validou XML offline, analisou uma IMG e usou o WriteDrive original do componente provisionado à parte. A cópia foi relida. Cancelamento anterior à gravação, recusa de repetição, ausência e adulteração do recurso foram verificados. Não houve operação USB, teste de cancelamento a meio da gravação ou clique automatizado no botão de cópia.

Instalador interno sem assinatura digital · 61.169.393 bytes · SHA-256 `dc23b7f0620e21c2bf87d694c0c412a374f43ecca44bdb0606954f3fe9dc2e4d`. Sem upload do binário. As revisões posteriores ao código testado alteram somente documentação e inventário.

**Próxima alteração funcional** · levar a integração ISO + XML do ensaio ao componente segregado usando uma área descartável confinada. Antes de admitir uma ISO diferente da fixture, revisar normalização dos nomes e colisões de extração, links, espaço livre, atalhos de dispositivo, caminhos alternativos, cancelamento e arquivos de resposta inclusive Panther. Exigir prova de releitura dos bytes após inclusão exclusiva, sem publicar o conteúdo nem autorizar gravação física. Conferir o [roteiro de Windows Setup](DEPLOYMENT.md) com mídia legítima em infraestrutura com espaço para VM. Manter a recusa de execução física mesmo se o boot isolado for aprovado.

## Retomada de 17521b7 • integração de 31/12/2026

**Não distribuir a 1.4.0.** As branches `compliance/gplv3-p0` e `checkpoint/legal-140` partiam de `17521b7c3e8d10959fc24b2eba4e61635354d6be`. Para retomar, comparar os dois HEADs com `git ls-remote origin refs/heads/compliance/gplv3-p0 refs/heads/checkpoint/legal-140`. Usar o mais recente válido sem retroceder as branches. [Latest](https://github.com/Gustavoxzz/Nexus/releases/latest) consultada em v1.3.0.

Os workflows pendentes de 17521b7 terminaram. Passaram [motores](https://github.com/Gustavoxzz/Nexus/actions/runs/52825720747), [fontes](https://github.com/Gustavoxzz/Nexus/actions/runs/52825720739), [teste integrado](https://github.com/Gustavoxzz/Nexus/actions/runs/52825720730) e [conformidade](https://github.com/Gustavoxzz/Nexus/actions/runs/52825720661). [Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/52824423882) passou em 397 testes WPF e falhou na consulta pública com HTTP 403. A mesma consulta anônima e o download passaram em [f030367](https://github.com/Gustavoxzz/Nexus/actions/runs/53060799891) e ea19442. Não houve mudança de token ou do cliente.

| Revisão | Resultado verificado |
|---|---|
| f030367, ea19442 | [Schneegans cd033fc](UNATTEND_PARITY.md) offline. Catálogo, chave, ativação, primeiro acesso opcional, ferramentas de convidados, políticas, fuso e mescla restrita. 382/470 campos de geração. Restam 45 parciais, 22 não iniciados e 21 bloqueados. Aplicação em Windows instalado 0/470. |
| ce612ad | [Rufus bed2c336](RUFUS_PARITY.md). Primeira montagem com XML, comparação por digest, recusa de repetição, divisão WIM e execução via SeaBIOS. OVMF falhou antes da leitura do disco. |
| 8306f37 | [Workflow do firmware e do leitor](https://github.com/Gustavoxzz/Nexus/actions/runs/53061963608). Boot UEFI configurado com duas unidades pflash. WPF e processo de leitura separados dos comandos exclusivos do ensaio. [Procedimento e limites](INTEGRATION_140.md). |
| ea19442 | [Regressão](https://github.com/Gustavoxzz/Nexus/actions/runs/53061649702) com 409 WPF, 1 online, 45 núcleo e 4 legados. Total 459, zero falhas e zero ignorados. 102 testes de Engine140Tests já incluídos. 260 verificações originais do Schneegans em separado, inclusive o XML de exemplo. Releitura de seis vetores DD. |
| ea19442 | [Fontes](https://github.com/Gustavoxzz/Nexus/actions/runs/53061649701). 1.345 arquivos, 29 exclusões, 12 módulos conferidos sem assinatura, quatro bibliotecas, 10 testes de substituição e 30 da sessão. Comparação da base USB alternativa aprovada. Não mudou a base do produto. |
| ea19442 | [Instalador interno](https://github.com/Gustavoxzz/Nexus/actions/runs/53061649722). Instalação limpa, navegação, atualização do instalador oficial 1.3.0, reabertura, preservação e desinstalação passaram. 431 arquivos e 150 avisos/metadados conferidos em cada cenário. EXE interno sem assinatura, 61.154.102 bytes. SHA-256 `a475847b1b4511d3a344dfb89d9d0ba0133f0f79488751598844f69ecd1a6317`. Sem executável Rufus. Não disponível para download. O teste público obteve a 1.3.0. Não foi possível testar a oferta pública da 1.4.0. |
| f89d7e4 | Guias, restrições, matrizes e origem dos componentes. Inventário atualizado dessa árvore com 2.383 registros. O SBOM CycloneDX 1.5 mantém 154 componentes. Ver [controle de licenças](https://github.com/Gustavoxzz/Nexus/actions/runs/53061963655) e [registro P0](../compliance/blockers.json). |

Validação local isolada da geração com SDK .NET 10, build win-x64 e processo de testes sem carregar WPF. Passaram 188 casos selecionados. Duas comparações iniciais incluíam espaços de formatação. Uma terceira detectou mudança de declarações de namespace durante a mescla. A correção preserva o contexto wcm. Verificação da origem dos motores, sete testes da trava, verificação de atribuições e esquema do SBOM aprovados. O patch nativo passou na verificação reversa do Git em cópias LF e CRLF.

Próxima ação técnica • consultar o resultado do firmware em 8306f37. Preservar a separação do leitor e do executor. Para aceitar uma imagem real revisar, em especial, o destino de cada entrada extraída, links, nomes alternativos, tratamento de erros e revalidação antes de identificar a mídia como íntegra. O canal atual de laboratório usa hashes fixos e não deve ser generalizado para escrita em USB. Não remover a trava de autorização. Sem ISO Windows de teste nem licença de instalação fornecida, a instalação completa e o Windows SIM continuam pendentes. Ver [roteiro](INTEGRATION_140.md).

## Continuidade em 30/12/2026 a partir de ff97b1a

Retomar pela ponta de `compliance/gplv3-p0`, espelhada em `checkpoint/legal-140`. Base `ff97b1a8f444ea1ebbcdc03a972780866a8a6475`, [CI aprovado](https://github.com/Gustavoxzz/Nexus/actions/runs/52776593763), [inventário](https://github.com/Gustavoxzz/Nexus/actions/runs/52776593763/artifacts/18252101791). A release pública Latest consultada continua v1.3.0. A 1.4.0 permanece bloqueada.

Os caminhos C:\Nexus-Upstream estão no computador pessoal, fora do ambiente de execução. Os gitlinks locais foram reutilizados. Schneegans cd033fc466bf3ba68c0799eda70796cbb4b7114d coincide com a revisão informada. Rufus bed2c33669048a432c7135441d8cbcae72fd315f continua fixado. A [revisão informada](https://github.com/pbatard/rufus/compare/bed2c33669048a432c7135441d8cbcae72fd315f...2d3f2ddb06b140c6002cd899bbd63ebe9a1c4cfe) é 15 commits posterior e altera 19 arquivos. Antes de atualizar, revisar validação de volume, limites de PE, MD5 e regras de sobrescrita na extração. Não aceitar substituição silenciosa de respostas.

- 0633db4 adicionou [candidata USB](compliance/usb-candidate.json). O leitor original na DLL recompilada passou na conferência do recurso descompactado e nas consultas de três fabricantes e seis produtos. Um aviso NU1510 da dependência System.Memory na recompilação. Sem substituição de DLL no produto. Ver [análise jurídica pendente](COMPLIANCE-AUDIT.md).
- b1b7b05 trata colisões de resposta na enumeração original do Rufus. Nove asserções passaram no trecho C isolado, com entradas vazias, duplicadas, limites e caixa mista. A validação de ponta a ponta exige o ensaio nativo do CI.
- 59a2487 corrigiu a interpretação de caminhos pelo teste de recursos do Schneegans e pelo exemplo original. Das 260 verificações diretas, 36 falharam no primeiro ensaio por separadores de diretório. Após o ajuste passaram 260, incluindo comparação exata do XML. Nenhuma mudança nos motores fixados.
- Ambiente de compilação isolado com SDK .NET 10.0.405, DXC Microsoft 1.10.2611 e shader cs_6_5. Compilação cruzada Release win-x64 do leitor, WPF com RufusLab e projeto de testes WPF sem avisos ou erros. As 45 verificações do núcleo passaram usando assemblies win-x64 e o SQLite nativo do próprio pacote no processo de teste. Antes, um teste falhou sem a DLL de sensores e cinco com o SQLite de Windows indisponível no ambiente. Os sete testes da trava, verificação de evidências e três controles locais da base USB passaram. Sem execução da interface WPF ou de drivers neste ambiente.
- [Fontes e base candidata](https://github.com/Gustavoxzz/Nexus/actions/runs/52824255470), [Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/52824423882), [motores](https://github.com/Gustavoxzz/Nexus/actions/runs/52824423634), [regressão](https://github.com/Gustavoxzz/Nexus/actions/runs/52824423553) e [conformidade](https://github.com/Gustavoxzz/Nexus/actions/runs/52824423592) estavam na fila sem runner atribuído ao registrar este ponto. Verificar também as execuções posteriores ao commit dos testes. Reutilizar os resultados quando concluídos. A evidência de 447 testes, SHA do instalador e demais validações abaixo é histórica.

Próximo passo imediato é verificar os jobs da branch, especialmente o XML vazio em UDF e a DLL candidata, e corrigir divergências. Manter [bloqueios](../compliance/blockers.json) até comprovar direitos e homologação. A base antiga ainda integra o produto. As matrizes permanecem em 368/470 campos de geração e 5/161 integrais de laboratório, sem atribuir paridade a testes adicionais. Não há ISO de instalação oficial autorizada ou hipervisor disponível neste ambiente. Seguir a [matriz de testes](TEST_MATRIX.md) em VM isolada antes de qualquer autorização física.

## Retomada a partir de e8d3325 · 30/12/2026

Usar a ponta de `compliance/gplv3-p0` ou o espelho `checkpoint/legal-140`. Última referência desta rodada para os binários WPF em e637c05, fontes em 5a91f31 e ensaios nativos em a3f9d67. Consultar também os commits posteriores com as matrizes e este documento. **Distribuição bloqueada.** v1.3.0 permanece Latest. Sem tag 1.4.0, certificado ou operação em hardware.

| Escopo | Evidência | Limite |
|---|---|---|
| [CI de conformidade](https://github.com/Gustavoxzz/Nexus/actions/runs/52775603427) | 7 testes da trava, 425 arquivos externos e 111 arquivos de pacotes com dois runtimes, 21 SVG, 15 EFI e bases PCI/USB | Auditoria interna. O teste em 89bf61e recusou a troca do aviso de build. O hash revisto em 8a38803 corrigiu a divergência. [Sete bloqueios](../compliance/blockers.json) abertos |
| [Regressão](https://github.com/Gustavoxzz/Nexus/actions/runs/52775170434) | 397 WPF, 1 online, 45 core e 4 legados, total 447 com zero falhas e zero ignorados. Mais 260 verificações diretas do Schneegans | Os 101 testes de Engine140Tests já constam nos 397. Não somar repetições de outras execuções |
| [Reconstrução interna](https://github.com/Gustavoxzz/Nexus/actions/runs/52775393891) | 1.336 arquivos e 29 exclusões. 4 DLLs MPL recompiladas da cópia extraída, 12 módulos com AMX correspondente, 10 testes após substituição de DLLs e 19 da cópia extraída | [Detalhes](COMPLIANCE-AUDIT.md). Compilação requer insumos externos e módulos assinados. Não comprova substituição de módulos com driver em execução |
| [Rufus e Schneegans](https://github.com/Gustavoxzz/Nexus/actions/runs/52775170398) | Leitura do marcador DD em ISO, proteção dos cinco caminhos de XML, extração nos volumes virtuais e divisão nativa de WIM acima de 4 GiB, cinco hashes após aplicação DISM | O Windows preparou os volumes de dados. Sem boot. O binário nativo não acompanha o Nexus instalado |
| [Rufus em a3f9d67](https://github.com/Gustavoxzz/Nexus/actions/runs/52775603429) | O adaptador de ensaio lê marcador e capacidade em GPT/VHDX, MBR/VHDX e MBR/VHD, com desmontagem e SHA-256 preservado. WIM recomposto e cinco hashes conferidos | 5/161 integrais de laboratório, 102 parciais, 13 não iniciadas, 41 bloqueadas. Importação de VHD/VHDX pela interface permanece bloqueada |
| [Instalação e atualização interna](https://github.com/Gustavoxzz/Nexus/actions/runs/52775170516) | Inno Setup 6.7.1 x64, Release self-contained. Instalação nova, atualização da 1.3.0, preservação e desinstalação. 431 arquivos e 150 avisos/metadados nas duas conferências | EXE temporário sem assinatura de 61.149.215 bytes. SHA-256 `8ab2628da77b8d95410e7d305658ea3359636df59327c31204b9284d0aba23b7`. Não há instalador 1.4.0 distribuído |

### Trabalho restante em ordem

1. Conferir [auditoria](COMPLIANCE-AUDIT.md) e [origens](UPSTREAM_LICENSES.md). Manter a licença principal em espera até validar titularidade e compatibilidade, assinaturas de módulos LGPL, usb.ids, termos transitivos, bootloaders e entrega de fontes. Preservar as 13 erratas, 98 registros de artefatos e 130 hashes verificados. Buscar cópia dos três candidatos indisponíveis apenas se houver uma nova fonte verificável. Bloquear qualquer tentativa de liberar por tag. A regra administrativa depende do proprietário.
2. [Schneegans](UNATTEND_PARITY.md) em cd033fc. Geração de 368/470 campos, 43 parciais, 34 não iniciados e 25 bloqueados. Confirmar XML no Windows SIM com a imagem correta. O modificador Components substitui o conteúdo do par, portanto manter a recusa de pares ocupados. Não executar XML com credenciais reais. Confirmar a limpeza opcional depois do primeiro login administrativo. Exercitar o WinPE interativo somente em VM.
3. [Rufus](RUFUS_PARITY.md) em bed2c33. Preservar a fronteira entre leitor de laboratório e produto. Avançar a partir de ExtractISO, WimSplitFile e IsBootableImage. O próximo passo é ligar o fluxo nativo à criação de um volume virtual controlado com validação da identidade, autorização de uso único, progresso e cancelamento antes de estudar o caminho privilegiado. Os comandos de ensaio não devem ser disponibilizados como API de produção.
4. [Homologação](TEST_MATRIX.md). Sem ISO oficial autorizada ou hipervisor aninhado comprovado. O runner ddded57 indicou VMMonitorModeExtensions e SecondLevelAddressTranslationExtensions falsos. O ambiente isolado não expôs /dev/kvm. Preparar ambiente autorizado com ISO oficial, VM UEFI/GPT com Secure Boot, VM BIOS/MBR quando aplicável, imagens originais e com XML, pt-BR/ABNT2, testes com e sem rede. Conferir chegada à área de trabalho e logs sem dados pessoais. Homologação física depende de autorização específica.
5. Retestar o candidato completo após os desbloqueios. Conferir documentação e fontes correspondentes ao mesmo commit antes de publicar. O cliente consultou a release pública 1.3.0 sem token. A atualização local por instalador em runner e uma atualização pública para 1.4.0 são ensaios distintos.

## Retomada de e8d3325 • 30/12/2026

Branches `compliance/gplv3-p0` e `checkpoint/legal-140`. Publicação suspensa. Latest v1.3.0.
O [CI de procedência](https://github.com/Gustavoxzz/Nexus/actions/runs/52687399631) passou em e8d3325. Conferir o manifesto gerado por compliance/origins.py antes de atualizar o SBOM. Distinguir contentHash do restore e SHA-512 do arquivo nupkg.
- [WPF f303c9c](https://github.com/Gustavoxzz/Nexus/actions/runs/52686294958) conferiu 431 arquivos e **149** avisos/metadados, instalação limpa e atualização da 1.3.0. EXE temporário sem assinatura, 61.132.444 bytes, SHA-256 `7d8e33662235459ec0aa2594a94a425c978539ab5ac9239276810b602d124bb9`. O teste online baixou a 1.3.0. Não houve oferta da 1.4.0.
- [Regressão f303c9c](https://github.com/Gustavoxzz/Nexus/actions/runs/52686294891) com 387 WPF, um online, 45 core e quatro legados. Total de 437. As 101 verificações de Engine140Tests fazem parte dos 387. Mais 260 verificações diretas da DLL original e seis casos WriteDrive somente em arquivos descartáveis.
- [Rufus d1b58e0](https://github.com/Gustavoxzz/Nexus/actions/runs/52686838035) com cinco conflitos de XML, dez geometrias e varredura nativa. [Fontes 9fa020f](https://github.com/Gustavoxzz/Nexus/actions/runs/52686496976) com 1.328 arquivos, 29 exclusões, SHA-256 `ca7dbed77746a9eb6bf1f6ab0a4f15d397c232d210682e6d820f8a6cc958f80c` idêntico no ambiente isolado e no Windows. Quatro DLLs MPL recompiladas e substituídas no processo de teste, dez verificações de política térmica. Doze módulos PawnIO com código compilado correspondente, sem comparar assinatura à compilação local. Sem carga de driver.
- [Schneegans](UNATTEND_PARITY.md) com 361/470 na geração. [Rufus](RUFUS_PARITY.md) com cinco integrais e 99 parciais no laboratório. Instalação completa em VM, homologação física e licenciamento pendentes.

## Registro de 3196418

Retomar em **compliance/gplv3-p0** ou checkpoint/legal-140. [Auditoria](COMPLIANCE-AUDIT.md) · [condições](LICENSING.md) · [build](BUILD.md) · [atribuições corrigidas](compliance/ERRATA.md).

Em 29/12/2026 a main pública permanecia em 6996e4c com a distribuição suspensa. A última release estável era v1.3.0. A errata foi acrescentada às 13 releases sem trocar anexos. Não aplicar GPLv3 até resolver os itens de compliance/blockers.json. Não liberar gravação física, uploads ou publicação manual.

- [Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/52627075757) e [regressão](https://github.com/Gustavoxzz/Nexus/actions/runs/52627075711) em 9a20cfc. 357 testes WPF, um online, 45 core e quatro legados, 407 sem falhas. Os 79 testes do adaptador já estão incluídos. Foram verificados instalação, atualização de 1.3.0, ACL, atalhos, navegação e preservação. Cache de ícones corrigido em 69fb0e8 após falha concorrente.
- [Laboratório](https://github.com/Gustavoxzz/Nexus/actions/runs/52627075695) em 9a20cfc. Rufus fixado em bed2c33 também no leitor. Verificados individualmente quatro caminhos de resposta em imagem de teste. Não houve criação de mídia de instalação funcional. [Matriz do leitor](RUFUS_PARITY.md) e [matriz do original](RUFUS_PARITY_MATRIX.md).
- Schneegans cd033fc com 260 verificações diretas. Cinco preferências e nove remoções com testes de geração. [137/470 campos completos na geração WPF](UNATTEND_PARITY.md). O [ensaio direto do gerador](UNATTEND_PARITY_MATRIX.md) é separado da homologação em Windows.
- Prosseguir pela conferência dos fontes, compilação e substituição dos módulos PawnIO e DLLs MPL, avisos do runtime, permissões de arte, código pré-compilado, complementos de fontes das versões antigas e proteção administrativa das tags. As ferramentas em _pawn precisam de revisão. Não contornar a assinatura do driver.
- Próxima frente de integração em laboratório após P0. Validar dependências do formulário e implementar novas famílias pelo adaptador, testar a normalização das entradas JSON, conferir caminhos alternativos na mídia e validar o motor nativo em disco virtual descartável com proteção de identidade. Não executar instalações no anfitrião. Homologar em VM e depois em hardware autorizado.

[Inspeção histórica aprofundada](https://github.com/Gustavoxzz/Nexus/actions/runs/52627920093) em 305b77d. Quarenta e três pacotes com hashes internos confirmados e três candidatos indisponíveis. Preservar os registros em docs/compliance. As seis verificações do gate incluem substituição de DLL com mesmo nome e adulteração de aviso. Ver [CI do inventário](https://github.com/Gustavoxzz/Nexus/actions/runs/52628548960).

## Checkpoint anterior

# Nexus 1.4.0 · projetos originais em laboratório · 29/12/2026

**Retomar em `feat/full-upstream-140`** ou no checkpoint `checkpoint/full-upstream-140`. Base preservada em `checkpoint/engines-readonly-140` no SHA 915fad5. A branch histórica `feat/windows-deployment-140` ficou em d399385 e `checkpoint/pre-functional-140` em 9d8108c. Main e release estável v1.3.0 preservadas. O repositório foi encontrado público. Nenhum binário novo publicado.

[Relatório técnico, operação e evidências](UPSTREAM_140.md) · [Rufus](RUFUS_PARITY_MATRIX.md) · [Schneegans](UNATTEND_PARITY_MATRIX.md) · [Revisão de licenças](UPSTREAM_LICENSES.md)

## Resultado reproduzível

- 3adfb50 fixa os projetos originais em vendor. 74cde51 compila e verifica ambos sem empacotamento. f62abb8 adiciona o consumidor independente. 1ab1700 e 8688de0 verificam recursos, imagens, dispositivos virtuais, passes e modelos. 6a58d75, bc8ef66 e 5b380cf ampliam e isolam testes nativos e gerenciados. c6befb3 documenta limites e licenças.
- [CI Windows aprovado](https://github.com/Gustavoxzz/Nexus/actions/runs/52553360807) em 5b380cf. 392 regressões aprovadas, 260 verificações diretas do gerador e quatro grupos nativos aprovados. Nenhum teste físico. Os 65 testes de integração repetidos no job gerenciado já fazem parte da suíte.
- Rufus v4.16 em bed2c336, 840 arquivos, solução original completa, processo x64 operacional independente. Os testes exercitaram 39 de 220 linhas técnicas da matriz. Os recursos do executável, as chamadas de teste e os efeitos em um sistema de destino são medidos separadamente.
- Schneegans em cd033fc, 78 arquivos. Geração offline pelas APIs originais em .NET 10. 73/73 campos com variação observada no XML, 28 modificadores, 10 catálogos, 35 recursos embutidos e exemplo idêntico. Não confundir com os 470 campos da interface web.
- Sem alteração de código da WPF, de permissões, instalador ou exposição nova ao usuário. O leitor histórico de outra revisão permanece separado. Não reaplicar a migração nem substituir os projetos por motores próprios.

## Próxima ação

1. Inicializar `git submodule update --init --recursive` e executar `python engines/upstream/verify.py`. Conferir o SHA dos últimos testes antes de modificar as revisões. Só documentação mudou desde o CI aprovado.
2. Para ampliar a comprovação prática, preparar laboratório dedicado com imagem de instalação autorizada e mídia virtual descartável. O fluxo nativo completo precisa de escolha e confirmação interativa. Não automatizar cliques, não remover proteções e não habilitar escrita física. Validar exportação, gravação, boot BIOS/UEFI, Secure Boot, WIM multipartes e instalação por edição até o primeiro login quando a infraestrutura permitir.
3. Validar StartPins com parser JSON estrito antes de qualquer futura entrada livre. O leitor original aceita um objeto truncado. Rever dados sensíveis, compatibilidade, Windows SIM e testes offline e online. Não executar conteúdo de XML no anfitrião.
4. Manter integração visual, comunicação entre motores e empacotamento fora desta etapa. Resolver a licença do conjunto e a proveniência dos recursos binários antes de distribuir. Não publicar nem substituir v1.3.0.

## Histórico do checkpoint anterior

# Nexus 1.4.0 · checkpoint de integração em 29/12/2026

[Relatório, decisões, commits e passos de retomada](INTEGRATION_140.md) · [Rufus](RUFUS_PARITY.md) · [Schneegans](UNATTEND_PARITY.md)

Branch `feat/full-integration-140`. Base `d399385` preservada em `checkpoint/pre-full-integration-140`. Manter 1.3.0 estável. Sem gravação física. Sem distribuição dos componentes GPL. Inicializar vendor/Schneegans antes de restaurar as dependências.

[Nexus-Setup-1.4.0-x64.exe](https://github.com/Gustavoxzz/Nexus/actions/runs/52501855829/artifacts/18137265997) · [SHA-256](https://github.com/Gustavoxzz/Nexus/actions/runs/52501855829/artifacts/18137017031) · [Capturas WPF](https://github.com/Gustavoxzz/Nexus/actions/runs/52501855829/artifacts/18137745130) · [Actions Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/52501855829)

Revisão do instalador [e75f0a2](https://github.com/Gustavoxzz/Nexus/commit/e75f0a2), 61049880 bytes. SHA-256 do EXE conferido no log de preparação, no arquivo de soma e no digest do artefato.

`371d2ae97c60b9b4c844fe8fa5f2894ffc6d56b768755658146f64e4533be7d6`

1. Retomar do checkpoint `checkpoint/engines-readonly-140` na branch de integração. Conferir os dois runs acima e executar `git submodule update --init vendor/Schneegans`. Não repetir a importação. Manter o bloqueio físico em ambas as camadas.
2. Antes de ampliar operações privilegiadas, fechar a revisão de licenças e definir com o proprietário as condições de distribuição GPL e oferta de fonte. Revisar também a origem do binário em tempo de execução, isolamento do leitor, limites de recursos, fuzz de imagens sintéticas e cancelamento no meio de uma leitura. A prova atual inicia o cliente compartilhado por um programa de contrato. Ainda falta testar a WPF com o worker instalado em laboratório.
3. Continuar pelo relatório de imagem completo do Rufus em modo de leitura e a decisão de layout por capacidade, tipo, arquivos grandes e alvo. A consulta atual só cobre famílias. Em seguida, projetar o canal privilegiado com autorização vinculada ao dispositivo, testar o gravador original exclusivamente em ambiente isolado autorizado e verificar falhas de energia, reconexão, retirada e retomada. Não liberar escrita em dispositivos reais.
4. Na matriz XML, priorizar importação fiel, edição, contas com gestão segura de segredos, rede, scripts, componentes e conflitos. Preservar validações e revisar possíveis efeitos de política no destino. Os campos bloqueados precisam de decisão técnica individual. Não habilitar alterações que reduzam a segurança por padrão.
5. Sem Windows SIM, catálogo da imagem, ISO oficial 25H2 pt-BR autorizada e VM de instalação fornecidos, não houve validação de Setup até o primeiro login. Seguir [Deployment](DEPLOYMENT.md) e [matriz de ensaios](TEST_MATRIX.md) em laboratório com snapshots. Ainda faltam UEFI+FAT32 e NTFS, UEFI:NTFS, BIOS/MBR, Secure Boot, Windows e Linux reais, DD, Windows To Go, persistência, rede online/offline e mídias com e sem resposta. Teste em dispositivo físico depende de autorização específica posterior.

## Registros anteriores

# Retomada · segunda compilação experimental 1.4.0 · 28/12/2026

[Relatório e instalador](FUNCTIONAL_140.md) · [CI](https://github.com/Gustavoxzz/Nexus/actions/runs/52369975493) · revisão compilada `597e518` em `feat/windows-deployment-140`. Checkpoint inicial `checkpoint/pre-functional-140`. 327 testes aprovados, zero falhas ou ignorados. A publicação permanece bloqueada. Última estável v1.3.0.

P0 parcial, 54 integrais entre 470 na geração. P1 validada apenas em laboratório para particionamento GPT/MBR FAT32, processo filho MBR e divisão e reconstrução de WIM de dados acima de 4 GiB. Sem worker físico elevado. P2 parcial, relatório de fila, retorno WinGet e modo offline simulado. P3 sem Windows SIM, boot e instalação em VM. P4 pendente. P5 entregue para testes, sem assinatura.

Próxima ação em VM isolada com mídia autorizada do Windows 11 25H2 x64 pt-BR. Seguir o [procedimento SIM](DEPLOYMENT.md), validar os passes no índice escolhido, inicializar a mídia e testar primeiro login com e sem rede. Não habilitar formatação física. Continuar a integração MIT e a revisão das dependências por SKU.

## Histórico da primeira compilação


[Relatório, artefatos, capturas e SHA-256](DEV_1.4.0.md) · [CI Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/52365830846)

Branch `feat/windows-deployment-140`. Revisão compilada `a94013c`, último código funcional `45d3b1a`, ensaio ISO `036be4f`. Commits seguintes de documentação e evidências. 278 testes aprovados. Versão 1.4.0 experimental. Main e Latest v1.3.0 preservados. Backup `backup/pre-deployment-boot-2435b73`, checkpoints `checkpoint/deployment-p2-140` (02e5ce4) e `checkpoint/boot-creator-fat32-140` (a5de706).

P0 concluída para o escopo distribuído. P1 a P4 integradas parcialmente. P5 validada em CI para o escopo da [matriz](TEST_MATRIX.md). P6 com instalador de laboratório. Publicação estável bloqueada.

**Próxima ação** — abrir um projeto Personalizado em laboratório Windows isolado com ISO oficial Windows 11 25H2 x64 pt-BR e SHA conferido. Validar o XML com Windows SIM, testar a divisão de WIM maior que 4 GiB e boot UEFI em VM descartável, depois repetir com Gaming, rede indisponível e fila habilitada. Registrar revisão, hash e logs. Não habilitar formatação, alterar proteções ou publicar antes de homologação e aprovação do proprietário.

Revisar os campos pendentes na [matriz](UNATTEND_PARITY.md), as políticas de primeiro login, aquisição de GPU, instalação autenticada do Nexus e compatibilidade por edição. Assinatura digital, worker elevado seguro, estratégias de boot adicionais, ensaios de remoção real, múltiplos DPI e validação física seguem pendentes.

# Nexus 1.3.0 — Foundation & Quality Update

[Release](RELEASE_1.3.0.md) · [Auditoria](AUDIT_1.3.0.md) · [CI Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/52288234757)

Branch `feat/foundation-quality-130`, revisão `34340be`. 246 testes aprovados. Windows x64, .NET 10, WPF. A distribuição é pública e sem token. Os registros de acesso privado abaixo são históricos. Para migrar consulte o [atualizador](UPDATER.md).

**Retomada** — comparar a tag com main, conferir Latest e a soma publicada. Registrar medições autorizadas de PresentMon e Siege, RTX, sensores Intel, memória, planos e restauração no Windows cliente. Testar a próxima atualização com UAC interativo. Não iniciar a 2.0 sem nova instrução.

---

## Histórico de entregas

# Nexus 1.2.4 · [Updater Hotfix](RELEASE_1.2.4.md)

Branch fix/updater-124, revisão 741b95c, 239 testes. Em **Windows → Atualizações → Configurar autenticação**, valide e salve a credencial no cofre do perfil Windows. O Nexus exibe as versões, a data, as notas, o tamanho, a conexão, o acesso e o progresso. [Guia de atualização e diagnóstico](https://github.com/Gustavoxzz/Nexus/blob/main/docs/UPDATER.md).

A página anterior dependia da criação manual de uma credencial e bloqueava também a consulta em modo administrador. A 1.2.4 separa consulta e instalação, invalida dados após falha e abre a última release estável no navegador padrão. A conta no navegador precisa de acesso próprio ao repositório privado.

O arquivo conferido permanece bloqueado para escrita até o início da instalação. O Nexus aguarda o encerramento da janela e libera seu mutex antes de chamar o Inno Setup. A instalação exige confirmação em sessão comum sem cargas ou operações ativas.

Se a consulta da 1.2.3 falhar, baixe o instalador desta release uma vez, mantenha a pasta anterior e configure o acesso na 1.2.4.

# Nexus 1.2.3 — PC Boost Update

Criado e desenvolvido por Gustavo Stelzer

Abra **Otimização → Nexus Boost** para consultar a RAM, escolher aplicativos em segundo plano e reduzir a memória residente sem encerrá-los. Analise temporários antes de confirmar exclusões. Para jogos, autorize uma sessão por vez e confira as mudanças reversíveis no histórico.

A seleção de GPU por jogo, HAGS, capturas, Modo de Jogo e P2P abrem as telas oficiais do Windows. Sem perfil Unreal validado. DNS apenas para consulta. A redução de RAM é temporária e pode aumentar falhas de página. A exclusão de arquivos é definitiva. Energia e prioridades podem afetar temperatura ou autonomia. Sem garantia de ganho de FPS ou ping.

[Guia, compatibilidade e restauração](https://github.com/Gustavoxzz/Nexus/blob/main/docs/BOOST.md) · [Instalação](https://github.com/Gustavoxzz/Nexus/blob/main/docs/INSTALLATION.md) · [Licenças](https://github.com/Gustavoxzz/Nexus/blob/main/docs/THIRD_PARTY_NOTICES.md)

A revisão `f908668` passou em [231 testes no Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/51603943969). O CI verificou a instalação, 22 páginas, 8 abas da central Windows, 6 seções do Boost, a atualização da 1.2.2 oficial, reabertura, preservação de dados e desinstalação. A limpeza automatizada foi restrita a arquivos temporários de teste. Energia e ajustes administrativos usam simulações ou validações de parâmetros. O runner não alterou a rede nem iniciou carga física.

Ainda requerem validação em Windows cliente autorizado a redução de working set real, a alternância e recuperação de planos, as sessões de jogos, os serviços, o cache de entrega, a energia de adaptadores e a atualização pela interface com credencial pessoal. O problema conhecido de RTX/DXR permanece no planejamento da 1.3.0.

Feche o Nexus e execute **Nexus-Setup-1.2.3-x64.exe** na pasta anterior. Windows x64, .NET 10 incluído. Instalador sem assinatura digital. Mantenha as proteções do Windows ativas.

60663047 bytes · SHA-256

`fd2dd1c3c45c693212af32e1d78e38221980656a512e369a4c79c571c3a42a9e`

## Retomada

Branch feat/pc-boost-123. Antes de qualquer expansão, reproduza os pontos pendentes em laboratório autorizado e confira o SHA do instalador na release. O diário do Boost fica separado do histórico da central Windows.

## Histórico

# Nexus 1.2.2 · [Full Control Refinement](RELEASE_1.2.2.md)

Branch fix/full-control-122, revisão 3234fd7, 208 testes. A 1.2.2 separa a coleta e a supervisão térmica da interface, registra eventos em **%LOCALAPPDATA%\Nexus\Logs** e diferencia falhas do WinGet de restrições por elevação. Veja [diagnóstico sem carga](https://github.com/Gustavoxzz/Nexus/blob/main/docs/SENSORES.md).

A 1.2.1 dependia de uma continuação do ThreadPool e do Dispatcher para publicar as leituras. A confirmação do supervisor ocorria depois das atualizações visuais. Corrigimos essa dependência compartilhada pelo stress e pelos benchmarks. A validade permanece em quatro segundos. A reprodução controlada cobre atraso da interface, perda e recuperação de leitura. O motivo exato do incidente físico no i5-10400T permanece inconclusivo. CPU Package continua informativo para a UHD 630.

O Software Center mantém 96 aplicativos em 12 categorias, com filtros temáticos, consulta individual, diagnóstico do alias por perfil e 21 vetores licenciados disponíveis offline. Veja [origens e limitações por aplicativo](https://github.com/Gustavoxzz/Nexus/blob/main/docs/LOGOS.md). WinGet requer sessão comum. Não houve instalação de terceiros ou validação do cliente WinGet no computador do proprietário.

Escopo reduzido às correções prioritárias. As expansões do Windows Full Control, as imagens restantes e a retomada parcial de downloads ficam pendentes. Veja o [roadmap](https://github.com/Gustavoxzz/Nexus/blob/main/docs/ROADMAP.md).

No runner, 6 ícones locais e 17 vetores adicionais identificaram 23 aplicativos, com 73 monogramas. A cobertura local varia por instalação. O CI confirmou os logos de Steam e Battle.net na interface.

# Nexus 1.2.1 · [Hardware & Software Center Update](RELEASE_1.2.1.md)

Branch feat/hardware-center-121, revisão 0ed9c1a, 186 testes. A **pré-verificação** mostra as exigências da seleção e permite copiar o diagnóstico sem iniciar carga. CPU e RAM usam a proteção da CPU. O teste gráfico exige leitura própria associada ao adaptador selecionado. O teste combinado verifica ambas.

Na 1.2.0, a ausência de sensor gráfico já não bloqueava CPU isolada. Corrigimos a possibilidade de o renderizador usar outro adaptador e a validação de um limite de CPU em testes exclusivamente gráficos. A origem do bloqueio específico do i5-10400T ainda depende do diagnóstico em repouso. Para combinações reconhecidas de Comet Lake e vídeo integrado, CPU Package é apenas contexto térmico. Não há homologação física nem liberação de carga gráfica com base nessa referência.

O **Software Center** abre em cards por categoria e preserva a opção de lista. São 96 aplicativos em 12 categorias. A apresentação usa ícones locais quando disponíveis ou iniciais. Nenhuma marca de terceiros foi empacotada. Use **Verificar** nos itens detectados para consultar atualizações pelo WinGet. Resultados externos ao catálogo continuam restritos à consulta.

No runner, a inspeção dos 96 itens encontrou 6 ícones locais e 90 monogramas. Os testes de navegação verificaram a troca de visualização, a persistência, a seleção de dois cards e a abertura do diagnóstico sem carga. WinGet indisponível no runner. Ações de terceiros e cargas físicas não foram executadas.

# Nexus 1.2.0 · [Windows Full Control Update](RELEASE_1.2.0.md)

Branch feat/windows-control-120, revisão c167c36, 166 testes. O **Software Center** reúne 96 aplicativos em 12 categorias, favoritos, listas JSON e pesquisa na fonte WinGet. A fila de desinstalação é limitada a 47 IDs após verificação local. Resultados online fora do catálogo ficam disponíveis para consulta.

**Debloat** oferece seis perfis, seleção de até 20 alvos por operação e 21 identidades AppX candidatas. A elegibilidade depende do Windows, do usuário e das dependências. Não há remoção direta do Edge, WebView2, Store ou Gaming Services. A reinstalação não garante a recuperação dos dados.

**Recuperação** agrupa diário DPAPI, reversão de preferências compatíveis, consulta e solicitação de pontos de restauração e revisão de aplicativos que voltaram. A análise de temporários é somente leitura. O [guia](https://github.com/Gustavoxzz/Nexus/blob/main/docs/WINDOWS_ENHANCEMENT.md) explica o que é interno, delegado ao Windows ou adiado.

A proteção térmica e o [diagnóstico de sensores](https://github.com/Gustavoxzz/Nexus/blob/main/docs/SENSORES.md) da 1.1.3 foram mantidos. O teste no i5-10400T ainda está pendente. Não houve remoção real de terceiros nem validação de desempenho em jogos no CI.

Retomar pela [auditoria da 1.2.0](AUDIT_1.2.0.md) e validar as operações pendentes em Windows cliente descartável autorizado antes de ampliar o escopo.

# Nexus 1.1.3 · [Sensor Compatibility Fix](RELEASE_1.1.3.md)

Branch fix/sensores-112, revisão be82e11, 142 testes. Em **Sensores → Diagnóstico CPU**, consulte o serviço PawnIO, a versão e o caminho registrado, o acesso ao dispositivo e as leituras. Copie o relatório sem iniciar uma carga.

A detecção considera o serviço no DriverStore. A margem até TjMax e agregados antigos não autorizam cargas. Temperatura ausente, inválida, vencida ou no limite mantém o bloqueio. [Guia de diagnóstico](https://github.com/Gustavoxzz/Nexus/blob/main/docs/SENSORES.md).

A validação física no i5-10400T com PawnIO 2.2.0 permanece pendente. A causa específica da falha nessa máquina ainda não foi confirmada.

# Nexus 1.1.2 · [Sobre o Nexus](RELEASE_1.1.2.md)

Revisão ace40d3 em feat/sobre-gustavo. A validação do atualizador online com conta privada segue pendente.

# Nexus 1.1.1 · Quick Actions Update

[Notas, CI e pendências](RELEASE_1.1.1.md). Branch feat/quick-actions-1.1.1, revisão 6045caa. Validar em seguida os dois painéis do Windows e a atualização integrada com conta autorizada.

# Nexus 1.1.0 · Windows Enhancement Update

Branch feat/windows-enhancement-1.1.0, revisão validada `04d211e`. [CI e resultados](https://github.com/Gustavoxzz/Nexus/actions/runs/51302156947). [Release privada](https://github.com/Gustavoxzz/Nexus/releases/tag/v1.1.0) e [notas](RELEASE_1.1.0.md). A versão anterior continua em [v1.0.0](https://github.com/Gustavoxzz/Nexus/releases/tag/v1.0.0), commit 6d9ec73. A integração 1fe5320 contém 6b6510e e a apresentação da main até febc59d.

## Publicação confirmada

A [publicação privada](https://github.com/Gustavoxzz/Nexus/actions/runs/51303547196) em 23/12/2026 marcou v1.1.0 como a versão mais recente e conferiu os dois arquivos após novo download. A tag aponta para o commit do binário. A main inclui também as notas e capturas de tela do commit `805d571`. O workflow de publicação está em `release/nexus-1.1.0`, commit `e9cfc52`. A distribuição oficial é o EXE de 60.575.825 bytes registrado na release. Builds posteriores do mesmo código podem gerar outra soma.

Foram aprovados 133 testes e verificados 22 destinos de navegação, 8 abas e o ciclo do instalador. A 1.0.0 era portátil. O ensaio de upgrade utilizou seus binários oficiais em uma instalação criada no runner. Consulte o [guia de instalação](INSTALLATION.md) antes de migrar.

A [nova execução na main](https://github.com/Gustavoxzz/Nexus/actions/runs/51303532987) também passou, incluindo os mesmos 133 testes e a validação do instalador. Ela não substitui o EXE já publicado. O [workflow legado da tag](https://github.com/Gustavoxzz/Nexus/actions/runs/51303539935) é uma verificação separada.

## Retomada

1. Abra nova branch a partir da main. Confira a tag, o [SHA-256](RELEASE_1.1.0.md) e os logs acima.
2. Siga o [roteiro físico](AUDIT_1.1.0.md). Comece pela instalação e pelas telas de leitura. A validação física anterior pertence à 0.3.0.
3. Em ambiente descartável, priorize recuperação, operações AppX e WinGet e o ciclo de atualização privada com uma release posterior. Consulte o [guia técnico](WINDOWS_ENHANCEMENT.md) e o [roadmap](ROADMAP.md).

## Histórico anterior à 1.1.0

<details>
<summary>Versões anteriores, testes e instruções para os antigos pacotes ZIP</summary>

## Validação física inicial concluída

O proprietário informou aprovação dos 15 itens em um computador físico com a versão 0.3.0-alpha.1. Foram aprovados inicialização, identidade e layout, identificação de CPU, GPU, RAM e discos, utilização, temperaturas, gráficos, navegação pelas 21 páginas, temas, persistência, exportação de relatórios, consumo de recursos e fechamento com reabertura. A configuração da máquina e os valores brutos não foram fornecidos. A aprovação não abrange cargas intensivas, drivers, alterações administrativas ou as mudanças posteriores da Fase 2.

Base preservada no GitHub em `backup/wpf-v0.3.0-alpha.1` no commit `c4553a4`, com o código de `12dd8b9`. A meta autorizada é uma Release privada 1.0.0 após as verificações de segurança, estabilidade e distribuição.

## Histórico da primeira entrega

## Evidências de entrega

**Alpha pronta para validação manual em 22/12/2026.** A [execução 10](https://github.com/Gustavoxzz/Nexus/actions/runs/51185501135) aprovou o [commit 12dd8b9](https://github.com/Gustavoxzz/Nexus/commit/12dd8b915501356d973852c91e39970232ac4ab5). A atualização de documentação posterior não altera o pacote. Naquela execução não houve avaliação física.

| Verificação | Resultado confirmado |
|---|---|
| Release WPF Windows x64 | 0 erros e 0 avisos. A consulta NuGet não apontou pacotes vulneráveis nas fontes do CI. |
| Testes WPF | 39 aprovados, 0 falhas, 0 ignorados. |
| Publicação | `Nexus.exe` PE x64, Microsoft.NETCore.App e Microsoft.WindowsDesktop.App 10.0.16 incluídos. |
| Inicialização do ZIP extraído | Janela Nexus aberta, 21 páginas selecionadas e retorno ao dashboard. Tema claro e escuro gravados em JSON no perfil descartável. |
| Revisão visual | Na [captura do runner](https://github.com/Gustavoxzz/Nexus/actions/runs/51185501135/artifacts/17601780727), filtros separados e consumo indisponível indicado por traço. As leituras são da VM. |
| Download | [Nexus-Windows-x64.zip](https://github.com/Gustavoxzz/Nexus/actions/runs/51185501135/artifacts/17601487435), 70.024.235 bytes. Expiração prevista para 05/01/2027 às 22h25 UTC. |

O ZIP baixado passou na leitura integral de 561 entradas e na conferência do executável, runtimes e avisos. O SHA-256 local coincide com o resumo do job e o digest do artefato.

```text
4eeea46afe8fec4415d2acb50e7ed3d052a68d8848389d58cbc80b6dc070980b
```

Extraia todo o conteúdo em uma pasta nova. Execute `Nexus.exe` como usuário comum, sem instalar o .NET separadamente. Consulte o [README](../README.md) e o [checklist](#teste-em-hardware-físico).

### Como o pacote é validado

O runner Windows Server 2022 usa o SDK .NET 10 para restaurar, compilar Release, rodar xUnit, consultar vulnerabilidades e publicar para `win-x64` em pasta self-contained. O script de pacote recolhe avisos, confere a arquitetura PE, os dois runtimes integrados, arquivos essenciais, restrições de redistribuição e integridade de cada arquivo após extração. A automação do Windows abre o executável extraído, verifica o título e a resposta da janela, seleciona telas e captura o dashboard. O ZIP de teste fica no Actions por até 14 dias. A prévia tem retenção de 3 dias.

O teste de navegação verifica seleção de controles. Ele não mede precisão do inventário, qualidade visual em cada resolução, funcionamento de cada botão ou estabilidade sob carga. O CI usa arquivos temporários e entradas de teste para verificar lógica. Nenhum valor desses testes é uma leitura da máquina do usuário.

## Origem e histórico

| Referência | Estado encontrado |
|---|---|
| `main` e `backup/avalonia-v0.2.0-alpha.1` | `60e6b4b` na retomada. Implementação anterior preservada. |
| `backup/pre-reset-migration-20261222` | `ede887e`, anterior à primeira migração. |
| `feat/wpf-reset-v016` | `b0f62af`, etapa intermediária. |
| `feat/wpf-reset-v017` | Importação em `6e21a51`, proteções em `f607c4b`, correção do import System.IO e do carregamento NVML em `20fc395`. Cópia de trabalho limpa na retomada. |

A [referência original](https://github.com/Gustavoxzz/Nexus/actions/runs/51130511433) já havia compilado. A árvore do commit original `d5df989fac07141c17aaa3262bddab2ac196cd29` contém 67 arquivos C#/XAML, todos com caminho correspondente em `src/Nexus.Wpf`. Os dois arquivos adicionais são `MainWindow.About.cs` e `TrustedPublisher.cs`. A comparação de caminhos não comprova equivalência de comportamento nem a estratégia de mesclagem. O ZIP antigo e alterações locais da sessão anterior não estavam disponíveis para nova comparação.

A [execução 3](https://github.com/Gustavoxzz/Nexus/actions/runs/51132299159) falhou na compilação dos testes. A [execução 4](https://github.com/Gustavoxzz/Nexus/actions/runs/51132843589) já havia passado com 18 testes e 12 seleções de páginas. Somente a captura de tela era preservada. Na retomada, a [execução 6](https://github.com/Gustavoxzz/Nexus/actions/runs/51183132456) exigiu revisão da licença Mono, a [7](https://github.com/Gustavoxzz/Nexus/actions/runs/51183835304) identificou a exceção Windows no teste de arquivo bloqueado e a [8](https://github.com/Gustavoxzz/Nexus/actions/runs/51184264372) detectou o utilitário do runtime `createdump.exe`. O CI agora confere sua origem pelo SHA-256 do pacote Microsoft.NETCore.App.Runtime.win-x64.

A [execução 9](https://github.com/Gustavoxzz/Nexus/actions/runs/51184737574) publicou o primeiro ZIP verificado na retomada. A captura de tela revelou sobreposição de filtros na largura mínima e consumo de CPU exibido como zero na falta de leitura válida. A revisão seguinte corrigiu esses problemas, removeu os valores pré-definidos do controle de energia da GPU sem suporte e acrescentou uma verificação de tema no perfil descartável do runner.

### Alterações por revisão

| Commit | Alteração |
|---|---|
| `02b63fe` | Telemetria ausente, resumo de saúde, resultado inconclusivo e verificação dos cálculos DXR. |
| `7a9299d` | Publicação, coleta de avisos, verificação do ZIP extraído e upload privado. |
| `e938483` | Licença do Mono e atribuições MIT por pacote. |
| `845ce6e` | Backup antes de modificar o sistema, controle de caminhos, arquivos temporários, confirmações e bibliotecas nativas. |
| `c59fec0` | Supervisão térmica durante benchmarks, cancelamento e proteção das preferências. |
| `8915bad` | Origem do utilitário do runtime, separação dos workflows e navegação completa sem conexão automática ao RGB. |
| `12dd8b9` | Controles do painel, consumo de CPU indisponível, limites de energia da GPU e persistência do tema. |

## Cobertura funcional

| Módulo implementado | Evidência automática e limites |
|---|---|
| Dashboard, navegação e janela | Abertura e seleção pelo UI Automation. Escala, maximização, vários monitores, contraste, teclado e duração de sessão dependem de teste físico. |
| Hardware, sistema operacional, CPU, GPU e RAM | Coletores WMI, DXGI, LibreHardwareMonitor e NVML. Testes de catálogo ambíguo, carga inválida, ausência de evidência e classificação de gargalo. Conferir identificação, capacidade e telemetria no PC. |
| Sensores e temperaturas | Testes de valores ausentes, não finitos e limites. A coleta descarta o valor anterior de sensores que deixaram de responder. Temperaturas internas podem exigir driver e permissões. Sem leitura confiável, a carga correspondente fica bloqueada. |
| Armazenamento e saúde | Testes de associação por série única, estado desconhecido e resumo com alertas. RAID, USB, NVMe e permissões alteram a disponibilidade. SMART inconclusivo não garante integridade. |
| Superfície e desempenho de disco | Cancelamento antes da abertura e fórmula de pontuação testados. A varredura lê blocos de 4 KB, pode exigir elevação e aguarda uma leitura em curso para cancelar. O modo rápido usa amostras. Uma falha de leitura não identifica sozinha a causa física. O benchmark grava em arquivo temporário. Sem ensaio real de E/S intensiva. |
| Benchmarks, stress e OC | Cálculos e critérios térmicos testados sem aplicar carga. DXR tem testes de mediana, variação e quadros, mas o compilador nativo DXC está excluído. O benchmark DXR fica indisponível no pacote. Nenhum resultado de desempenho ou estabilidade foi medido. |
| Jogos, overlay e gargalos | Chaves e padrões do overlay, VDF e dados insuficientes cobertos. FPS estimado, valores da API e medições locais têm origens distintas. ETW e o overlay sobre jogos reais precisam de validação. |
| Manutenção, drivers, RGB e rede | Há código de inventário, alteração do Windows, WinGet, gerenciamento de processos e dispositivos. Testes de domínio HTTPS e nome de assinante. Não houve instalação, remoção, alteração de energia, RGB, teste de rede ou validação de assinatura em hardware. |
| Configurações e relatórios | JSON próprio em `%APPDATA%\Nexus\Wpf`, chave opcional protegida por DPAPI, eventos de stress em memória. Testes de arquivo bloqueado, JSON danificado, campos de série e escape HTML. O relatório ainda pode conter nome do PC e identificadores. Diálogos e reabertura manual pendentes. |
| Backups e restauração | Testes de caminhos, recusa de destino existente, falha de persistência e preservação do arquivo anterior. Há backups específicos de inicialização, ajustes, COM, drivers e Steam. Não há garantia de recuperação integral. Registro e dispositivos reais não foram modificados. |

## Limites da Alpha

- Execução com o token atual. O botão ADMIN reabre todo o processo com elevação após consentimento. A Alpha não é assinada. Não contorne proteções do Windows.
- A observação térmica usa o processo da interface. Interrupções do driver, leituras congeladas ou travamento da janela ainda exigem avaliação. Não há supervisor independente. Limites máximos de 95 °C para CPU e 88 °C para GPU não substituem limites inferiores do fabricante. O monitoramento durante a cena GPU pode mudar os tempos de quadro.
- O pacote não inclui driver PawnIO, drivers seriais, SDK Corsair, NVML ou DXC nativos. Os módulos PawnIO incorporados ao LibreHardwareMonitor têm avisos próprios. Os auxiliares nativos de depuração do TraceEvent também foram excluídos. Consulte [licenças e fontes](THIRD_PARTY_NOTICES.md).
- Persistência e restauração exigem permissões. Uma interrupção pode deixar backups pendentes ou arquivos temporários. Ainda faltam testes isolados de concorrência, alteração externa de destinos, links de sistema de arquivos, recuperação após falha e múltiplos adaptadores iguais.
- O CI não substitui auditoria completa de segurança, de licenças ou homologação de hardware. A próxima revisão deve usar a [lista de prioridades](ROADMAP.md).

## Teste em hardware físico

1. [ ] Anote SHA, versão do Windows x64, escala da tela, CPU, GPU e drivers. Confira o hash do ZIP e extraia em pasta nova.
2. [ ] Abra `Nexus.exe` sem elevação. Confira título, versão, tempo de abertura, segunda instância, navegação, maximização e fechamento.
3. [ ] Compare sistema, processador, memória e GPU com Informações do Sistema, Gerenciador de Tarefas e painel do fabricante. Registre divergências com a fonte usada.
4. [ ] Acompanhe leituras em repouso e durante uso normal. Confira a unidade de medida, a atualização do dashboard e o estado indisponível quando faltam sensores. Não instale drivers para completar a lista.
5. [ ] Compare capacidade e identificação dos discos. Registre estados desconhecidos. Evite varreduras, medições de escrita e qualquer teste intensivo nesta rodada.
6. [ ] Troque o tema, feche e reabra. Exporte HTML e JSON para arquivos novos e confira o conteúdo localmente. Remova dados pessoais antes de compartilhar.
7. [ ] Confira telas de manutenção, configurações de overlay e mensagens de indisponibilidade sem confirmar instalação, limpeza, restauração, ajuste ou carga. Registre se o overlay real requer permissões.
8. [ ] Anote eventuais travamentos e mensagens, incluindo a ação anterior, hardware e versão. Separe os casos que exigem laboratório descartável ou permissão administrativa.

</details>
