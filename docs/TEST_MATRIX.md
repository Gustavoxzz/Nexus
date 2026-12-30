# Evidências e homologação

[Estado da revisão e links](PROJECT_STATUS.md) · [Matriz Windows](WINDOWS_COMPATIBILITY.md) · [Riscos](DISK_SAFETY.md)

| Escopo | Ensaio | Alcance |
|---|---|---|
| Perfis | Presets, migração JSON, seleção, conflitos e prévia no WPF | Não prova efeito no Windows recém-instalado |
| XML | Importação, rejeição de DTD e divergências, XSD, passes, idioma, fuso, barra, caminhos longos e exportação | Teste local de geração. Falta Windows SIM por imagem |
| Fila | IDs, conflitos Gaming, integridade do script, exportação e parser do Windows PowerShell | Sem execução de pós-instalação |
| Disco | Papéis EFI, sistema, boot, paginação, dump, USB fixo e interno, série, GUID, partição, letra, troca e capacidade | Simulação por objetos. Sem acessar discos físicos para escrita |
| Autorização | Trocas de origem e configuração, repetição, uso concorrente do mesmo código | Valida política em memória |
| Arquivos | Caminhos, limites FAT32, cancelamento, truncamento, desconexão, não sobrescrever e reler | Dados temporários, falhas injetadas. Validação de imagem oficial pelo Setup pendente |
| Inventário e VHDX | Get-Disk e Storage do runner. VHDX novo de 256 MiB. GPT e FAT32 gerados só pelo teste. Gravação e leitura de XML e arquivo de exemplo | Não usa credencial de USB nem libera volumes virtuais no produto |
| Sessão avançada | Exportação PE comparada ao PEScriptCopy original, três seletores de imagem, limites de paginação, conflitos e limpeza opcional | Comparação de XML, sem executar comandos do convidado |
| Extração nativa | ExtractISO nos dois passes em imagem controlada, com GPT/FAT32 e MBR/NTFS preparados pelo Windows. Teste com e sem resposta e recusa de reuso | Não comprova formatação pelo Rufus nem início do Setup |
| WIM grande | WimSplitFile em 4.362.087.026 bytes. DISM recompôs cinco arquivos em diretório novo com SHA-256 conferido | Dados sintéticos sem sistema operacional |
| ISO UDF | IMAPI cria ISO sintética com WIM capturado de arquivo texto. Consulta DISM, valida hash antes e depois, verifica desmontagem e rejeita ausência de EFI | Não inclui instalador do Windows. Não testa uma ISO válida para boot |
| WPF | Seleção dos dois perfis, oito etapas, entrada independente, botão de gravação bloqueado, temas, janela compacta e capturas | Runner a 96 DPI. Conferir 120, 144 e 192 DPI e troca de monitor |
| Distribuição | Build Release, auditoria NuGet, publicador self-contained, instalador, atualização da 1.3.0 no runner, atalhos, reabertura, desinstalação e consulta anônima da release pública | Não substitui teste do atualizador após publicar nova release |

## Roteiro de laboratório pendente

Nenhum boot de instalação de Windows foi executado nesta rodada. Não havia VM de destino nem mídia oficial autorizada preparada. Um runner hospedado, um VHDX de dados ou um XML consistente não comprovam boot.

1. Criar VM isolada, sem discos compartilhados com o anfitrião. Guardar um snapshot vazio. Registrar versão do hipervisor, firmware, revisão da ISO oficial, SHA-256, índice, SKU, idioma e ADK.
2. Validar no Windows SIM da edição correspondente. Começar por Windows 11 25H2 x64 pt-BR e seguir a matriz para Windows 11 26H2, 24H2, LTSC 2024, Windows 10 22H2 e LTSC 2021. Identificar separadamente edições sem suporte.
3. Em cada linha aplicável, cruzar UEFI com Secure Boot habilitado, FAT32 em GPT e MBR, WIM pequeno e maior que 4 GiB, ESD pequeno, resposta ausente, Personalizado e Gaming. BIOS Legacy, CSM e NTFS aguardam implementação. Verificar que casos incompatíveis são recusados.
4. Repetir com rede e sem rede. Inspecionar seleção de edição e disco, OOBE, logs Panther, primeiro login, permissões, diretório OEM, preferências, energia antes e depois, proteção de Appx, pacotes e relatório. Conferir que indisponibilidade ou bloqueio não gera sucesso falso.
5. Repetir com ISO adulterada, mídia ocupada, WIM corrompido, troca do dispositivo antes da confirmação, falta de espaço e cancelamento. Usar apenas artefatos descartáveis. Registrar achados, capturas sanitizadas e revisão testada. Não publicar em caso de falha crítica.

## Verificação física posterior pelo proprietário

- Usar apenas equipamento de laboratório e pendrive descartável autorizado, com backup verificado. Desconectar discos que contenham dados.
- Validar modelo, série, número, capacidade, proteção de discos essenciais, remoção antes de iniciar, nova confirmação e transferência.
- Ejetar, reconectar, conferir os arquivos e hashes em outra leitura. Testar o menu de boot UEFI mantendo as proteções. Não prosseguir com instalação em máquina de produção.
- Registrar versão de firmware, estado de Secure Boot, modelo do USB, porta, resultado e eventuais falhas, sem divulgar identificadores pessoais.

## Segunda rodada experimental

- `FunctionalDeploymentTests` altera cada um dos 45 itens de personalização separadamente e compara o resultado após serialização JSON e validação XML. Testa modos, combinações inválidas, layouts, identificadores IME e seleção de runtime.
- `wpf-large-wim.ps1` cria cinco arquivos de 832 MiB distintos por conteúdo, captura um WIM de dados sem compressão e registra hashes em diretório privado do ensaio. O teste usa o método SplitWim do produto e valida cabeçalhos, sequência e limite FAT32. A leitura de retorno usa DISM em pasta nova, sem aplicar Windows a uma unidade.
- `wpf-queue-test.ps1` executa duas vezes uma cópia controlada da fila com conectividade simulada como indisponível e instalador bloqueado. Não comprova instalação online, retomada após reboot ou comportamento de OOBE.
- O ensaio VHDX cobre GPT e MBR em imagens novas. Não cobre reutilização de discos com dados. Consulte [limites do processo filho](DISK_SAFETY.md).
