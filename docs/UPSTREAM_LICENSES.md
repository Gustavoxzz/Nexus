# 1.4.0 · origem e condições de uso

Revisão técnica dos [dois gitlinks](../engines/upstream/lock.json), das entradas da solução, pacotes, cabeçalhos e recursos utilizados no build x64. Os submódulos conservam código, testes, créditos e avisos na origem. O repositório do Nexus registra ponteiros e scripts, sem cópia dos binários. A revisão identifica condições e incertezas. A distribuição conjunta continua bloqueada.

## Titularidade e fronteiras

- **Nexus** — criado e desenvolvido por Gustavo Stelzer. Sem licença geral própria declarada na raiz. Continuam válidos os [avisos preexistentes](THIRD_PARTY_NOTICES.md), inclusive ResetExplode v0.17 MIT. A visibilidade pública do repositório não outorga licença geral. Nenhuma mudança de titularidade, licença ou visibilidade.
- **[Schneegans](https://github.com/cschneegans/unattend-generator/blob/cd033fc466bf3ba68c0799eda70796cbb4b7114d/LICENSE.txt)** — MIT, © 2024–2026 Christoph Schneegans. Manter [texto integral](licenses/Schneegans-MIT.txt) e copyright em cópias ou porções substanciais. Essa análise cobre a biblioteca com os recursos da revisão. O site não foi incorporado. Preservar os créditos e rever termos específicos de esquemas, políticas, scripts e componentes Microsoft caso sejam redistribuídos fora do projeto.
- **[Newtonsoft.Json 13.0.4](https://www.nuget.org/packages/Newtonsoft.Json/13.0.4)** — MIT, James Newton-King. Preservar licença e copyright. Dependência do gerador, restaurada pelo NuGet. O Windows e o SDK de build não foram redistribuídos.
- **[Rufus v4.16](https://github.com/pbatard/rufus/tree/bed2c33669048a432c7135441d8cbcae72fd315f)** — Pete Batard e colaboradores, [GPLv3](RUFUS_GPL-3.0.txt) ou posterior nos cabeçalhos principais. Ver também LICENSE.txt, src/license.h e cada aviso de arquivo. Binário Win32 separado. A compilação instrumental temporária inclui código de teste em uma cópia de trabalho. Nunca substituir o binário original por essa variante. Separação de processos por si só não resolve a análise de obra combinada.

## Componentes nativos

Caminhos relativos à árvore original. As indicações abaixo descrevem os avisos encontrados e não substituem a revisão arquivo por arquivo de uma oferta de fonte.

| Grupo | Evidência e dependência | Obrigação ou ponto pendente |
|---|---|---|
| Rufus e lógica Win32 | src, rufus.sln, .vs/rufus.vcxproj | GPLv3+, conferir também titulares de hash.c, cregex, XML, código de terceiros e cabeçalhos auxiliares |
| bled | src/bled | GPLv2+ e trechos de domínio público, licenças específicas de codecs e opções duais. Inventariar trechos antes de distribuir |
| ext2fs | src/ext2fs/LICENSE.txt e cabeçalhos | GNU Library GPL v2 e trechos com outras condições GPL. Verificar compatibilidade, versão e obrigações de ligação |
| getopt | src/getopt | LGPL 2.1+, preservar avisos e condições de recomposição quando aplicáveis |
| libcdio | src/libcdio, três projetos driver, iso9660 e udf | GPLv3+ segundo cabeçalhos. Incluir fontes correspondentes |
| ms-sys | src/ms-sys | GPLv2+ nos fontes principais. Conferir separadamente a origem de cada sequência de boot |
| syslinux | src/syslinux, libfat, libinstaller e win | GPLv2+ e trechos permissivos. Verificar também módulos compilados à parte |
| wimlib | src/wimlib | Cabeçalhos LGPLv3+ e permissivos. Verificar licença por arquivo, modo de ligação e obrigações sobre fontes e objetos |
| Plataforma | src/msvc-missing, .vs, SDK e ferramentas de build | Declarações de domínio público em cabeçalhos de compatibilidade. Não empacotar ferramentas, SDK ou DLLs do sistema por inferência |
| Ferramentas alternativas | configure, bootstrap, autotools e scripts de release | Conservar junto da árvore, observar avisos próprios e exceções de ferramentas. Não executar publicação nem assinatura |

## Recursos e serviços externos

Cada grupo fica em [res](https://github.com/pbatard/rufus/tree/bed2c33669048a432c7135441d8cbcae72fd315f/res). Conferir readme.txt, license.txt e receita de geração de cada família. O PE de teste contém arquivos pré-compilados exatamente como fornecidos na tag. Compilar a solução não recompila esses arquivos.

| Recurso | Origem observada | Reserva |
|---|---|---|
| uefi/uefi-ntfs.img | UEFI:NTFS 2.8, ntfs-3g 1.9 e EfiFs 1.12 pelo README | Bootloader GPLv2+ conforme boot.c, EfiFs GPLv3, verificar licenças e fontes exatas dos drivers e gnu-efi. As assinaturas variam por arquitetura e sistema de arquivos. O CI comparou bytes, sem atestar cadeia de confiança ou boot |
| md5 e dbx | uefi-md5sum e bancos de revogação Microsoft secureboot_objects | Confirmar direitos de redistribuição e proveniência de cada blob assinado. As bases IA64, RISC-V 64 e LoongArch64 estão vazias na tag |
| freedos | FreeDOS 1.4, kernel, interpretador, teclado, vídeo e páginas de código | Direitos por pacote e respectivas fontes. Não presumir licença única. MS-DOS tem termos distintos |
| grub, grub2 e syslinux | GRUB4DOS 0.4.6a de 26/02/2024, GRUB 2.16, Syslinux 4.07 e 6.04-pre1 | Confirmar licença GPL aplicável por versão, fontes exatas, configuração, módulos e scripts |
| mbr, setup e hogger | Código e auxiliares próprios do Rufus, inclusive wrapper x64 e ARM64 | Preservar avisos, receitas e fontes. Não executar wrappers ou instalar Windows nos testes |
| icons, rufus.ico e loc | PC Unleashed, Axialis Fluent Pro, Tabler, tradutores e imagens de teste | Ver res/icons/license.txt. Para bitmaps Axialis na resolução original há condição CC BY-ND 4.0. A licença comercial adquirida pelo Rufus não se transfere por presunção. Não reutilizar no Nexus |
| appstore e scripts | Material da cadeia de publicação original | Preservado na árvore. Nenhum direito de marca, publicação, assinatura ou credencial transferido |
| Downloads sob demanda | Fido, imagens Microsoft, oscdimg, arquivos de boot específicos e outros recursos obtidos por net.c | Dependem de rede, versões, assinatura, licença e elegibilidade do ambiente. Não foram espelhados nem incluídos como ativos próprios |

## Antes de qualquer distribuição

1. Delimitar com o proprietário e revisão jurídica se haverá mera agregação ou obra combinada e a licença compatível para o conjunto. Decisão pendente, sem alteração unilateral.
2. Preparar o código-fonte correspondente de cada versão binária abrangida, incluindo alterações, dependências cobertas, ferramentas específicas, instruções, scripts de compilação e instalação e informação de instalação quando exigida. Revisar GPLv3 §§ 4–6 e obrigações LGPL de religação. Um endereço de repositório isolado sem garantia de disponibilidade não basta.
3. Confirmar permissões, textos completos, autorias, hashes e correspondência entre fontes e recursos pré-compilados. Resolver pendências de drivers, ícones, assinaturas, DBX, bootloaders, pacotes FreeDOS e ferramentas externas antes de oferecer o conjunto.
4. Repetir a análise a cada atualização. O workflow desta etapa não oferece binários, instaladores nem releases. O bloqueio de distribuição permanece mesmo com CI verde.
