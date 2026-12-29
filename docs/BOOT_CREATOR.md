# Nexus Boot Creator · laboratório

Versão 1.4.0 de desenvolvimento. A operação é experimental e ainda não há uma combinação de boot homologada. [Arquitetura](BOOT_CREATOR_ARCHITECTURE.md) · [Segurança](DISK_SAFETY.md) · [Testes](TEST_MATRIX.md)

## Planejamento em ambiente isolado

1. Confira o [escopo do instalador](INTEGRATION_140.md). A versão distribuída não tem o motor nativo e não emite autorização de cópia.
2. Em laboratório, escolha uma ISO oficial e compare com o SHA-256 publicado pela fonte. O analisador Windows pode montar a ISO temporariamente para leitura. Não use o anfitrião.
3. O destino FAT32 preexistente é analisado pelo Nexus. Confira origem, identidade, espaço, partições e indicação de WIM grande. A política de mídia bloqueia disco crítico, ambíguo ou com resposta conflitante.
4. Selecione instalação padrão ou o projeto atual com XML revisado. O resultado é um plano. A cópia, o particionamento e a formatação estão bloqueados. Não há código para digitar nesta revisão.
5. No laboratório com `RufusLab=true`, a análise nativa de arquivo não precisa montar a imagem. Ela indica hashes, arquivos encontrados ou marcador, conforme o tipo. O painel de regras não comprova a compatibilidade do dispositivo. Nenhum comando do protocolo escreve nele.
6. O ensaio com VHDX temporário usa o módulo de arquivos em CI. Não equivale a executar o motor de escrita Rufus ou a validar o boot.

## Estratégia de cópia anterior, atualmente bloqueada

UEFI x64 em FAT32 GPT/MBR existente. Cópia de arquivos de instalação, BCD e estrutura EFI da imagem original. Verificação de cabeçalho PE x64. Entrada removível EFI copiada por último. WIM acima de 4.294.967.295 bytes requer DISM e espaço temporário em disco fixo para criar SWM de 3.800 MiB, conferir sequência e recalcular espaço. ESD grande, imagem já dividida, ISO com personalização detectada, múltiplas partições e USB reportado como fixo são recusados.

MBR por si só não ativa BIOS ou CSM. Sem instalação de bootloader Legacy, NTFS, UEFI:NTFS, gravação bruta ou suporte declarado para Secure Boot. Secure Boot depende de firmware, certificados e revogações. Não desligue proteções para fazer um teste passar.

Referências Microsoft · [criar mídia USB](https://learn.microsoft.com/windows-hardware/manufacture/desktop/install-windows-from-a-usb-flash-drive), [dividir WIM](https://learn.microsoft.com/windows-hardware/manufacture/desktop/split-a-windows-image--wim--file-to-span-across-multiple-dvds) e [DISM](https://learn.microsoft.com/windows-hardware/manufacture/desktop/dism-image-management-command-line-options-s14).
