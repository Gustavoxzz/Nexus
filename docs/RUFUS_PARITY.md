# Paridade Rufus · 1.4.0 experimental

[Origem fixada](https://github.com/pbatard/rufus/tree/bed2c33669048a432c7135441d8cbcae72fd315f/src) e [UEFI:NTFS](https://github.com/pbatard/uefi-ntfs/tree/3d4316490dda4f5900415c1f1b3ad732ed0dba16). Revisão por subsistema e etapas distintas de uma mesma operação. Consultar uma regra, formatar e validar boot são entregas distintas. Inventário de trabalho aberto. A lista não certifica cobertura de todas as combinações, opções ocultas ou builds.

[Leitor com varredura nativa](https://github.com/Gustavoxzz/Nexus/actions/runs/52686838035) · **N** em código indica [ponte de teste](../engines/upstream/dd-check.inc) e **V** em suíte indica [vetores originais e DD](https://github.com/Gustavoxzz/Nexus/actions/runs/52686294891). RAW, GZip, ZIP, BZip2, XZ e LZMA foram lidos de volta após escrita pelo motor em arquivo novo descartável. Os testes de máscara de setor não executam formatação.

[Teste nativo 4.16](https://github.com/Gustavoxzz/Nexus/actions/runs/52627075695) em laboratório com verificação independente de conflitos de autounattend.xml e unattend.xml na raiz e em sources. Sem emissão de mídia. A matriz abaixo mede o adaptador. A [matriz de 220 capacidades](RUFUS_PARITY_MATRIX.md) mede o original.

**VHD** marca o [ensaio de mídia em ambiente descartável](https://github.com/Gustavoxzz/Nexus/actions/runs/52775603429) em [extraction-test.ps1](../engines/rufus-lab/extraction-test.ps1). Windows preparou os volumes GPT/FAT32 e MBR/NTFS. O Rufus executou a análise e a extração. A inclusão e comparação do XML foram feitas pelo teste. A entrada T só aceita a ISO sintética fixada por hash. O comando W só divide o arquivo de teste e recusa diretório de saída preexistente. Esses caminhos não são compilados no produto. [Análise ISO e marcador DD](https://github.com/Gustavoxzz/Nexus/actions/runs/52775170398).

[Ensaio instalado em e0b2030](https://github.com/Gustavoxzz/Nexus/actions/runs/53252361868/job/164912430993) · Extração de ISO controlada em VHDX GPT/FAT32, cancelamento após bloco gravado, limpeza e nova montagem com verificação de quatro arquivos passaram em instalação limpa e atualização. Permanecem parciais para imagens gerais.

[Evidência de firmware](https://github.com/Gustavoxzz/Nexus/actions/runs/53157085781) · SeaBIOS saiu com 85. As duas rotas OVMF saíram com 87, após leitura do XML exato pelo convidado. Nenhuma iniciou o Windows Setup. A [integração instalada](INTEGRATION_140.md) usa processo separado também para DD de arquivo. R026–R029 e R037 são acessíveis via WPF com o componente correspondente. [A DLL instalada](https://github.com/Gustavoxzz/Nexus/actions/runs/53157085788/job/164609034120) retornou quatro hashes, com SHA-256 conferido separadamente, e copiou uma IMG com o executável provisionado no runner. Não houve teste individual de todos os comandos na interface instalada. O conjunto distribuível continua vazio. A exposição de operações parciais não aumenta os cinco itens completos no laboratório.

**Critério de produto** · 0/161 operações nativas do Rufus completas no instalador normal. Todas as 161 ainda exigem integração ou homologação. A coluna de estado abaixo informa o estágio de engenharia. Nenhum resultado exclusivo do laboratório recebe crédito de produção.

- Implementação completa no recorte de laboratório · **5/161 (3,11%)**. 104 parciais, 13 não iniciadas, 39 bloqueadas. Em e8d3325 eram 99 parciais. Nenhuma retirada do denominador. O instalador contém zero funções nativas do Rufus.
- Validação final de mídia e distribuição · **0/161 (0%)**. Paridade final total e aplicável comprovada 0%. O denominador é provisório. Não atribuir esse percentual de implementação ao universo inteiro do Rufus.
- I indica implementada no laboratório aguardando homologação. P indica parcial. A indica não iniciada. X indica bloqueada. A falta de teste mantém uma função pendente. Dependência transversal de Windows x64.
- Código em [src/Nexus.Wpf](../src/Nexus.Wpf). R identifica RufusProbe, DeploymentPanel.Boot e [adaptação nativa](../engines/rufus-lab). B identifica BootEngine, BootStorage, BootSafety, MediaFiles, SetupMedia e DeploymentPanel.Boot. S identifica UnattendEngine. Traço indica ausência de implementação correspondente.
- [Evidências e resultados](INTEGRATION_140.md). L identifica o contrato em engines/rufus-lab/Program.cs, B identifica BootCreatorTests e ensaios em VHDX, E identifica Engine140Tests. A associação é por subsistema. Cada linha sem ensaio individual completo ainda precisa de homologação. Traço indica ausência de teste específico.

**VM** identifica os [ensaios de firmware](INTEGRATION_140.md) em [boot-test.ps1](../engines/rufus-lab/boot-test.ps1). O [primeiro ensaio](https://github.com/Gustavoxzz/Nexus/actions/runs/53061133176) confirmou o MBR ativo, a cópia DD, a chegada ao setor de teste via SeaBIOS e a montagem nativa com resposta protegida. Falhou na carga do OVMF como BIOS. A [nova execução](https://github.com/Gustavoxzz/Nexus/actions/runs/53061963608) separa o firmware dos dados persistentes. Os resultados se limitam às imagens sintéticas indicadas.

| ID | Categoria | Operação | Origem | Nexus | Testes | Estado | Dependências, evidência e limites |
|---|---|---|---|---|---|---|---|
| R001 | Dispositivo | Inventário USB | dev.c, drive.c | B | B | P | WMI/Storage do Nexus. A enumeração nativa ainda depende da janela. |
| R002 | Dispositivo | Atualização por topologia | dev.c, drive.c | B | B | P | WMI/Storage do Nexus. A enumeração nativa ainda depende da janela. |
| R003 | Dispositivo | Identidade e número de série | dev.c, drive.c | B | B | P | WMI/Storage do Nexus. A enumeração nativa ainda depende da janela. |
| R004 | Dispositivo | Fabricante e modelo | dev.c, drive.c | B | B | P | WMI/Storage do Nexus. A enumeração nativa ainda depende da janela. |
| R005 | Dispositivo | Capacidade e espaço | dev.c, drive.c | B | B | P | WMI/Storage do Nexus. A enumeração nativa ainda depende da janela. |
| R006 | Dispositivo | Barramento e tipo | dev.c, drive.c | B | B | P | WMI/Storage do Nexus. A enumeração nativa ainda depende da janela. |
| R007 | Dispositivo | Unidades removíveis | dev.c, drive.c | B | B | P | WMI/Storage do Nexus. A enumeração nativa ainda depende da janela. |
| R008 | Dispositivo | Partições e volumes | dev.c, drive.c | B | B | P | WMI/Storage do Nexus. A enumeração nativa ainda depende da janela. |
| R009 | Dispositivo | Listagem avançada de HDD USB | dev.c, smart.c | — | — | A | Requer identificar o dispositivo sem expandir a lista de destinos graváveis. |
| R010 | Dispositivo | Discos virtuais | dev.c, smart.c | — | — | A | Requer identificar o dispositivo sem expandir a lista de destinos graváveis. |
| R011 | Dispositivo | Leitores de cartão | dev.c, smart.c | — | — | A | Requer identificar o dispositivo sem expandir a lista de destinos graváveis. |
| R012 | Dispositivo | SMART de mídia | dev.c, smart.c | — | — | A | Requer identificar o dispositivo sem expandir a lista de destinos graváveis. |
| R013 | Proteções | Disco do sistema e crítico | drive.c, format.c, process.c | B | B | P | Regras do Nexus para análise. Revalidar em dispositivo real somente após autorização. |
| R014 | Proteções | Partição de boot, paginação e dump | drive.c, format.c, process.c | B | B | P | Regras do Nexus para análise. Revalidar em dispositivo real somente após autorização. |
| R015 | Proteções | Origem diferente do destino | drive.c, format.c, process.c | B | B | P | Regras do Nexus para análise. Revalidar em dispositivo real somente após autorização. |
| R016 | Proteções | Revalidação da identidade | drive.c, format.c, process.c | B | B | P | Regras do Nexus para análise. Revalidar em dispositivo real somente após autorização. |
| R017 | Proteções | Mudança de topologia | drive.c, format.c, process.c | B | B | P | Regras do Nexus para análise. Revalidar em dispositivo real somente após autorização. |
| R018 | Proteções | Serialização de operações | drive.c, format.c, process.c | B | B | P | Regras do Nexus para análise. Revalidar em dispositivo real somente após autorização. |
| R019 | Proteções | Colisão de arquivos | drive.c, format.c, process.c | B | B | P | Regras do Nexus para análise. Revalidar em dispositivo real somente após autorização. |
| R020 | Proteções | Desconexão e cancelamento | drive.c, format.c, process.c | B | B | P | Cancelamento por token durante extração da ISO de teste. Sem validação de troca de dispositivo real. |
| R021 | Proteções | Desmontagem e bloqueio exclusivo | drive.c, format.c | B | B | X | Escrita desabilitada no serviço e na tela. Sem teste de autorização privilegiada em mídia. |
| R022 | Proteções | Confirmação destrutiva final | drive.c, format.c | B | B | X | Escrita desabilitada no serviço e na tela. Sem teste de autorização privilegiada em mídia. |
| R023 | Proteções | Revalidação imediatamente antes da escrita | drive.c, format.c | B | B | X | Escrita desabilitada no serviço e na tela. Sem teste de autorização privilegiada em mídia. |
| R024 | Proteções | Exclusão de partições | drive.c, format.c | B | B | X | Escrita desabilitada no serviço e na tela. Sem teste de autorização privilegiada em mídia. |
| R025 | Proteções | Escrita direta em unidade física | drive.c, format.c | B | B | X | Escrita desabilitada no serviço e na tela. Sem teste de autorização privilegiada em mídia. |
| R026 | Leitura | MD5 | hash.c / HashFile | R | L | I | Arquivo local fixo sem links. MD5 e SHA-1 apenas para comparação legada. Ainda sem distribuição. |
| R027 | Leitura | SHA-1 | hash.c / HashFile | R | L | I | Arquivo local fixo sem links. MD5 e SHA-1 apenas para comparação legada. Ainda sem distribuição. |
| R028 | Leitura | SHA-256 | hash.c / HashFile | R | L | I | Inspeção Windows com SHA-256 de fonte independente antes da análise. O motor recalcula o hash mantendo a origem aberta. Sem atestado de procedência. |
| R029 | Leitura | SHA-512 | hash.c / HashFile | R | L | I | Arquivo local fixo sem links. MD5 e SHA-1 apenas para comparação legada. Ainda sem distribuição. |
| R030 | Leitura | UDF | iso.c / ReadISOFileToBuffer | R | L | P | Caminhos predefinidos, duas variantes de caixa. Não constitui análise completa do boot. |
| R031 | Leitura | ISO9660 e Joliet | iso.c / ReadISOFileToBuffer | R | L | P | Varredura e extração de Joliet fixado no CI com conferência do manifesto. Leitura geral não autoriza extração. |
| R032 | Leitura | EFI BOOTX64 | iso.c / ReadISOFileToBuffer | R | L | P | Caminhos predefinidos, duas variantes de caixa. Não constitui análise completa do boot. |
| R033 | Leitura | GRUB | iso.c / ReadISOFileToBuffer | R | L | P | Caminhos predefinidos, duas variantes de caixa. Não constitui análise completa do boot. |
| R034 | Leitura | ISOLINUX | iso.c / ReadISOFileToBuffer | R | L | P | Caminhos predefinidos, duas variantes de caixa. Não constitui análise completa do boot. |
| R035 | Leitura | BOOTMGR | iso.c / ReadISOFileToBuffer | R | L | P | Caminhos predefinidos, duas variantes de caixa. Não constitui análise completa do boot. |
| R036 | Leitura | Presença de resposta na raiz | iso.c / ExtractISO e ReadISOFileToBuffer | R | L | P | Quatro nomes em raiz e sources mais Panther em $OEM$. Conflitos impedem o plano. |
| R037 | Leitura | Detecção de assinatura de setor de boot em IMG | drive.c / AnalyzeMBR | R | L | I | Marcador em IMG local de setor 512. Não assegura boot. |
| R038 | Leitura | GZip | format.c / WriteDrive e vhd.c | N | V | P | WriteDrive em arquivo efêmero com releitura de 65536 bytes. Sem destino de dispositivo ou ação de escrita WPF. |
| R039 | Leitura | ZIP | format.c / WriteDrive e vhd.c | N | V | P | WriteDrive em arquivo efêmero com releitura de 65536 bytes. Sem destino de dispositivo ou ação de escrita WPF. |
| R040 | Leitura | LZW .Z | vhd.c, bled | R | L | P | Apenas detecção positiva de marcador. Ensaio específico gzip, demais formatos pendentes. |
| R041 | Leitura | LZMA | format.c / WriteDrive e vhd.c | N | V | P | WriteDrive em arquivo efêmero com releitura de 65536 bytes. Sem destino de dispositivo ou ação de escrita WPF. |
| R042 | Leitura | BZip2 | format.c / WriteDrive e vhd.c | N | V | P | WriteDrive em arquivo efêmero com releitura de 65536 bytes. Sem destino de dispositivo ou ação de escrita WPF. |
| R043 | Leitura | XZ | format.c / WriteDrive e vhd.c | N | V | P | WriteDrive em arquivo efêmero com releitura de 65536 bytes. Sem destino de dispositivo ou ação de escrita WPF. |
| R044 | Leitura | Zstandard | vhd.c, bled | R | L | P | Apenas detecção positiva de marcador. Ensaio específico gzip, demais formatos pendentes. |
| R045 | Leitura | VTSI | vhd.c, bled | R | L | P | Apenas detecção positiva de marcador. Ensaio específico gzip, demais formatos pendentes. |
| R046 | Leitura | Entrada FFU | vhd.c | — | — | A | Fluxos de montagem ausentes no protocolo. |
| R047 | Leitura | Entrada VHD | vhd.c / IsBootableImage | R | VHD | P | VHD gerado no runner. Montagem nativa somente leitura, marcador, capacidade, desmontagem e hash. Sem entrada livre pela interface. |
| R048 | Leitura | Entrada VHDX | vhd.c / IsBootableImage | R | VHD | P | VHDX gerado no runner. Montagem nativa somente leitura, marcador, capacidade, desmontagem e hash. Sem entrada livre pela interface. |
| R049 | Leitura | Identificação de imagens Windows | iso.c, vhd.c, wue.c | B | B | P | DISM e estrutura EFI existentes. Sem decisão final pelo Rufus. |
| R050 | Leitura | Edições e versão | iso.c, vhd.c, wue.c | B | B | P | DISM e estrutura EFI existentes. Sem decisão final pelo Rufus. |
| R051 | Leitura | Arquitetura | iso.c, vhd.c, wue.c | B | B | P | DISM e estrutura EFI existentes. Sem decisão final pelo Rufus. |
| R052 | Leitura | Idiomas | iso.c, vhd.c, wue.c | B | B | P | DISM e estrutura EFI existentes. Sem decisão final pelo Rufus. |
| R053 | Leitura | Detecção WIM, ESD, SWM | iso.c, vhd.c, wue.c | B | B | P | DISM e estrutura EFI existentes. Sem decisão final pelo Rufus. |
| R054 | Leitura | Limite FAT32 de 4 GiB | vhd.c / WimSplitFile | B + R | VHD | P | Peças SWM menores que 4 GiB e conferência independente. Falta FAT32 em instalação real. |
| R055 | Leitura | Divisão WIM | vhd.c / WimSplitFile | B + R | VHD | P | WIM sintético dividido pelo Rufus via wimlib. DISM aplicou as partes e conferiu cinco arquivos. Sem seleção nativa na interface de produção. |
| R056 | Leitura | Cálculo de espaço | iso.c, vhd.c, wue.c | B | B | P | DISM e estrutura EFI existentes. Sem decisão final pelo Rufus. |
| R057 | Leitura | Rock Ridge | iso.c / ExtractISO scan | R | L | P | Indício de links Rock Ridge. Sem prova com mídia Rock Ridge. |
| R058 | Leitura | Symlinks na ISO | iso.c / ExtractISO scan | R | L | P | Links UDF ou Rock Ridge bloqueiam o plano. Teste de contrato com flags. |
| R059 | Leitura | Detecção de híbridos | rufus.c, vhd.c / IsBootableImage | R | L | P | Após a leitura ISO o motor verifica o marcador DD. O relatório WPF do laboratório indica uma possível híbrida. Sem confirmação de inicialização ou gravação DD. |
| R060 | Leitura | El Torito e imagens EFI internas | iso.c / ExtractISO scan | R | L | P | Máscara EFI do motor. Não homologa boot nem extração El Torito. |
| R061 | Leitura | Identificação de versões Syslinux | iso.c / ExtractISO scan | R | L | P | Versão numérica do motor, inclusive eventual fallback. Sem fixture específica. |
| R062 | Leitura | Identificação de versões GRUB | iso.c / ExtractISO scan | R | L | P | Relata se a versão foi reconhecida. Não expõe a string original. |
| R063 | Leitura | Manifesto MD5 interno | iso.c / ExtractISO scan | R | L | P | Detecção do manifesto. Não verifica seus hashes internos. |
| R064 | Compatibilidade | MBR | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | R | L | P | Regras originais de família em laboratório. Faltam restrições de volume, tamanho, build e imagem. |
| R065 | Compatibilidade | GPT | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | R | L | P | Regras originais de família em laboratório. Faltam restrições de volume, tamanho, build e imagem. |
| R066 | Compatibilidade | SFD | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | R | L | P | Regras originais de família em laboratório. Faltam restrições de volume, tamanho, build e imagem. |
| R067 | Compatibilidade | UEFI | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | N + R | V + VM | P | Seleção e boot OVMF em fixture GPT/FAT32. Faltam combinações reais. |
| R068 | Compatibilidade | Legacy BIOS | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | R | L + VM | P | SeaBIOS executou o MBR criado pelo Rufus e chegou ao setor de diagnóstico. Não há Windows nessa imagem. |
| R069 | Compatibilidade | Dual | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | R | L | P | Regras originais de família em laboratório. Faltam restrições de volume, tamanho, build e imagem. |
| R070 | Compatibilidade | FAT16 | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | R | L | P | Regras originais de família em laboratório. Faltam restrições de volume, tamanho, build e imagem. |
| R071 | Compatibilidade | FAT32 | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | R | L | P | Regras originais de família em laboratório. Faltam restrições de volume, tamanho, build e imagem. |
| R072 | Compatibilidade | NTFS | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | R | L | P | Regras originais de família em laboratório. Faltam restrições de volume, tamanho, build e imagem. |
| R073 | Compatibilidade | UDF | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | R | L | P | Regras originais de família em laboratório. Faltam restrições de volume, tamanho, build e imagem. |
| R074 | Compatibilidade | exFAT | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | R | L | P | Regras originais de família em laboratório. Faltam restrições de volume, tamanho, build e imagem. |
| R075 | Compatibilidade | ReFS | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | R | L | P | Regras originais de família em laboratório. Faltam restrições de volume, tamanho, build e imagem. |
| R076 | Compatibilidade | ext2 | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | R | L | P | Regras originais de família em laboratório. Faltam restrições de volume, tamanho, build e imagem. |
| R077 | Compatibilidade | ext3 | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | R | L | P | Regras originais de família em laboratório. Faltam restrições de volume, tamanho, build e imagem. |
| R078 | Compatibilidade | ext4 | rufus.c / SetAllowedFileSystems, SetPartitionSchemeAndTargetSystem | R | L | P | Regras originais de família em laboratório. Faltam restrições de volume, tamanho, build e imagem. |
| R079 | Formatação | Criar MBR | format.c, drive.c, format_fat32.c, format_ext.c | R | VM | P | WriteMBR no arquivo de teste, partição ativa, releitura e boot SeaBIOS. A tabela de teste vem do ensaio. Sem destino físico. |
| R080 | Formatação | Criar GPT | format.c, drive.c, format_fat32.c, format_ext.c | — | — | X | Sem endpoint de escrita. Exige VHD descartável e cadeia privilegiada homologada. |
| R081 | Formatação | Alinhamento | format.c, drive.c, format_fat32.c, format_ext.c | — | — | X | Sem endpoint de escrita. Exige VHD descartável e cadeia privilegiada homologada. |
| R082 | Formatação | Criar SFD | format.c, drive.c, format_fat32.c, format_ext.c | — | — | X | Sem endpoint de escrita. Exige VHD descartável e cadeia privilegiada homologada. |
| R083 | Formatação | Partição extra de compatibilidade BIOS | format.c, drive.c, format_fat32.c, format_ext.c | — | — | X | Sem endpoint de escrita. Exige VHD descartável e cadeia privilegiada homologada. |
| R084 | Formatação | Tamanho de cluster | rufus.c / SetFileSystemAndClusterSize | R | L | P | Geometria do Rufus em laboratório para setores lógicos de 512 e 4096 bytes. Consulta de clusters e padrão, sem formatação. |
| R085 | Formatação | Rótulo | format.c, drive.c, format_fat32.c, format_ext.c | — | — | X | Sem endpoint de escrita. Exige VHD descartável e cadeia privilegiada homologada. |
| R086 | Formatação | Ícone e rótulo estendidos | format.c, drive.c, format_fat32.c, format_ext.c | — | — | X | Sem endpoint de escrita. Exige VHD descartável e cadeia privilegiada homologada. |
| R087 | Formatação | Rápida | format.c, drive.c, format_fat32.c, format_ext.c | — | — | X | Sem endpoint de escrita. Exige VHD descartável e cadeia privilegiada homologada. |
| R088 | Formatação | Completa | format.c, drive.c, format_fat32.c, format_ext.c | — | — | X | Sem endpoint de escrita. Exige VHD descartável e cadeia privilegiada homologada. |
| R089 | Formatação | FAT16 | rufus.c / SetFileSystemAndClusterSize | R | L | P | Geometria do Rufus em laboratório para setores lógicos de 512 e 4096 bytes. Consulta de clusters e padrão, sem formatação. |
| R090 | Formatação | FAT32 | rufus.c / SetFileSystemAndClusterSize | R | L | P | Geometria do Rufus em laboratório para setores lógicos de 512 e 4096 bytes. Consulta de clusters e padrão, sem formatação. |
| R091 | Formatação | FAT32 grande | rufus.c / SetFileSystemAndClusterSize | R | L | P | Geometria do Rufus em laboratório para setores lógicos de 512 e 4096 bytes. Consulta de clusters e padrão, sem formatação. |
| R092 | Formatação | NTFS | rufus.c / SetFileSystemAndClusterSize | R | L | P | Geometria do Rufus em laboratório para setores lógicos de 512 e 4096 bytes. Consulta de clusters e padrão, sem formatação. |
| R093 | Formatação | UDF | rufus.c / SetFileSystemAndClusterSize | R | L | P | Geometria do Rufus em laboratório para setores lógicos de 512 e 4096 bytes. Consulta de clusters e padrão, sem formatação. |
| R094 | Formatação | exFAT | rufus.c / SetFileSystemAndClusterSize | R | L | P | Geometria do Rufus em laboratório para setores lógicos de 512 e 4096 bytes. Consulta de clusters e padrão, sem formatação. |
| R095 | Formatação | ReFS | format.c, drive.c, format_fat32.c, format_ext.c | — | — | X | Sem endpoint de escrita. Exige VHD descartável e cadeia privilegiada homologada. |
| R096 | Formatação | ext2 | rufus.c / SetFileSystemAndClusterSize | R | L | P | Geometria do Rufus em laboratório para setores lógicos de 512 e 4096 bytes. Consulta de clusters e padrão, sem formatação. |
| R097 | Formatação | ext3 | rufus.c / SetFileSystemAndClusterSize | R | L | P | Geometria do Rufus em laboratório para setores lógicos de 512 e 4096 bytes. Consulta de clusters e padrão, sem formatação. |
| R098 | Formatação | ext4 conforme build | format.c, drive.c, format_fat32.c, format_ext.c | — | — | X | Sem endpoint de escrita. Exige VHD descartável e cadeia privilegiada homologada. |
| R099 | Formatação | Compressão NTFS | format.c, drive.c, format_fat32.c, format_ext.c | — | — | X | Sem endpoint de escrita. Exige VHD descartável e cadeia privilegiada homologada. |
| R100 | Modalidade | Sem boot | rufus.c, dos.c, syslinux.c, format.c | R | L | P | Consulta de regras, sem gerar mídia. Recursos e licenças por validar. |
| R101 | Modalidade | FreeDOS | rufus.c, dos.c, syslinux.c, format.c | R | L | P | Consulta de regras, sem gerar mídia. Recursos e licenças por validar. |
| R102 | Modalidade | MS-DOS | rufus.c, dos.c, syslinux.c, format.c | R | L | P | Consulta de regras, sem gerar mídia. Recursos e licenças por validar. |
| R103 | Modalidade | Syslinux 4 | rufus.c, dos.c, syslinux.c, format.c | R | L | P | Consulta de regras, sem gerar mídia. Recursos e licenças por validar. |
| R104 | Modalidade | Syslinux 6 | rufus.c, dos.c, syslinux.c, format.c | R | L | P | Consulta de regras, sem gerar mídia. Recursos e licenças por validar. |
| R105 | Modalidade | ReactOS | rufus.c, dos.c, syslinux.c, format.c | R | L | P | Consulta de regras, sem gerar mídia. Recursos e licenças por validar. |
| R106 | Modalidade | GRUB4DOS | rufus.c, dos.c, syslinux.c, format.c | R | L | P | Consulta de regras, sem gerar mídia. Recursos e licenças por validar. |
| R107 | Modalidade | GRUB 2 | rufus.c, dos.c, syslinux.c, format.c | R | L | P | Consulta de regras, sem gerar mídia. Recursos e licenças por validar. |
| R108 | Modalidade | UEFI:NTFS | rufus.c, dos.c, syslinux.c, format.c | N + R | V + VM | P | OVMF leu a resposta em MBR/NTFS com UEFI:NTFS. Sem Windows Setup. |
| R109 | Mídia | Windows 10 | format.c, wue.c, vhd.c | B | B | P | Planejamento FAT32 para imagens x64 compatíveis. Teste de arquivos e divisão sem validar instalação. |
| R110 | Mídia | Windows 11 | format.c, wue.c, vhd.c | B | B | P | Planejamento FAT32 para imagens x64 compatíveis. Teste de arquivos e divisão sem validar instalação. |
| R111 | Mídia | Modo ISO com XML | iso.c / ExtractISO | N + R | V + VM | P | VirtualMedia, operação K do fork e ExtractISO original. ISO de dados restrita ao runner, XML sem segredos, inclusão exclusiva e verificação de quatro arquivos. Não validado com Windows oficial. |
| R112 | Mídia | Modo ISO sem XML | iso.c / ExtractISO | B + R | VHD | P | Extração em pasta vazia, sem arquivo de resposta. Segunda tentativa recusada. Sem boot. |
| R113 | Mídia | Verificação por releitura | iso.c / ExtractISO | B + R | VHD + VM | P | Comparação de SHA-256 para EFI, GRUB, XML e cópia DD. Falta conferir toda a árvore de uma ISO real. |
| R114 | Mídia | Windows Server | format.c, iso.c, vhd.c | — | — | X | Sem gravação e sem teste de boot. |
| R115 | Mídia | Linux ISO | format.c, iso.c, vhd.c | — | — | X | Sem gravação e sem teste de boot. |
| R116 | Mídia | Persistência Linux | format.c, iso.c, vhd.c | — | — | X | Sem gravação e sem teste de boot. |
| R117 | Mídia | Modo DD | format.c / WriteDrive e vhd.c | N + R | V + VM | P | WriteDrive em seis vetores e BIOS. WPF usa arquivo IMG novo com leitura de retorno. Sem destino físico. |
| R118 | Mídia | Windows To Go | format.c, iso.c, vhd.c | — | — | X | Sem gravação e sem teste de boot. |
| R119 | Mídia | Superfloppy | format.c, iso.c, vhd.c | — | — | X | Sem gravação e sem teste de boot. |
| R120 | Mídia | Mídia compactada | format.c, iso.c, vhd.c | — | — | X | Sem gravação e sem teste de boot. |
| R121 | Mídia | Recuperação após falha de escrita | format.c, iso.c, vhd.c | — | — | X | Sem gravação e sem teste de boot. |
| R122 | UEFI | Carregador UEFI:NTFS x64 | boot.c (UEFI:NTFS), pki.c, db.h | N + R | V + VM | P | Carregador iniciado no OVMF. Secure Boot e redistribuição seguem pendentes. |
| R123 | UEFI | Driver de sistema de arquivos EFI | pki.c, db.h, wue.c | N + R | V + VM | P | Driver intermediário permitiu ler NTFS no OVMF. Assinaturas, revogações, licenças e hardware pendentes. |
| R124 | UEFI | Secure Boot | pki.c, db.h, wue.c | — | — | X | Validar licenças, assinaturas, revogações e firmware antes de distribuição. |
| R125 | UEFI | DBX e revogações | pki.c, db.h, wue.c | — | — | X | Validar licenças, assinaturas, revogações e firmware antes de distribuição. |
| R126 | UEFI | Bootloaders Microsoft 2023 | pki.c, db.h, wue.c | — | — | X | Validar licenças, assinaturas, revogações e firmware antes de distribuição. |
| R127 | UEFI | Política SKU SiPolicy | pki.c, db.h, wue.c | — | — | X | Validar licenças, assinaturas, revogações e firmware antes de distribuição. |
| R128 | Experiência Windows | Conta local interativa | wue.c / UNATTEND_* | S | E | P | Fonte de verdade no Schneegans. Sem segunda resposta gerada pelo Rufus. |
| R129 | Experiência Windows | Idioma e região | wue.c / UNATTEND_* | S | E | P | Fonte de verdade no Schneegans. Sem segunda resposta gerada pelo Rufus. |
| R130 | Experiência Windows | Privacidade OOBE | wue.c / UNATTEND_* | S | E | P | Fonte de verdade no Schneegans. Sem segunda resposta gerada pelo Rufus. |
| R131 | Experiência Windows | Ajustes de conveniência | wue.c / UNATTEND_* | S | E | P | Fonte de verdade no Schneegans. Sem segunda resposta gerada pelo Rufus. |
| R132 | Experiência Windows | Requisito TPM | wue.c / UNATTEND_* | — | — | X | Não habilitado. Requer análise de suporte, segurança e impactos no destino. |
| R133 | Experiência Windows | Requisito Secure Boot | wue.c / UNATTEND_* | — | — | X | Não habilitado. Requer análise de suporte, segurança e impactos no destino. |
| R134 | Experiência Windows | Requisito RAM | wue.c / UNATTEND_* | — | — | X | Não habilitado. Requer análise de suporte, segurança e impactos no destino. |
| R135 | Experiência Windows | Conta sem rede | wue.c / UNATTEND_* | — | — | X | Não habilitado. Requer análise de suporte, segurança e impactos no destino. |
| R136 | Experiência Windows | Criar usuário | wue.c / UNATTEND_* | — | — | X | Não habilitado. Requer análise de suporte, segurança e impactos no destino. |
| R137 | Experiência Windows | Desligar criptografia automática | wue.c / UNATTEND_* | — | — | X | Não habilitado. Requer análise de suporte, segurança e impactos no destino. |
| R138 | Experiência Windows | Unidades internas offline | wue.c / UNATTEND_* | — | — | X | Não habilitado. Requer análise de suporte, segurança e impactos no destino. |
| R139 | Experiência Windows | Forçar S Mode | wue.c / UNATTEND_* | — | — | X | Não habilitado. Requer análise de suporte, segurança e impactos no destino. |
| R140 | Experiência Windows | Instalação silenciosa | wue.c / UNATTEND_* | — | — | X | Não habilitado. Requer análise de suporte, segurança e impactos no destino. |
| R141 | Diagnóstico | Blocos defeituosos | badblocks.c, drive.c | — | — | X | Os testes de escrita podem destruir dados. Sem autorização para mídia física. |
| R142 | Diagnóstico | Capacidade falsificada | badblocks.c, drive.c | — | — | X | Os testes de escrita podem destruir dados. Sem autorização para mídia física. |
| R143 | Diagnóstico | Número de passagens e padrões | badblocks.c, drive.c | — | — | X | Os testes de escrita podem destruir dados. Sem autorização para mídia física. |
| R144 | Aquisição | Download oficial Windows | net.c, pki.c | B | — | P | Apenas acesso à página oficial. Integração de download independente e licenças pendentes. |
| R145 | Aquisição | Fido e seleção de edição | net.c, pki.c | — | — | A | Cadeia de aquisição, certificados e termos pendentes. |
| R146 | Aquisição | Download de recursos de boot | net.c, pki.c | — | — | A | Cadeia de aquisição, certificados e termos pendentes. |
| R147 | Aquisição | Validação da assinatura de downloads | net.c, pki.c | — | — | A | Cadeia de aquisição, certificados e termos pendentes. |
| R148 | Exportação | Salvar disco óptico como ISO | iso.c, vhd.c | — | — | A | Exige leitura exclusiva e proteção de dados sensíveis. |
| R149 | Exportação | Exportar imagem de dispositivo | iso.c, vhd.c | — | — | A | Exige leitura exclusiva e proteção de dados sensíveis. |
| R150 | Exportação | Exportar VHD | iso.c, vhd.c | — | — | A | Exige leitura exclusiva e proteção de dados sensíveis. |
| R151 | Exportação | Exportar VHDX | iso.c, vhd.c | — | — | A | Exige leitura exclusiva e proteção de dados sensíveis. |
| R152 | Exportação | Salvar imagem comprimida | iso.c, vhd.c | — | — | A | Exige leitura exclusiva e proteção de dados sensíveis. |
| R153 | Operação | Progresso medido | ui.c, format.c, stdfn.c | B | B | P | Rufus modificado em iso.c informa bytes confirmados e aguarda reconhecimento do Nexus. Apenas extração virtual. |
| R154 | Operação | Taxa de transferência | ui.c, format.c, stdfn.c | B | B | P | Planejamento e laboratório de arquivos. Sem telemetria da escrita do motor original. |
| R155 | Operação | Tempo estimado | ui.c, format.c, stdfn.c | B | B | P | Planejamento e laboratório de arquivos. Sem telemetria da escrita do motor original. |
| R156 | Operação | Registro de auditoria | ui.c, format.c, stdfn.c | B | B | P | Planejamento e laboratório de arquivos. Sem telemetria da escrita do motor original. |
| R157 | Operação | Tratamento de erro | ui.c, format.c, stdfn.c | B | B | P | Planejamento e laboratório de arquivos. Sem telemetria da escrita do motor original. |
| R158 | Operação | Cancelamento | ui.c, format.c, stdfn.c | B | B | P | Interrupção após primeiro bloco original pelo cliente do runner, encerramento do subprocesso e limpeza da área parcial. Sem USB. |
| R159 | Ambiente | Tema e idioma | localization.c, darkmode.c, rufus.c | B | — | P | WPF pt-BR e temas do Nexus. Sem replicar a janela Win32. |
| R160 | Ambiente | Navegação por teclado | localization.c, darkmode.c, rufus.c | B | — | P | WPF pt-BR e temas do Nexus. Sem replicar a janela Win32. |
| R161 | Ambiente | Configurações da tarefa | localization.c, darkmode.c, rufus.c | B | — | P | WPF pt-BR e temas do Nexus. Sem replicar a janela Win32. |
