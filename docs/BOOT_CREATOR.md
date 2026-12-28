# Nexus Boot Creator · laboratório

Versão 1.4.0 de desenvolvimento. A operação é experimental e ainda não há uma combinação de boot homologada. [Arquitetura](BOOT_CREATOR_ARCHITECTURE.md) · [Segurança](DISK_SAFETY.md) · [Testes](TEST_MATRIX.md)

## Fluxo de validação pelo proprietário

1. Reserve uma máquina de laboratório e mídia USB removível descartável, vazia, com uma única partição FAT32 de dados já preparada. Prefira GPT para UEFI moderno. Não use o computador principal ou discos de backup.
2. Para instalação convencional, abra **Boot Creator** pelo menu. Para personalizar, abra **Windows Deployment**, escolha um dos dois perfis, confira a ISO, revise a prévia e avance da exportação para a oitava etapa. O projeto atual conserva a seleção da ISO durante a sessão. Reabra e confira a mídia se carregar um JSON salvo.
3. Escolha ou arraste uma ISO oficial x64 em disco fixo local. A Microsoft deve fornecer a soma SHA-256 por canal confiável. Compare a versão exata e o idioma. O botão abre a [página oficial](https://www.microsoft.com/software-download/windows11) no navegador. Não há redistribuição de ISOs.
4. Solicite a descoberta dos dispositivos e selecione explicitamente o USB. Confira identidade, capacidade e partições. Bloqueios de identidade, privilégios, formato ou espaço requerem revisão manual.
5. Em modo de projeto, confira o XML, a fila e os nomes incluídos. XML externo só é aceito pelo editor se corresponder ao projeto. O aplicativo usa a geração revisada, sem copiar comandos arbitrários. A resposta fica na raiz e o script autorizado em `sources\$OEM$\$$\Setup\Scripts\Nexus-FirstLogin.ps1`.
6. Analise o plano. Verifique SHA, tamanho, destino e estratégia antes de digitar o código descartável. Confirme novamente a fila, se houver, e a gravação. Uma troca de volume exige nova análise. Nunca remova o dispositivo durante a operação.
7. Aguarde a releitura. A barra de transferência inclui escrita e verificação. Etapas sem medida usam estado indeterminado. Cancelar pode aguardar o DISM. Não inicie por mídia incompleta. Ejete com segurança.
8. Confira o histórico local em `%LOCALAPPDATA%\Nexus\media.jsonl`. As últimas 100 entradas podem ser vistas e exportadas. A limpeza é confirmada. O registro inclui hora UTC, versão, tipo, soma esperada, perfil, capacidade, layout, estratégia, duração e resultado ou classe de erro. Não inclui número de série, caminhos ou conteúdo do XML.

## Estratégia

UEFI x64 em FAT32 GPT/MBR existente. Cópia de arquivos de instalação, BCD e estrutura EFI da imagem original. Verificação de cabeçalho PE x64. Entrada removível EFI copiada por último. WIM acima de 4.294.967.295 bytes requer DISM e espaço temporário em disco fixo para criar SWM de 3.800 MiB, conferir sequência e recalcular espaço. ESD grande, imagem já dividida, ISO com personalização detectada, múltiplas partições e USB reportado como fixo são recusados.

MBR por si só não ativa BIOS ou CSM. Sem instalação de bootloader Legacy, NTFS, UEFI:NTFS, gravação bruta ou suporte declarado para Secure Boot. Secure Boot depende de firmware, certificados e revogações. Não desligue proteções para fazer um teste passar.

Referências Microsoft · [criar mídia USB](https://learn.microsoft.com/windows-hardware/manufacture/desktop/install-windows-from-a-usb-flash-drive), [dividir WIM](https://learn.microsoft.com/windows-hardware/manufacture/desktop/split-a-windows-image--wim--file-to-span-across-multiple-dvds) e [DISM](https://learn.microsoft.com/windows-hardware/manufacture/desktop/dism-image-management-command-line-options-s14).
