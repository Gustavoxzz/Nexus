# Segurança dos destinos de mídia

A cópia DD instalada usa somente arquivo novo pelo [contrato de handles](INTEGRATION_140.md). A exportação opcional de layout [para QEMU](DEPLOYMENT.md) gera instruções destrutivas ao convidado. Não execute em hardware físico ou com passagem de discos. A pausa do WinPE não revalida identidade após troca de dispositivo. Mantenha hotplug desligado e o XML restrito ao laboratório.

**Trava da integração.** Em `compliance/gplv3-p0`, a tela não emite códigos e `BootEngine.Run` recusa qualquer tentativa com autorização, mesmo que válida. O modelo de consentimento consome inclusive falhas e expira por relógio monotônico em 120 segundos. O leitor do WPF é compilado em modo `--reader` e não aceita comandos de escrita. O executável usado para os ensaios de firmware é separado e nunca é copiado para o WPF. Os mecanismos abaixo descrevem também a implementação de cópia anterior e os testes isolados. Eles não liberam uso físico.

A interface só permite planejar o destino. Não há rota de apagar, limpar atributos, formatar, mudar partições, alterar o setor de boot ou elevar privilégios. Nunca autorize testes com dados importantes. Os scripts de VHDX do laboratório não fazem parte do aplicativo.

| Risco | Defesa implementada | Limite e próxima verificação |
|---|---|---|
| Windows, EFI ou boot em discos diferentes | Consultas independentes de sistema e boot no disco e na partição. Somente partição de dados GPT ou FAT32 MBR única e visível. | Testes com papéis simulados. Repetir com EFI separada em VM. |
| Paginação, dump ou origem no destino | Consultar pagefile, CrashControl e disco da ISO. Origem local fixa. Destino deve estar vazio exceto diretório de metadados do Windows. Arquivos adicionais vêm da memória. | Não se presume que a letra identifica o disco. Falhas de consulta bloqueiam o fluxo. Revisar redirecionamentos de dump em laboratório. |
| Dispositivo trocado | Número, caminho de dispositivo, identidade única no inventário, série, fabricante/modelo, capacidade, partição, GUID, letra e estado. Repetir inventário, eliminar ambiguidade e rejeitar alteração de espaço. | Identificadores USB podem ser falsificados. Não protege contra um dispositivo hostil que replique todas as propriedades. |
| Remoção ou alteração | Evento de volume invalida o plano. Antes de copiar, abrir referência à raiz e verificar série do volume e vínculo da letra ao GUID. Repetir nas operações em blocos e conferir o inventário final. | Handle de diretório não equivale a bloqueio exclusivo do disco. A cópia pode ficar parcial. Não há garantia de atomicidade ou contra remoção física. |
| Consentimento reutilizado | Código aleatório vinculado ao plano, SHA da ISO, opções, XML e script. Digitação e novo diálogo. Consumo único. Projetos não armazenam autorização. | Não existe permissão para formatação. Apenas uma execução por processo. Um futuro worker deve exigir protocolo autenticado e exclusão entre processos. |
| Gravação indevida | Nomes relativos limitados, sem caminhos absolutos, ADS, nomes reservados ou reparse points. Detecção de duplicatas, arquivos existentes, respostas e $OEM$ preexistentes. FileMode.CreateNew e releitura SHA-256. | Não substitui verificação de assinatura nem teste após ejetar. Não há rollback automático. |
| ISO maliciosa | Usar apenas mídia oficial conferida por canal independente. Montagem de leitura, sem rodar Setup. Hash obrigatório para aprovar o plano. | A análise inicial monta a imagem antes da comparação de hash. Nunca use ISOs desconhecidas. A ferramenta não autentica o publicador. |
| Ações de primeiro login | Sem parâmetros de shell livres. Seleções permitidas, prévia e confirmação adicional. Hash do script incluído na resposta. | Um atacante com escrita no USB pode alterar XML e script. Mantenha custódia da mídia e confira os hashes a partir de cópia segura. |

Em falha, cancele, aguarde o encerramento das operações externas, confirme a desmontagem e ejete de forma segura. Não inicialize mídia parcial. Reveja a identidade antes de decidir o destino dos arquivos. O Nexus não tenta excluir sobras do USB automaticamente.

Referências de engenharia · [MSFT_Disk](https://learn.microsoft.com/windows-hardware/drivers/storage/msft-disk), [nomes de volume](https://learn.microsoft.com/windows/win32/fileio/naming-a-volume), [discos virtuais](https://learn.microsoft.com/windows/win32/api/virtdisk/).

## Processo de laboratório

O processo filho de `packaging/wpf-vhd-worker.ps1` roda com a conta já autorizada do runner, fora do pacote distribuído. Ele cria exclusivamente um VHDX novo de 256 MiB em diretório aleatório. Não recebe caminhos de destino ou números de disco. A solicitação usa pipes anônimos herdados, desafio aleatório de 32 bytes, mensagem única, fechamento de entrada e mutex local. Falta ou duplicação de resposta cancela antes de criar o disco. O processo revalida a associação entre arquivo e dispositivo virtual antes de inicializar MBR. O ensaio GPT é separado.

Este protocolo testa o isolamento do laboratório. Não autentica um cliente WPF em uma fronteira UAC. Variáveis do CI não comprovam identidade. Não distribuir esse script como serviço privilegiado. O aplicativo permanece asInvoker, sem operação de formatação. Antes de um worker físico serão necessários identidade verificável do cliente, ACL do canal e binário, instalação protegida, consentimento privilegiado, bloqueio do dispositivo e ensaios de substituição, desconexão e concorrência.


## Limites dos ensaios de firmware

O fluxo interno usa um executável descartável com entradas compiladas para o teste. A operação de BIOS cria apenas arquivos novos no diretório atual, escreve o MBR e realiza cópia DD. As operações com ISO só extraem uma imagem gerada no runner e fixada por digest, em pasta exclusiva nova. A integração de XML exige o arquivo sintético esperado e falha se o destino já existir. O runner não recebe uma imagem de usuário nem um número de disco fornecido pelo operador.

A conversão para RAW ocorre depois de remover o anexo do VHDX. A partição auxiliar UEFI:NTFS é acrescentada à cópia de teste em arquivo regular. QEMU possui armazenamento efêmero e não recebe unidades reais. Os comandos adicionais do executável de ensaio **não são um serviço autenticado**. O isolamento do runner é parte do modelo. Para sair desse laboratório faltam autorização única entre processos, abertura exclusiva, revalidação da identidade pelo identificador aberto e testes de retirada, troca e cancelamento em cada etapa.
