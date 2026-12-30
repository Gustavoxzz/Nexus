# Licenciamento de Nexus 1.4.0

Distribuição suspensa. Gustavo Stelzer é o criador e mantenedor do Nexus. A autorização
condicional para GPLv3 ainda não foi aplicada. A revisão técnica não comprova a
titularidade de todas as contribuições. Preservar as condições de cada origem.

* [Fontes e commits](compliance/sources.json), [NuGet](compliance/nuget.json),
  [SBOM de referência](compliance/sbom.cdx.json), [avisos](THIRD_PARTY_NOTICES.md),
  [auditoria](COMPLIANCE-AUDIT.md) e [build](BUILD.md).
* ResetExplode v0.17 MIT. Preservar copyright e permissão integral. A licença exclui os
  pacotes seriais dos fabricantes. Nenhum desses drivers deve entrar no pacote.
* Schneegans MIT. Incluir aviso integral e manter fonte do commit fixado e arquivos
  de adaptação do build. Não inclui a interface web.
* Para cada DLL MPL 2.0, entregar acesso ao código coberto na revisão indicada em
  sources.json e às alterações. Manter os avisos, conferir as condições da seção 3
  e eventual incompatibilidade com licenças secundárias antes de combinar código.
* PawnIO.Modules 0.2.2 sob LGPL 2.1 ou posterior. Incluir licença, créditos, fontes
  dos módulos usados, headers 0BSD, ferramentas e instruções permitidas. Verificar
  possibilidade de modificar e substituir os módulos no conjunto, inclusive com
  exigência de assinatura, sem desativar proteção do Windows. Se inviável, avaliar
  uma variante sem os módulos e instalação independente autorizada. Não oferecer
  o driver ou ferramentas proprietárias como parte dessa solução sem revisão.
* MIT e Apache 2.0 exigem preservar os textos e avisos pertinentes. Conservar NOTICE
  recebido e registrar arquivos alterados. Rever cada recurso gráfico e marca,
  especialmente adaptações CC BY-SA 3.0 e 4.0. Um ícone neutro próprio é alternativa
  para arte sem permissão demonstrável. Conferir licenças da cadeia Inno, runtime,
  componentes nativos e scripts por versão antes de habilitar distribuição.
* [Rufus e UEFI:NTFS](UPSTREAM_LICENSES.md) são restritos ao laboratório. Para binários
  GPL prover as fontes correspondentes, patches e scripts sob os termos aplicáveis,
  por meio válido, inclusive acesso equivalente junto aos downloads quando adotado.
  O repositório público e a fronteira de processo não resolvem essa obrigação sozinhos.

A cópia para revisão de fontes é reconstruída pelo workflow source-check.yml. O teste de 12 módulos verifica o conteúdo compilado, sem forjar nem retirar a assinatura oficial. Substituir as DLLs gerenciadas no teste não demonstra uso de bytecode alterado com o driver oficial. A licença de usb.ids requer confirmação da fonte primária. Para os 15 EFI de laboratório consultar docs/compliance/uefi.json. A identificação por hash não autoriza inclusão no pacote.

O instalador interno contém metadados em licenses. A pasta docs/compliance no Git
registra os levantamentos. Não publicar artefatos enquanto houver itens em
compliance/blockers.json ou faltar revisão do pacote final e das fontes.
