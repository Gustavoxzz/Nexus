# Boot Creator · decisões e procedência

**Atualização de 29/12/2026.** A [integração de laboratório](INTEGRATION_140.md) adotou processo nativo independente de leitura e regras. As alternativas e decisões de 28/12 ficam como histórico. Consulte o [inventário atual](RUFUS_PARITY.md).

## Auditoria de 28/12/2026

Base pública Gustavoxzz/Nexus, branch `feat/windows-deployment-140` em `2435b73`. Nenhuma licença global do Nexus identificada na raiz. Os avisos MIT da base WPF e os das dependências continuam em vigor. Publicar código no GitHub não resolve licenciamento de obras combinadas.

Referência do proprietário `rufus-master.zip`, SHA-256 `60d9fd7df0d9f9ed44895b211368888d5c0d173af83758e37cc9649911286b22`. O comentário do ZIP identifica [2d3f2ddb06b140c6002cd899bbd63ebe9a1c4cfe](https://github.com/pbatard/rufus/tree/2d3f2ddb06b140c6002cd899bbd63ebe9a1c4cfe), commit existente no upstream. O identificador do arquivo não constitui assinatura. Leitura estática seletiva, sem compilar ou executar o anexo. A aplicação C/Win32 tem recursos, diálogos, traduções, configuração, acesso administrativo e vários projetos MSVC em `.vs`. O motor usa estado global, status de formatação, chamadas de progresso, mensagens e cancelamento da aplicação. Não foi localizada uma interface estável de biblioteca ou CLI com todo o contrato necessário.

### Mapa das principais dependências observadas

| Arquivo em src | Responsabilidade | Cadeia relevante para extração |
|---|---|---|
| dev.c | Inventário, remoção e portas | dev.h, drive.h, SetupAPI, hub USB, recursos e configurações |
| drive.c | Handles, bloqueios e layout | VDS, IOCTL, ntdll.h, mbr_types.h e gpt_types.h, setores via ms-sys |
| format.c | FormatThread, sistemas de arquivos e PBR | drive, VHD, WUE, ms-sys, estado e callbacks Win32 |
| format_fat32.c | FAT32 grande | drive, format, file, E/S bruta e progresso |
| format_ext.c | Famílias ext | ext2fs, drive e interface de formatação |
| iso.c | Análise e extração | libcdio, ISO9660, UDF, libfat, bled, VHD, UI |
| wue.c | WinPE, edições e respostas | XML, WIM, registro, mídia e localização |
| xml.c | ezxml modificado | xml.h, rufus.h, msapi_utf8, aviso MIT de Aaron Voisine |
| badblocks.c | Testes de escrita e leitura | file.h, badblocks.h, status e mensagens |
| hash.c | Hash de imagem e regiões EFI | db.h, efi.h, winio, aceleração, UI |
| vhd.c | VHD e funções WIM | APIs Windows de disco virtual, wimlib, bled, registro |
| syslinux.c | Instalação para BIOS | libfat, libinstaller, NTFS, recursos de boot |
| pki.c | Assinatura, emissor e carimbo de tempo | criptografia Windows, certificados, UI e localização |

Mapa por subsistema e includes, sem alegar fechamento de todas as configurações condicionais do linker. O cabeçalho de format.c e dos dois formatadores indica GPL-3.0-or-later. Outros arquivos e binários têm termos próprios. Uma distribuição derivada exigiria revisão de compatibilidade, avisos, termos aplicáveis, fonte correspondente, scripts de compilação e direitos dos componentes agregados. Separar um processo por si só não decide a questão. A base MIT de ezxml não torna permissivo todo o conjunto integrado.

[UEFI:NTFS](https://github.com/pbatard/uefi-ntfs/tree/3d4316490dda4f5900415c1f1b3ad732ed0dba16) examinado separadamente. Loader EFI em C, GPL-2.0-or-later, com ambiente EFI e dependência de driver de sistema de arquivos. Revisão de licença do driver, origem dos binários, assinatura, revogações e testes por firmware continuam pendentes. Nenhum binário, recurso de boot, driver ou código de Rufus ou UEFI:NTFS foi integrado.

### Alternativas

| Alternativa | Custo, distribuição, atualização e teste | Decisão |
|---|---|---|
| A. Extrair o motor C | Portar estado, recursos e callbacks. Custo alto de sincronização com upstream e auditoria GPL. Boa amplitude de formatos, persistem operações brutas. | Adiada |
| B. DLL com ABI C | Mesmo trabalho de extração, riscos de memória no processo WPF, empacotamento nativo x64, versionamento de ABI e mesmos requisitos de licença. | Adiada |
| C. Worker isolado | Permite processo curto, limites e testes de IPC. Exige autenticar cliente, ACL, nonce, validação no servidor e instalador protegido. Se derivado, revisar GPL. | Reavaliar antes de qualquer operação elevada |
| D. Serviços independentes | Menos formatos e testes de firmware ainda necessários. C# com Storage, DISM e APIs Windows. Sem binários de boot adicionais. Testes isolam política, arquivos e interface. | Escolhida para cópia em FAT32 |

### Execução

`DeploymentPanel.Boot` organiza a interface. `BootStorage` consulta o Storage com PowerShell de sistema, sem perfil, e monta a ISO para leitura. `BootSafety` modela identidade e autorização. `BootEngine` serializa o trabalho, repete validações e chama DISM quando necessário. `MediaFiles` confere caminhos e estrutura e copia em blocos de 1 MiB. Só o WIM dividido exige espaço temporário adicional relevante. A releitura e a segunda análise da ISO aumentam o tempo de criação.

Manifesto asInvoker. Não há IPC elevado nem elevação automática. Falha de privilégio interrompe a análise. As ferramentas do Windows são chamadas com caminhos de sistema e comandos predefinidos. Rotinas de preparação de VHDX existem apenas na automação de testes. [Limites de segurança](DISK_SAFETY.md).

### Compilar e manter

Em Windows x64 com SDK definido pelo global.json, use o fluxo [.github/workflows/wpf-ci.yml](../.github/workflows/wpf-ci.yml). Ele restaura, compila, testa, publica self-contained, coleta os avisos e usa Inno Setup para produzir os artefatos. Os scripts de discos virtuais exigem runner hospedado. A atualização das referências exige fixar nova revisão, comparar licenças, recursos e comportamentos, rever a matriz, atualizar os testes e registrar as alterações antes da integração.
