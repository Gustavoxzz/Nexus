# Nexus 1.4.0 • auditoria técnica P0

O [ensaio de reconstrução](https://github.com/Gustavoxzz/Nexus/actions/runs/53167055791) de d2e2312 incluiu 663 arquivos de texto do Rufus e listou 177 exclusões desse submódulo. O arquivo interno completo teve 2.018 entradas incluídas e 206 exclusões. A reprodução desse conjunto não supre as exclusões nem autoriza o fornecimento de binários. O [script privado](PREVIEW_140.md) mantém executável nativo e localização fora do Inno.

## Complemento da integração instalada

O conjunto de terceiros do EXE permanece separado do executável nativo. [Procedência e modificações](INTEGRATION_140.md) e [licenças por origem](UPSTREAM_LICENSES.md). O novo adaptador do componente externo é GPL-3.0-or-later. A montagem transitória no runner retém árvore, patch e licença. A exclusão desse executável do instalador não resolve as obrigações de uma distribuição conjunta. O SBOM é de referência, sem atestado de completude da futura distribuição. Os sete itens em [blockers.json](../compliance/blockers.json) continuam impeditivos, inclusive titularidade, usb.ids, módulos, componentes de boot e acesso às fontes. Não foi aplicada licença geral nem concedida autorização de redistribuição.

**Publicação bloqueada.** [Condições](LICENSING.md) · [registro de impedimentos](../compliance/blockers.json) · [compilação](BUILD.md) · [errata histórica](compliance/ERRATA.md).

## Escopo verificável

- [Snapshot inicial](https://github.com/Gustavoxzz/Nexus/actions/runs/52556382030) e [controle Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/52627075689). [Inventário Git](compliance/files.csv) registra caminho, origem, objeto, revisão e triagem. Inclui gitlinks e checkout independente, exclui os relatórios gerados em docs/compliance para evitar autorreferência. Coincidência por nome com a árvore original e diferença de bytes sinalizam revisão. Somente leitura de conteúdo e histórico pode determinar autoria. A triagem não concede direitos.
- [NuGet](compliance/nuget.json) inclui pacotes transitivos, projetos, autores, notices identificados, hash SHA-512 e repositório quando declarado. São 109 pacotes, 44 associados à WPF. Há 81 declarações MIT, 20 Apache-2.0 e quatro MPL-2.0. As outras quatro exigem evidência externa ao identificador. HidSharp 2.6.4 remete ao LICENSE.txt Apache 2.0 e Mono.Posix.NETStandard 1.0.0 ao aviso das classes MIT. Avalonia.Angle.Windows.Natives remete a LICENSE no legado e xunit.abstractions 2.0.3 a uma URL no projeto de testes. Conferir os textos das versões exatas e componentes internos antes de liberar. Código de teste não deve entrar no instalador.
- [CycloneDX 1.5](compliance/sbom.cdx.json) de referência com 154 entradas, incluindo 109 NuGet, dez referências a árvores, doze módulos, 21 ícones e duas bases de hardware. O instalador recebe uma cópia enriquecida com os arquivos medidos da publicação e os dois runtimes. O escopo de cada dependência está em nexus:projects ou nexus:role. A forma foi validada com o [schema oficial](https://github.com/CycloneDX/specification/tree/52dc6af1178c975df9b4e880ed34fee682daa7de/schema). Completar o SBOM de cada saída incluindo runtime real, ferramenta de instalação e conteúdo nativo transitivo.
- [430 arquivos](compliance/payload.json) antes da inclusão dos avisos e do empacotamento, sem afirmar identidade do EXE final. Entre a referência e o build 9a20cfc mudaram apenas Nexus.dll e Nexus.exe. O gate confere o conjunto de caminhos e os hashes das 428 demais entradas. Gerar nova referência após investigar qualquer diferença. Os dois arquivos produzidos pelo projeto exigem inspeção independente.

## Decisões técnicas por origem

| Componente | Evidência e próximo requisito |
|---|---|
| Código e identidade Nexus | Gustavo Stelzer é o criador e mantenedor. Revisar contribuições, scripts, modelos, Nexus.ico, SVG, capturas e materiais de origem antes de ativar GPLv3. Contato com o Winhance sob PolyForm Shield foi registrado como referência. Rever proveniência de cada trecho semelhante. |
| ResetExplode | [MIT e atribuição](licenses/ResetExplode-MIT.txt) da revisão d5df989. Preservar o copyright nas adaptações. Comparar os 67 arquivos originais C#/XAML com as alterações documentadas no Git. |
| Seriais | [Exclusão explícita na origem](https://github.com/GustavoReset/ResetExplode/blob/d5df989fac07141c17aaa3262bddab2ac196cd29/Drivers/LEIA-ME.md). Arduino/Genuino 8 arquivos, CH340 4.0.2026.02 9, CP210x 11.6.0.420 6, FTDI 2.12.36.20 18. Os 41 arquivos são externos. Não há permissão presumida de empacotar. Manter aquisição independente pelos links oficiais. Prolific também externo. |
| PawnIO | [PEReader no Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/52624823600) verificou 12 recursos em LibreHardwareMonitorLib.dll. [19 arquivos oficiais verificados entre 21 versões](compliance/pawn-releases.tsv) e [correspondências](compliance/pawn.json). Os dois mais antigos sem digest não sustentam conclusão. O cruzamento completo aponta 0.2.2. Não comprova reprodução das assinaturas. Cabeçalhos 0BSD. A cópia da ferramenta de compilação em _pawn exige análise independente. |
| Driver externo PawnIO | Na revisão de referência 9d52965, GPL-2.0-or-later com exceção específica descrita pelo autor, PawnPP sob MPL-2.0. Não é a licença de cada módulo nem uma licença para distribuir indiscriminadamente o instalador assinado. Não foi identificado o driver do usuário. |
| BlackSharp.Core, DiskInfoToolkit, LibreHardwareMonitorLib e RAMSPDToolkit-NDD | [Revisões](compliance/sources.json) das quatro bibliotecas MPL. Revisar as fontes correspondentes, exceções por arquivo, alterações e acesso efetivo. Manter WinRing0, instaladores de driver e binários de SDK não aprovados fora da distribuição. |
| Gráficos | [21 SVG](licenses/Nexus-Icons.txt) conferidos por URL e digest. Preservar autoria, indicação de alterações, CC BY e CC BY-SA. Revisar marcas e compatibilidade de cada adaptação. |
| Distribuição | Inno Setup compila InstallGuard a partir do C# local. Compilar o shader de NexusRay.hlsl pelo SDK. Rever termos da versão efetiva de ISCC, ferramentas, runtime, Dia2Lib e Microsoft.DiaSymReader.Native.amd64. Não confundir o nome de um pacote gerenciado com autorização de cada DLL. Verificar os scripts FirstLogin e comandos externos por revisão e por termos de uso. |
| Schneegans, Rufus, UEFI:NTFS | [Auditoria nativa e gerenciada](UPSTREAM_LICENSES.md). A biblioteca Schneegans usa a fonte fixada e aviso MIT. O processo Rufus modificado e os blobs EFI permanecem fora do pacote. Separação de processo não basta para resolver a GPL. |

## Histórico e reparação

[13 releases](compliance/releases.jsonl), [98 artefatos](compliance/artifacts.jsonl), [130 hashes conferidos](compliance/history.json) no recorte original. [Inspeção sem executar instaladores](https://github.com/Gustavoxzz/Nexus/actions/runs/52626605126) e [evidência por arquivo](compliance/archives.json). As 19 cargas incluem 12 setups, cinco ZIPs e dois aplicativos avulsos. Os outros 13 anexos são somas. Nenhum INF, CAT ou SYS encontrado nas tabelas consultadas. A triagem de recursos internos não é exaustiva.

As 17 tabelas de arquivos inspecionadas contêm a licença MIT de ResetExplode, LGPL de PawnIO e o aviso antigo, idênticos às referências em CRLF. Os dois executáveis avulsos exigem análise adicional de recursos. Corrigimos a atribuição em **todas as 13 notas** com [errata fixa](https://github.com/Gustavoxzz/Nexus/blob/68e9879/docs/compliance/ERRATA.md), sem trocar binários, hashes, tags ou classificação. Latest permaneceu v1.3.0. Não identificamos um pacote de fontes correspondentes completo entre os anexos explícitos. Examinar as fontes Git de cada tag, preparar material faltante, disponibilizar aos destinatários e avaliar restrição administrativa de novos downloads se necessário. Não apagar evidências.

## Controles e limites

Os workflows de empacotamento da main e da branch de auditoria perderam os uploads de binários. Um workflow falha em tags que contenham a trava. A branch de auditoria também compara a lista de dependências com hashes, textos de licença, ativos, manifestos PE e evidência histórica. O modo --release falha mesmo com o registro vazio até que se implemente aprovação verificável do instalador e fontes. Compilações internas não autorizam publicação. A procura por padrões GitHub, AWS e chaves privadas no checkout não cobre segredos arbitrários, arquivos comprimidos, gitlinks ou histórico.

Um workflow com falha não apaga tags e não impede uma pessoa autorizada de publicar pela interface ou API. A criação da regra administrativa retornou HTTP 403. Um administrador deve restringir criação, alteração e exclusão de tags de versão, proteger workflows e branches, revisar permissões de escrita e exceções, exigir revisão do ambiente de distribuição e testar tentativas manuais. Cobrir também branches antigas sem a trava. Não liberar os uploads enquanto a revisão estiver incompleta.

## Rastreamento do instalador interno

[Execução 52627075757](https://github.com/Gustavoxzz/Nexus/actions/runs/52627075757) em 9a20cfc. O manifesto da [imagem win22/20261213.394](https://github.com/actions/runner-images/blob/win22/20261213.394/images/windows/Windows2022-Readme.md) lista Inno Setup 6.7.1. O recurso de versão de ISCC respondeu 0.0.0.0, portanto a versão do compilador foi inferida do manifesto. [Termos da revisão cfdf489](https://github.com/jrsoftware/issrc/blob/cfdf48923178df4b4f040e038b423aa555a61ffc/license.txt) e [cópia](compliance/Inno-Setup-6.7.1.txt). Jordan Russell e Martijn Laan autorizam o uso, inclusive comercial, condicionado à manutenção de avisos e endereços existentes, identificação de modificações e respeito à autoria. No [ensaio de 89bf61e](https://github.com/Gustavoxzz/Nexus/actions/runs/52773847344), a distribuição portátil oficial foi fixada por SHA-256 e a licença foi comparada com a cópia local. ISCC.exe medido em eb6f4410c8db367a5f74127e8025ad2ccacc0afabbe783959d237df3050f97fb. O runtime Microsoft.NETCore.App.Runtime.win-x64 identificado foi 10.0.16.

O runner conferiu o conteúdo instalado contra o diretório preparado, incluindo 146 arquivos de avisos e metadados na instalação e no upgrade. Executou o download público da 1.3.0 pelo cliente, testou separadamente a atualização local 1.3.0 para 1.4.0, reabertura e preservação. Não houve oferta de atualização online 1.4.0. SHA-256 do EXE temporário 0148133446f4bd65b084fa619befb9f19a5588abec0819b7bedbd94e1c99b1cd. O runner descartou esse arquivo. Não foi atestada assinatura digital.

Dos 67 C#/XAML originais de ResetExplode, 63 permanecem pelos mesmos caminhos relativos. BottleneckAnalyzer, GameCatalog, GameRow e HowManyFpsClient saíram anteriormente em bfe144b. Nenhum foi removido nesta auditoria. A inspeção de procedência não autoriza restaurá-los.

## Segunda leitura dos 98 artefatos

[Job de inspeção interna](https://github.com/Gustavoxzz/Nexus/actions/runs/52627920093) · [resultados por ID](compliance/nested.json). Dos 98 objetos do primeiro levantamento, 36 EXEs e sete ZIPs permitiram comparação interna. Em todos os 43 os quatro hashes de LibreHardwareMonitorLib.dll, aviso PawnIO antigo, texto LGPL e ResetExplode MIT coincidiram com os das releases. Nenhuma entrada avulsa SYS, INF ou CAT nessas tabelas. Os 52 demais itens sem pacote de aplicativo foram classificados pelos metadados e pelo digest anterior (36 somas, 13 prévias WPF, uma prévia legada e dois conjuntos de locks).

Os IDs 17576437579, 17568635334 e 17568235130 voltaram HTTP 404 na segunda consulta. O primeiro registro confirma o hash externo e a entrada Nexus-licenses.zip em cada arquivo. As árvores 97d3250, 1a04abb e 4f4b088 contêm os três textos de licença relevantes. Não se infere o conteúdo exato empacotado dessas árvores. Solicitar a um administrador cópias preservadas desses candidatos e validar os SHA-256 de history.json antes de inspecionar as cinco entradas de cada um.

## Evidências reproduzíveis

Rodar `python compliance/evidence.py` e `python compliance/test_gate.py`. Executar `python compliance/gate.py --audit` após a coleta Windows. O modo de distribuição deve sempre falhar neste checkpoint. Não reutilizar o relatório de uma revisão para aprovar outra. O CSV anterior cobria 2.359 entradas em 11 árvores no instantâneo 7a2b9cd. O CSV regenerado identifica a revisão de cada arquivo. O scanner local de credenciais não substitui uma auditoria completa de todo o histórico. O projeto continua pendente de avaliação jurídica sobre os pontos não resolvidos.

## Auditoria incremental em e8d3325

A [execução 52771486317](https://github.com/Gustavoxzz/Nexus/actions/runs/52771486317) confirmou as 425 entradas externas da carga de 430 arquivos. As outras cinco são Nexus.exe, Nexus.dll, dois descritores do aplicativo e a compilação direta de UnattendGenerator.dll. O teste comparou os bytes das DLLs e executáveis com os arquivos nos 109 pacotes NuGet e dois runtimes. O contentHash da restauração não representa necessariamente o SHA-512 do arquivo assinado.
Dia2Lib.dll coincide com lib/netstandard2.0 dentro de Microsoft.Diagnostics.Tracing.TraceEvent 3.2.8 e Microsoft.DiaSymReader.Native.amd64.dll com runtimes/win-x64/native dentro de Microsoft.NETCore.App.Runtime.win-x64 10.0.16. Ambos os nuspec declaram MIT. Manter os avisos do runtime e os termos específicos de código nativo. O pacote não inclui msdia140.dll ou KernelTraceControl.dll.

### Bases de hardware

O cabeçalho de pci.ids de 16/11/2025 admite GPL-2.0-or-later ou BSD-3-Clause. Para usb.ids, [o espelho do projeto](https://github.com/usbids/usbids/tree/18b3055a9819a341ac2ff957f0b92f564d0d5d6e) inclui GPLv3. A fonte primária indicada pelo próprio espelho é CVS no SourceForge. O arquivo do espelho tem SHA-256 c29884a3dc5c4350bd6ec0d24354ff4e8c51c6dd0fcb58db05030360fa220af5. Ao interpretar os bytes em UTF-8, substituir duas ocorrências de `Ã^W` por U+00C3 U+0097 e recodificar em Latin-1, obtém-se exatamente 0613c20decbe86bd2682c4a3210c78d956f4b8d1e061d60d755be0c63f9eff44 do DiskInfoToolkit. As 18 linhas divergentes são de codificação. Essa correspondência não demonstra a autorização do compilador da base para o licenciamento pelo espelho. Revisar o original com o mantenedor ou usar compilação com uma base cuja licença esteja explícita. Nenhum sensor foi retirado.

### Histórico incompleto

O GitHub conserva os registros dos jobs de empacotamento. Nenhum dos três IDs reapareceu no inventário da respectiva execução. Preservar os hashes externos históricos. A confirmação de conteúdo interno dos três candidatos depende de uma cópia com o mesmo hash. A lacuna afeta a evidência histórica e não identifica o conteúdo do instalador atual.

| Artefato | Commit | Execução |
|---|---|---|
|17576437579|97d3250|[51126113026](https://github.com/Gustavoxzz/Nexus/actions/runs/51126113026)|
|17568635334|1a04abb|[51105419382](https://github.com/Gustavoxzz/Nexus/actions/runs/51105419382)|
|17568235130|4f4b088|[51104540891](https://github.com/Gustavoxzz/Nexus/actions/runs/51104540891)|

### Verificação das bases incorporadas

DiskInfoToolkit 1.1.2 para net10.0 contém pci.ids de 1.563.725 bytes e usb.ids de 756.221 bytes. A segunda base no pacote usa CRLF e tem SHA-256 `b37a2efd4421e8704ee68cb1474ff23124e0700f9df443a6fb23e3f47d2768dc`. A fonte LF tem 730.519 bytes e o hash indicado acima. O SBOM distingue os dois. A auditoria lê os recursos diretamente do PE sem executar a DLL. A reconstrução usa o Git sem autocrlf.

O [commit inicial da licença do espelho](https://github.com/usbids/usbids/commit/2a5d209db83da7d0df25ff10634e29845495f857) e a atualização de setembro indicam o endereço público do mantenedor, ambos sem assinatura. O [pacote Debian de julho](https://deb.debian.org/debian/pool/main/u/usb.ids/usb.ids_2025.07.26-1.debian.tar.xz) atribui a compilação a Stephen J. Gowdy sob BSD-3-Clause ou GPL-2.0-or-later em debian/copyright. SHA-256 do tar.xz `6e7f278ab86350bcabd6cef2f33ae8e400dc1632c2228736ac53a6665ea3d057`. É evidência de outra revisão. Manter a distribuição bloqueada até confirmar as condições para a compilação de setembro ou substituir a base no build com os devidos termos e testar a identificação dos dispositivos.

### Arte do Nexus e ícones externos

Nexus.ico e Nexus.svg foram adicionados no [commit bf9e90e](https://github.com/Gustavoxzz/Nexus/commit/bf9e90e). Os registros de autoria Git de todo o histórico incluem Codex, Gustavoxzz e Gustavo Gavaça Stelzer. O nome de uma conta não comprova titularidade sobre cada contribuição. O proprietário deve identificar materiais de terceiros sem outorga documentada, com atenção aos scripts herdados, capturas e adaptações.

A conferência de [21 originais SVG](compliance/artwork.json) compara os bytes locais com os arquivos nos pacotes originais. A ferramenta valida o SHA-512 de cada pacote antes de ler membros em memória. Os 17 SVG Font Awesome estão sob CC BY 4.0. Para Simple Icons o catálogo individual confirma GIMP sob CC BY-SA 4.0, Inkscape sob CC BY-SA 3.0, Vivaldi sob CC BY 4.0 e .NET sob CC0 1.0. Manter os avisos de autoria, links e identificação de mudanças de escala e cor, inclusive os termos de compartilhamento pela mesma licença. O CC0 do pacote Simple Icons não se estende automaticamente aos logotipos. Avaliar o uso de marcas e a separação das adaptações antes da distribuição.

Para reproduzir, salvar [Font Awesome](https://registry.npmjs.org/@fortawesome/fontawesome-free/-/fontawesome-free-6.7.2.tgz) como `6.7.2.tgz` e [Simple Icons](https://registry.npmjs.org/simple-icons/-/simple-icons-16.41.0.tgz) como `16.41.0.tgz` em pasta temporária. Executar `python compliance/artwork.py PASTA` e revisar o diff. Sem argumentos o CI verifica os arquivos contra o inventário fixado, sem baixar ou executar pacotes npm.

### Administração exclusiva do proprietário

Em Settings → Rules → Rulesets → New tag ruleset, criar regra ativa para `v*` (API `refs/tags/v*`), restringindo criação, alterações e exclusões. Reservar a exceção a um responsável pela distribuição após revisão. Proteger também as branches de publicação, exigir revisão das alterações de workflows e reduzir os usuários com escrita. Testar a regra com uma conta sem exceção. A API exige permissão de administração do repositório para escrita. A tentativa anterior recebeu 403 e não foi repetida. Regras de tags e CI não impedem sozinhos o envio manual de anexos a releases existentes.

### Ensaio de fontes em 5a91f31

O [runner de reconstrução](https://github.com/Gustavoxzz/Nexus/actions/runs/52775393891) gerou o mesmo TAR interno do ambiente isolado, com SHA-256 `41f5d5743b930287201a4aee7e82f49cd867dc7eae2b876778d1424a61d73945`, 1.336 arquivos e 29 exclusões. O pacote não contém o adaptador compilado do Rufus nem os módulos assinados. O script de recompilação usa o checkout fixado de LibreHardwareMonitor para repor na árvore temporária somente os doze recursos assinados verificados. O blob completo deve coincidir com pawn.json e com o índice de exclusões. A comparação do código AMX recompilado é independente dessa etapa.

A partir da cópia extraída, foram compilados BlackSharp.Core, DiskInfoToolkit, RAMSPDToolkit-NDD e LibreHardwareMonitorLib, sem recursos WinRing0. A substituição no processo de testes passou em dez testes de políticas térmicas. Mais 19 testes da sessão e do XML foram executados a partir das fontes extraídas. A compilação requer dependências externas. Não houve operação com o driver instalado nem demonstração do direito e da capacidade do destinatário de utilizar um módulo modificado. Antes de distribuir, revisar a seção 6 da LGPL 2.1, a exceção específica do driver, a abrangência da entrega e as licenças secundárias MPL. Nenhum módulo alterado foi apresentado como assinado.

### Candidata de substituição para usb.ids

[Registro separado do SBOM de produção](compliance/usb-candidate.json) · [ensaio](../compliance/usb_candidate.py) · [leitor](../compliance/usb-check/Program.cs).

A revisão de setembro de 2025 permanece no pacote NuGet original. O ensaio reconstrói uma segunda cópia do DiskInfoToolkit em pasta descartável com uma tabela do [Debian 2026.11.25-1](https://deb.debian.org/debian/pool/main/u/usb.ids/usb.ids_2026.11.25-1_all.deb). O pacote não é instalado. Antes de extrair em memória, o ensaio compara o SHA-256 do arquivo. Os membros lidos são usr/share/misc/usb.ids e usr/share/doc/usb.ids/copyright.

O aviso do pacote atribui a tabela a Stephen J. Gowdy sob BSD-3-Clause ou GPL-2.0-or-later. Os arquivos de empacotamento Debian têm termos próprios. A opção BSD requer preservar o copyright, condições e ressalvas, inclusive na documentação da distribuição binária. A licença indicada para esta revisão não soluciona a situação das cópias históricas. O ensaio retém o texto integral ao lado das fontes temporárias e não publica binários.

A comparação de chaves de quatro dígitos hexadecimais manteve 3.427 fabricantes e 20.535 pares de fabricante e produto, com cinco novos pares. Os nomes, interfaces e a identificação de dispositivos físicos não foram homologados por essa comparação. A alteração do pacote ou da fonte anterior aborta o teste. O teste Windows confere o recurso descompactado e consulta o leitor original em memória. Para repetir a geração do registro, executar `python compliance/usb_candidate.py ARQUIVO.deb FONTE_USB_IDS_LF` e revisar as diferenças.

Antes de trocar o pacote no produto é necessário comprovar a autorização da fonte escolhida, preservar o aviso integral, identificar a mudança na biblioteca MPL e fornecer a fonte modificada. Substituir e testar a DLL no publish, comprovar ausência da antiga tabela em todos os componentes distribuídos e atualizar juntos SBOM, procedência, verificação PE, fontes e ensaio do instalador. Não registrar a candidata como dependência instalada enquanto essa troca estiver pendente.

### Escopo adicional após 17521b7

- Os gitlinks verificados continuam em Rufus 4.16 `bed2c336` e Schneegans `cd033fc`. O teste original confirmou as 840 e 78 entradas, respectivamente. As [mudanças da ponte](UPSTREAM_LICENSES.md) ficam fora das árvores originais. A biblioteca MIT mantém seu aviso. Os novos controles apenas selecionam modificadores e scripts daquela revisão. As ferramentas de convidado precisam de mídia própria e não são empacotadas pelo Nexus.
- O [ensaio de fontes do aplicativo em ea19442](https://github.com/Gustavoxzz/Nexus/actions/runs/53061649701) conferiu 1.345 arquivos e 29 exclusões. Os 12 payloads AMX foram comparados sem as assinaturas. A imagem de teste recompilada passou nos 30 testes da sessão de implantação. O teste da base USB alternativa conferiu o recurso e nove consultas. Não foi feita a substituição na DLL do produto. Continuam necessários os direitos da base efetivamente usada ou substituição homologada, a verificação de substituição de módulos assinados e a validação de sensores.
- [Inventário de ea19442](https://github.com/Gustavoxzz/Nexus/actions/runs/53061649737/artifacts/18369961044). A composição do instalador comum não recebe QEMU, firmware, bootloaders, o helper nativo nem instaladores de terceiros para convidados. Sem nova dependência de execução no SBOM do produto. Confirmar novamente se mudar a composição.
- A identificação de três registros históricos inacessíveis e a análise de titularidade continuam conforme os itens anteriores. Nenhum binário histórico foi substituído. A proteção administrativa é independente do bloqueio do CI. Não se repetiu a tentativa recusada. A licença global continua condicionada às pendências de [blockers.json](../compliance/blockers.json).
