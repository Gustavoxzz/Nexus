# Rufus · matriz do projeto original

[Tag v4.16](https://github.com/pbatard/rufus/tree/bed2c33669048a432c7135441d8cbcae72fd315f) · [procedimentos e CI](UPSTREAM_140.md) · [limites legais](UPSTREAM_LICENSES.md)

| Indicador | Medição | Evidência e alcance |
|---|---|---|
| A · código | 840/840, 100% | Árvore e gitlink originais sem patches |
| B · preservação | 12/12 projetos e 68/68 recursos com conteúdo, 100% estrutural | O mesmo WinMain abriu e saiu. O percentual de equivalência comportamental integral ainda é indeterminado |
| C · disponibilidade | 1/1 aplicativo Win32 operacional, 100% do ponto de entrada | Todas as rotas da compilação original permanecem no processo. Disponibilidade do conjunto de operações depende de hardware, Windows, imagens e downloads. Não há prova de 100% operacional em cada cenário |
| D · execução por capacidade | 39/220 (17.73%) com ensaio funcional delimitado | Limite inferior de rotas observadas. Testar uma subrotina não homologa a tarefa que a utiliza |
| E · homologação | 0% das linhas em hardware de destino | Sem boot, formatação física ou instalação |
| F · Integração | Ver matriz do Nexus | A exposição WPF do processo adaptado é medida na [matriz de integração](RUFUS_PARITY.md). A interface Win32 original não é incorporada. |

## Convenções

A matriz conserva os identificadores de [161 verificações históricas](RUFUS_PARITY.md), reavaliadas na tag estável. R014, R016, R023, R036, R113, R121, R152 e R156 foram delimitadas pelas rotas reais. As proteções adicionais exigidas pelo Nexus continuam como critérios independentes. Foram acrescentados ensaios de entrada, saída, registros e comandos avançados. Operação e comando que a configura são verificações diferentes. O total é uma lista de verificação técnica, sem alegar exaustividade de todas as combinações.

Todas as linhas usam o processo x64 compilado de vendor/Rufus, em separado da WPF. Origem relativa a src, salvo res. A árvore conferida e o build completo são evidências comuns de preservação. **—** indica caminho condicional sem teste direto. **R** indica somente recursos conferidos e fica fora de D. **R+** indica o próprio teste de integração de recursos do PE. Nenhum recurso opcional baixado está declarado disponível offline. O último campo é o limite ou a pendência de cada item.

- **D** · [rufus-test.ps1](../engines/upstream/rufus-test.ps1) com binário original, zero dispositivos e depois um VHDX verificado.
- **H** · TestHashes oficial com quatro vetores por função. **I** · leitura de imagens de res/loc/test pela rotina original.
- **IMG** · marcador de boot em arquivos inertes, incluindo formatos compactados. **W** · WIM sintético com um texto, divisão e conferência da primeira parte.
- **F** · escrita em arquivo, cancelamento antes de gravar e handle inválido. **BR** · gravador e comparador originais do ms-sys em arquivo. H, I, IMG, W, F e BR usam [testes nativos](../engines/upstream/native-checks.c) em compilação instrumentada à parte. Nenhum desses códigos representa boot real.

| ID | Categoria | Capacidade | Componente | Via interna e teste | Limitação ou pendência |
|---|---|---|---|---|---|
| R001 | Dispositivo | Inventário USB | dev.c, drive.c | condicional · — | Conferir em hardware real |
| R002 | Dispositivo | Atualização por topologia | dev.c, drive.c | condicional · — | Conferir em hardware real |
| R003 | Dispositivo | Identidade e número de série | dev.c, drive.c | condicional · — | Conferir em hardware real |
| R004 | Dispositivo | Fabricante e modelo | dev.c, drive.c | condicional · — | Conferir em hardware real |
| R005 | Dispositivo | Capacidade e espaço | dev.c, drive.c | condicional · — | Conferir em hardware real |
| R006 | Dispositivo | Barramento e tipo | dev.c, drive.c | condicional · — | Conferir em hardware real |
| R007 | Dispositivo | Unidades removíveis | dev.c, drive.c | condicional · — | Conferir em hardware real |
| R008 | Dispositivo | Partições e volumes | dev.c, drive.c | condicional · — | Conferir em hardware real |
| R009 | Dispositivo | Listagem avançada de HDD USB | dev.c, smart.c | condicional · — | Conferir em hardware real |
| R010 | Dispositivo | Discos virtuais | dev.c, smart.c | aprovado · D | VHDX vazio. Sem formatação |
| R011 | Dispositivo | Leitores de cartão | dev.c, smart.c | condicional · — | Conferir em hardware real |
| R012 | Dispositivo | SMART de mídia | dev.c, smart.c | condicional · — | Conferir em hardware real |
| R013 | Proteções | Disco do sistema e crítico | dev.c, drive.c, rufus.c, format.c | condicional · — | Sem garantia de bloqueio universal de partições ou revalidação final do Nexus |
| R014 | Proteções | Filtros de unidade em uso pelo Windows | dev.c, drive.c, rufus.c, format.c | condicional · — | Sem garantia de bloqueio universal de partições ou revalidação final do Nexus |
| R015 | Proteções | Origem diferente do destino | dev.c, drive.c, rufus.c, format.c | condicional · — | Revisar segurança antes de conectar qualquer escrita |
| R016 | Proteções | Identificação durante a enumeração | dev.c, drive.c, rufus.c, format.c | condicional · — | Sem garantia de bloqueio universal de partições ou revalidação final do Nexus |
| R017 | Proteções | Mudança de topologia | dev.c, drive.c, rufus.c, format.c | condicional · — | Revisar segurança antes de conectar qualquer escrita |
| R018 | Proteções | Serialização de operações | dev.c, drive.c, rufus.c, format.c | condicional · — | Revisar segurança antes de conectar qualquer escrita |
| R019 | Proteções | Colisão de arquivos | dev.c, drive.c, rufus.c, format.c | condicional · — | Revisar segurança antes de conectar qualquer escrita |
| R020 | Proteções | Desconexão e cancelamento | dev.c, drive.c, rufus.c, format.c | condicional · — | Revisar segurança antes de conectar qualquer escrita |
| R021 | Proteções | Desmontagem e bloqueio exclusivo | dev.c, drive.c, rufus.c, format.c | condicional · — | Revisar segurança antes de conectar qualquer escrita |
| R022 | Proteções | Confirmação destrutiva final | dev.c, drive.c, rufus.c, format.c | condicional · — | Revisar segurança antes de conectar qualquer escrita |
| R023 | Proteções | Abertura do destino para escrita | dev.c, drive.c, rufus.c, format.c | condicional · — | Sem garantia de bloqueio universal de partições ou revalidação final do Nexus |
| R024 | Proteções | Exclusão de partições | drive.c, format.c | condicional · — | Revisar segurança antes de conectar qualquer escrita |
| R025 | Proteções | Escrita direta em unidade física | drive.c, format.c | condicional · — | Revisar segurança antes de conectar qualquer escrita |
| R026 | Leitura | MD5 | hash.c / TestHashes | aprovado · H | Sem medição de desempenho |
| R027 | Leitura | SHA-1 | hash.c / TestHashes | aprovado · H | Sem medição de desempenho |
| R028 | Leitura | SHA-256 | hash.c / TestHashes | aprovado · H | Sem medição de desempenho |
| R029 | Leitura | SHA-512 | hash.c / TestHashes | aprovado · H | Sem medição de desempenho |
| R030 | Leitura | UDF | iso.c / ReadISOFileToBuffer | condicional · — | Conferir outras imagens e variantes |
| R031 | Leitura | ISO9660 e Joliet | iso.c / ReadISOFileToBuffer | aprovado · I | Leitura ISO9660 e Joliet com o caminho e caixa da imagem |
| R032 | Leitura | EFI BOOTX64 | iso.c / ReadISOFileToBuffer | aprovado · I | Verificação de tamanho e prefixo MZ. Sem execução EFI |
| R033 | Leitura | GRUB | iso.c / check_iso_props | condicional · — | Conferir outras imagens e variantes |
| R034 | Leitura | ISOLINUX | iso.c / check_iso_props | aprovado · I | Leitura da configuração. Sem inicialização |
| R035 | Leitura | BOOTMGR | iso.c / check_iso_props | condicional · — | Conferir outras imagens e variantes |
| R036 | Leitura | Leitura de arquivo por caminho | iso.c / ReadISOFileToBuffer | aprovado · I | Arquivo README da ISO original. Não valida resposta XML |
| R037 | Leitura | Detecção de assinatura de setor de boot em IMG | drive.c, vhd.c / AnalyzeMBR | aprovado · IMG | Conferir outras imagens e variantes |
| R038 | Leitura | GZip | vhd.c, bled | aprovado · IMG | Conferir outras imagens e variantes |
| R039 | Leitura | ZIP | vhd.c, bled | aprovado · IMG | Conferir outras imagens e variantes |
| R040 | Leitura | LZW .Z | vhd.c, bled | condicional · — | Conferir outras imagens e variantes |
| R041 | Leitura | LZMA | vhd.c, bled | aprovado · IMG | Conferir outras imagens e variantes |
| R042 | Leitura | BZip2 | vhd.c, bled | aprovado · IMG | Conferir outras imagens e variantes |
| R043 | Leitura | XZ | vhd.c, bled | aprovado · IMG | Conferir outras imagens e variantes |
| R044 | Leitura | Zstandard | vhd.c, bled | condicional · — | Conferir outras imagens e variantes |
| R045 | Leitura | VTSI | vhd.c, bled | condicional · — | Conferir outras imagens e variantes |
| R046 | Leitura | Entrada FFU | vhd.c | condicional · — | Conferir outras imagens e variantes |
| R047 | Leitura | Entrada VHD | vhd.c | condicional · — | Conferir outras imagens e variantes |
| R048 | Leitura | Entrada VHDX | vhd.c | condicional · — | Conferir outras imagens e variantes |
| R049 | Leitura | Identificação de imagens Windows | iso.c, vhd.c, wue.c | condicional · — | Validar em imagem de instalação |
| R050 | Leitura | Edições e versão | iso.c, vhd.c, wue.c | condicional · — | Validar em imagem de instalação |
| R051 | Leitura | Arquitetura | iso.c, vhd.c, wue.c | condicional · — | Validar em imagem de instalação |
| R052 | Leitura | Idiomas | iso.c, vhd.c, wue.c | condicional · — | Validar em imagem de instalação |
| R053 | Leitura | Detecção WIM, ESD, SWM | iso.c, vhd.c, wue.c | condicional · — | Validar em imagem de instalação |
| R054 | Leitura | Limite FAT32 de 4 GiB | iso.c, vhd.c, wue.c | condicional · — | Exercitar FAT e WIM acima de 4 GiB no Rufus |
| R055 | Leitura | Divisão WIM | vhd.c / WimSplitFile | aprovado · W | WIM de dados para um único SWM. Multipartes acima de 4 GiB pendente |
| R056 | Leitura | Cálculo de espaço | iso.c, vhd.c, wue.c | condicional · — | Validar em imagem de instalação |
| R057 | Leitura | Rock Ridge | iso.c | condicional · — | Validar em imagem de instalação |
| R058 | Leitura | Symlinks na ISO | iso.c | condicional · — | Validar em imagem de instalação |
| R059 | Leitura | Detecção de híbridos | iso.c | condicional · — | Validar em imagem de instalação |
| R060 | Leitura | El Torito e imagens EFI internas | iso.c | condicional · — | Validar em imagem de instalação |
| R061 | Leitura | Identificação de versões Syslinux | iso.c | condicional · — | Validar em imagem de instalação |
| R062 | Leitura | Identificação de versões GRUB | iso.c | condicional · — | Validar em imagem de instalação |
| R063 | Leitura | Manifesto MD5 interno | iso.c | condicional · — | Validar em imagem de instalação |
| R064 | Compatibilidade | MBR | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | Depende de imagem, destino e firmware |
| R065 | Compatibilidade | GPT | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | Depende de imagem, destino e firmware |
| R066 | Compatibilidade | SFD | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | Depende de imagem, destino e firmware |
| R067 | Compatibilidade | UEFI | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | Depende de imagem, destino e firmware |
| R068 | Compatibilidade | Legacy BIOS | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | Depende de imagem, destino e firmware |
| R069 | Compatibilidade | Dual | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | Depende de imagem, destino e firmware |
| R070 | Compatibilidade | FAT16 | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | Depende de imagem, destino e firmware |
| R071 | Compatibilidade | FAT32 | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | Depende de imagem, destino e firmware |
| R072 | Compatibilidade | NTFS | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | Depende de imagem, destino e firmware |
| R073 | Compatibilidade | UDF | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | Depende de imagem, destino e firmware |
| R074 | Compatibilidade | exFAT | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | Depende de imagem, destino e firmware |
| R075 | Compatibilidade | ReFS | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | Restrições de edição, Windows e tipo de unidade |
| R076 | Compatibilidade | ext2 | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | Depende de imagem, destino e firmware |
| R077 | Compatibilidade | ext3 | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | Depende de imagem, destino e firmware |
| R078 | Compatibilidade | ext4 (limite da origem) | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | condicional · — | format_ext.c informa retorno a ext3. Sem formatador ext4 nativo |
| R079 | Formatação | Criar MBR | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R080 | Formatação | Criar GPT | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R081 | Formatação | Alinhamento | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R082 | Formatação | Criar SFD | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R083 | Formatação | Partição extra de compatibilidade BIOS | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R084 | Formatação | Tamanho de cluster | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R085 | Formatação | Rótulo | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R086 | Formatação | Ícone e rótulo estendidos | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R087 | Formatação | Rápida | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R088 | Formatação | Completa | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R089 | Formatação | FAT16 | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R090 | Formatação | FAT32 | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R091 | Formatação | FAT32 grande | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R092 | Formatação | NTFS | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R093 | Formatação | UDF | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R094 | Formatação | exFAT | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R095 | Formatação | ReFS | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Restrições de edição, Windows e tipo de unidade |
| R096 | Formatação | ext2 | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R097 | Formatação | ext3 | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R098 | Formatação | ext4 (limite da origem) | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | format_ext.c informa retorno a ext3. Sem formatador ext4 nativo |
| R099 | Formatação | Compressão NTFS | format.c, drive.c, format_fat32.c, format_ext.c | condicional · — | Testar em mídia descartável dedicada |
| R100 | Modalidade | Sem boot | rufus.c, dos.c, syslinux.c, format.c | condicional · — | Conferir volume sem boot |
| R101 | Modalidade | FreeDOS | rufus.c, dos.c, syslinux.c, format.c | recurso · R | Falta criar e inicializar mídia |
| R102 | Modalidade | MS-DOS | rufus.c, dos.c, syslinux.c, format.c | condicional · — | Pode exigir material adicional ou download |
| R103 | Modalidade | Syslinux 4 | rufus.c, dos.c, syslinux.c, format.c | recurso · R | Pode exigir material adicional ou download |
| R104 | Modalidade | Syslinux 6 | rufus.c, dos.c, syslinux.c, format.c | recurso · R | Pode exigir material adicional ou download |
| R105 | Modalidade | ReactOS | rufus.c, dos.c, syslinux.c, format.c | condicional · — | Falta criar e inicializar mídia |
| R106 | Modalidade | GRUB4DOS | rufus.c, dos.c, syslinux.c, format.c | recurso · R | Pode exigir material adicional ou download |
| R107 | Modalidade | GRUB 2 | rufus.c, dos.c, syslinux.c, format.c | recurso · R | Pode exigir material adicional ou download |
| R108 | Modalidade | UEFI:NTFS | rufus.c, dos.c, syslinux.c, format.c | recurso · R | Falta criar e inicializar mídia |
| R109 | Mídia | Windows 10 | format.c, wue.c, vhd.c | condicional · — | Falta criar e inicializar mídia |
| R110 | Mídia | Windows 11 | format.c, wue.c, vhd.c | condicional · — | Falta criar e inicializar mídia |
| R111 | Mídia | Modo ISO com XML | format.c, wue.c, vhd.c | condicional · — | Falta criar e inicializar mídia |
| R112 | Mídia | Modo ISO sem XML | format.c, wue.c, vhd.c | condicional · — | Falta criar e inicializar mídia |
| R113 | Mídia | Validação de mídia via somas | hash.c, res/md5 | recurso · R | Falta criar e inicializar mídia |
| R114 | Mídia | Windows Server | format.c, iso.c, vhd.c | condicional · — | Falta criar e inicializar mídia |
| R115 | Mídia | Linux ISO | format.c, iso.c, vhd.c | condicional · — | Falta criar e inicializar mídia |
| R116 | Mídia | Persistência Linux | format.c, iso.c, vhd.c | condicional · — | Falta criar e inicializar mídia |
| R117 | Mídia | Modo DD | format.c, iso.c, vhd.c | condicional · — | Falta criar e inicializar mídia |
| R118 | Mídia | Windows To Go | format.c, iso.c, vhd.c | condicional · — | Falta criar e inicializar mídia |
| R119 | Mídia | Superfloppy | format.c, iso.c, vhd.c | condicional · — | Falta criar e inicializar mídia |
| R120 | Mídia | Mídia compactada | format.c, iso.c, vhd.c | condicional · — | Falta criar e inicializar mídia |
| R121 | Mídia | Repetição de escrita de arquivo | stdio.c / WriteFileWithRetry | aprovado · F | Sucesso e rejeição de handle inválido. Sem injetar retentativas |
| R122 | UEFI | Carregador UEFI:NTFS x64 | res/uefi/uefi-ntfs.img | recurso · R | Verificar certificados, DBX e firmware |
| R123 | UEFI | Driver de sistema de arquivos EFI | res/uefi/uefi-ntfs.img | recurso · R | Verificar certificados, DBX e firmware |
| R124 | UEFI | Secure Boot | pki.c, db.h, wue.c | condicional · — | Verificar certificados, DBX e firmware |
| R125 | UEFI | DBX e revogações | pki.c, db.h, wue.c | recurso · R | Verificar certificados, DBX e firmware |
| R126 | UEFI | Bootloaders Microsoft 2023 | pki.c, db.h, wue.c | condicional · — | Verificar certificados, DBX e firmware |
| R127 | UEFI | Política SKU SiPolicy | pki.c, db.h, wue.c | condicional · — | Verificar certificados, DBX e firmware |
| R128 | Experiência Windows | Preferência local no OOBE | wue.c / UNATTEND_* | condicional · — | Depende de SKU e OOBE. Não aplicar no anfitrião |
| R129 | Experiência Windows | Idioma e região | wue.c / UNATTEND_* | condicional · — | Depende de SKU e OOBE. Não aplicar no anfitrião |
| R130 | Experiência Windows | Privacidade OOBE | wue.c / UNATTEND_* | condicional · — | Depende de SKU e OOBE. Não aplicar no anfitrião |
| R131 | Experiência Windows | Ajustes de conveniência | wue.c / UNATTEND_* | condicional · — | Depende de SKU e OOBE. Não aplicar no anfitrião |
| R132 | Experiência Windows | Requisito TPM | wue.c / UNATTEND_* | condicional · — | Depende de SKU e OOBE. Não aplicar no anfitrião |
| R133 | Experiência Windows | Requisito Secure Boot | wue.c / UNATTEND_* | condicional · — | Depende de SKU e OOBE. Não aplicar no anfitrião |
| R134 | Experiência Windows | Requisito RAM | wue.c / UNATTEND_* | condicional · — | Depende de SKU e OOBE. Não aplicar no anfitrião |
| R135 | Experiência Windows | Conta sem rede | wue.c / UNATTEND_* | condicional · — | Depende de SKU e OOBE. Não aplicar no anfitrião |
| R136 | Experiência Windows | Criar usuário | wue.c / UNATTEND_* | condicional · — | Depende de SKU e OOBE. Não aplicar no anfitrião |
| R137 | Experiência Windows | Desligar criptografia automática | wue.c / UNATTEND_* | condicional · — | Depende de SKU e OOBE. Não aplicar no anfitrião |
| R138 | Experiência Windows | Unidades internas offline | wue.c / UNATTEND_* | condicional · — | Depende de SKU e OOBE. Não aplicar no anfitrião |
| R139 | Experiência Windows | Forçar S Mode | wue.c / UNATTEND_* | condicional · — | Depende de SKU e OOBE. Não aplicar no anfitrião |
| R140 | Experiência Windows | Instalação silenciosa | wue.c / UNATTEND_* | condicional · — | Depende de SKU e OOBE. Não aplicar no anfitrião |
| R141 | Diagnóstico | Blocos defeituosos | badblocks.c, drive.c | condicional · — | Requer alvo de teste autorizado |
| R142 | Diagnóstico | Capacidade falsificada | badblocks.c, drive.c | condicional · — | Requer alvo de teste autorizado |
| R143 | Diagnóstico | Número de passagens e padrões | badblocks.c, drive.c | condicional · — | Requer alvo de teste autorizado |
| R144 | Aquisição | Download oficial Windows | net.c, pki.c | condicional · — | Fido externo e serviço Microsoft sob demanda |
| R145 | Aquisição | Fido e seleção de edição | net.c, pki.c | condicional · — | Fido externo e serviço Microsoft sob demanda |
| R146 | Aquisição | Download de recursos de boot | net.c, pki.c | condicional · — | Requer rede e recursos externos |
| R147 | Aquisição | Validação da assinatura de downloads | net.c, pki.c | condicional · — | Requer rede e recursos externos |
| R148 | Exportação | Salvar disco óptico como ISO | iso.c, vhd.c | condicional · — | Unidade óptica. Exportação de volume em iso.c pode exigir oscdimg |
| R149 | Exportação | Exportar imagem de dispositivo | iso.c, vhd.c | condicional · — | Exige origem e destino de laboratório |
| R150 | Exportação | Exportar VHD | iso.c, vhd.c | condicional · — | Exige origem e destino de laboratório |
| R151 | Exportação | Exportar VHDX | iso.c, vhd.c | condicional · — | Exige origem e destino de laboratório |
| R152 | Exportação | Exportar FFU (GPT) | iso.c, vhd.c | condicional · — | Exige origem e destino de laboratório |
| R153 | Operação | Progresso medido | ui.c, format.c, stdfn.c | condicional · — | Validar no fluxo integral |
| R154 | Operação | Taxa de transferência | ui.c, format.c, stdfn.c | condicional · — | Validar no fluxo integral |
| R155 | Operação | Tempo estimado | ui.c, format.c, stdfn.c | condicional · — | Validar no fluxo integral |
| R156 | Operação | Registro de operação | stdio.c / uprintf | condicional · — | Log do Rufus. Sem auditoria imutável |
| R157 | Operação | Tratamento de erro | stdio.c, format.c | aprovado · F | Caminho de arquivo. Sem interrupção de uma formatação |
| R158 | Operação | Cancelamento | stdio.c, format.c | aprovado · F | Caminho de arquivo. Sem interrupção de uma formatação |
| R159 | Ambiente | Tema e idioma | localization.c, darkmode.c, rufus.c | condicional · — | Exercitar no processo original |
| R160 | Ambiente | Navegação por teclado | localization.c, darkmode.c, rufus.c | condicional · — | Exercitar no processo original |
| R161 | Ambiente | Configurações da tarefa | localization.c, darkmode.c, rufus.c | condicional · — | Exercitar no processo original |
| R162 | Motor | Inicialização x64 e saída normal | rufus.c / WinMain | aprovado · D | Somente runner Windows |
| R163 | Motor | Início bloqueado sem destino | rufus.c / EnableControls | aprovado · D | Não comprova todos os bloqueios de escrita |
| R164 | Motor | Lista de modalidades básicas | rufus.c / SetBootOptions | aprovado · D | Contagem padrão, sem selecionar |
| R165 | Motor | Parâmetro de GUI | rufus.c / getopt_long | aprovado · D | Sem controle remoto |
| R166 | Motor | Preferência de ISO, idioma e sistema de arquivos | rufus.c / getopt_long | condicional · — | Sem API de gravação em lote |
| R167 | Motor | Exclusão mútua entre instâncias | rufus.c / WinMain | condicional · — | Exercitar concorrência |
| R168 | Motor | Atualização do aplicativo original | net.c, stdlg.c | condicional · — | Desligada na execução isolada |
| R169 | Motor | Verificação de processos em uso | process.c | condicional · — | Sem manipulação de aplicativos |
| R170 | Motor | Salvar volume em ISO UDF | iso.c / IsoSaveImageThread | condicional · — | Requer ferramenta externa verificada |
| R171 | Motor | Escrita e releitura de arquivo comum | stdio.c / WriteFileWithRetry | aprovado · F | Sem acesso físico |
| R172 | Motor | Rejeitar membro e imagem inexistentes | iso.c / ReadISOFileToBuffer | aprovado · I | Entrada negativa local |
| R173 | Motor | Detecção de imagem sem marcador | drive.c, vhd.c | aprovado · IMG | Arquivo sintético |
| R174 | Motor | Identificação do cabeçalho WIM | vhd.c / IsBootableImage | aprovado · W | Arquivo de dados |
| R175 | Motor | Cópia de recursos UEFI e localização no PE | rufus.rc, resource.h | aprovado · R+ | Comparação do build com recursos de origem |
| R176 | Motor | Registro de boot Rufus | ms-sys / br.c, fat16.c, fat32.c, ntfs.c | aprovado · BR | Arquivo temporário, sem particionar, formatar ou iniciar |
| R177 | Motor | Registro de boot Windows 7 | ms-sys / br.c, fat16.c, fat32.c, ntfs.c | aprovado · BR | Arquivo temporário, sem particionar, formatar ou iniciar |
| R178 | Motor | Registro de boot ReactOS | ms-sys / br.c, fat16.c, fat32.c, ntfs.c | aprovado · BR | Arquivo temporário, sem particionar, formatar ou iniciar |
| R179 | Motor | Registro de boot Syslinux MBR | ms-sys / br.c, fat16.c, fat32.c, ntfs.c | aprovado · BR | Arquivo temporário, sem particionar, formatar ou iniciar |
| R180 | Motor | Registro de boot Syslinux GPT | ms-sys / br.c, fat16.c, fat32.c, ntfs.c | aprovado · BR | Arquivo temporário, sem particionar, formatar ou iniciar |
| R181 | Motor | Registro de boot GRUB4DOS | ms-sys / br.c, fat16.c, fat32.c, ntfs.c | aprovado · BR | Arquivo temporário, sem particionar, formatar ou iniciar |
| R182 | Motor | Registro de boot GRUB 2 | ms-sys / br.c, fat16.c, fat32.c, ntfs.c | aprovado · BR | Arquivo temporário, sem particionar, formatar ou iniciar |
| R183 | Motor | Registro de boot FAT16 FreeDOS | ms-sys / br.c, fat16.c, fat32.c, ntfs.c | aprovado · BR | Arquivo temporário, sem particionar, formatar ou iniciar |
| R184 | Motor | Registro de boot FAT32 FreeDOS | ms-sys / br.c, fat16.c, fat32.c, ntfs.c | aprovado · BR | Arquivo temporário, sem particionar, formatar ou iniciar |
| R185 | Motor | Registro de boot FAT32 PE | ms-sys / br.c, fat16.c, fat32.c, ntfs.c | aprovado · BR | Arquivo temporário, sem particionar, formatar ou iniciar |
| R186 | Motor | Registro de boot NTFS | ms-sys / br.c, fat16.c, fat32.c, ntfs.c | aprovado · BR | Arquivo temporário, sem particionar, formatar ou iniciar |
| A01 | Comando avançado | Prioridade do trabalho de formatação e cópia | rufus.c L3964 | condicional · — | Condicional, não acionado |
| A02 | Comando avançado | Diagnóstico USB | rufus.c L3981 | condicional · — | Condicional, não acionado |
| A03 | Comando avançado | Controle de bloqueio de unidade | rufus.c L3990 | condicional · — | Condicional, não acionado |
| A04 | Comando avançado | MBR do Rufus | rufus.c L3996 | condicional · — | Condicional, não acionado |
| A05 | Comando avançado | Detecção de capacidade falsa | rufus.c L4003 | condicional · — | Condicional, não acionado |
| A06 | Comando avançado | Ciclo de porta | rufus.c L4014 | condicional · — | Condicional, não acionado |
| A07 | Comando avançado | Limpeza dos arquivos auxiliares | rufus.c L4021 | condicional · — | Condicional, não acionado |
| A08 | Comando avançado | Modo de instalação ampliado | rufus.c L4029 | condicional · — | Condicional, não acionado |
| A09 | Comando avançado | Listagem de HDD USB | rufus.c L4038 | condicional · — | Condicional, não acionado |
| A10 | Comando avançado | Listagem virtual | rufus.c L4049 | condicional · — | Condicional, não acionado |
| A11 | Comando avançado | Cálculo SHA-512 | rufus.c L4058 | condicional · — | Condicional, não acionado |
| A12 | Comando avançado | Interpretação de ISO | rufus.c L4065 | condicional · — | Condicional, não acionado |
| A13 | Comando avançado | Joliet | rufus.c L4078 | condicional · — | Condicional, não acionado |
| A14 | Comando avançado | Rock Ridge | rufus.c L4087 | condicional · — | Condicional, não acionado |
| A15 | Comando avançado | FAT32 grande | rufus.c L4093 | condicional · — | Condicional, não acionado |
| A16 | Comando avançado | Verificação de marcador | rufus.c L4101 | condicional · — | Condicional, não acionado |
| A17 | Comando avançado | Compressão NTFS | rufus.c L4109 | condicional · — | Condicional, não acionado |
| A18 | Comando avançado | Captura óptica | rufus.c L4115 | condicional · — | Condicional, não acionado |
| A19 | Comando avançado | Tipo ESP | rufus.c L4120 | condicional · — | Condicional, não acionado |
| A20 | Comando avançado | Indexação | rufus.c L4128 | condicional · — | Condicional, não acionado |
| A21 | Comando avançado | Preferências persistidas | rufus.c L4136 | condicional · — | Condicional, não acionado |
| A22 | Comando avançado | Limite de tamanho | rufus.c L4143 | condicional · — | Condicional, não acionado |
| A23 | Comando avançado | Datas de extração | rufus.c L4152 | condicional · — | Condicional, não acionado |
| A24 | Comando avançado | Unidades de medida | rufus.c L4159 | condicional · — | Condicional, não acionado |
| A25 | Comando avançado | Formatação via VDS | rufus.c L4167 | condicional · — | Condicional, não acionado |
| A26 | Comando avançado | Detecção VMware | rufus.c L4177 | condicional · — | Condicional, não acionado |
| A27 | Comando avançado | Limpeza de preferências AutoRun | rufus.c L4185 | condicional · — | Condicional, não acionado |
| A28 | Comando avançado | Teste de atualização | rufus.c L4192 | condicional · — | Condicional, não acionado |
| A29 | Comando avançado | Zerar unidade | rufus.c L4200 | condicional · — | Condicional, não acionado |
| A30 | Comando avançado | Zerar com otimização | rufus.c L4208 | condicional · — | Condicional, não acionado |
| A31 | Comando avançado | Modo escuro | rufus.c L4219 | condicional · — | Condicional, não acionado |
| A32 | Comando avançado | Modo especialista | rufus.c L4229 | condicional · — | Condicional, não acionado |
| A33 | Comando avançado | Listagem de removíveis adicionais | rufus.c L4237 | condicional · — | Condicional, não acionado |
| A34 | Comando avançado | Teste de atualização e data | rufus.c L4257 | condicional · — | Condicional, não acionado |
