# Nexus 1.4.0 · relatório de desenvolvimento de 28/12/2026

**Instalador experimental, sem assinatura digital.** A revisão não é uma release. O Latest permanece v1.3.0. Nenhuma combinação de boot foi homologada. Não usar em produção ou em mídia contendo dados.

[Instalador EXE](https://github.com/Gustavoxzz/Nexus/actions/runs/52365830846/artifacts/18079542415) · [Arquivo SHA-256](https://github.com/Gustavoxzz/Nexus/actions/runs/52365830846/artifacts/18078643835) · [Capturas do CI](https://github.com/Gustavoxzz/Nexus/actions/runs/52365830846/artifacts/18081065474) · [GitHub Actions](https://github.com/Gustavoxzz/Nexus/actions/runs/52365830846) · [Código testado](https://github.com/Gustavoxzz/Nexus/commit/a94013c2bc9180b80fe68452d126c412c6b38967)

`Nexus-Setup-1.4.0-x64.exe` · 60.713.421 bytes · SHA-256 `1edd0e7582a53047f2fc565b1b41b66c1620b2e86895232d4421c117e43ca943`

O GitHub pode exigir login. Artefatos do instalador expiram em 2027-01-11 UTC. Baixe o EXE e a soma. Confira em PowerShell com `Get-FileHash .\Nexus-Setup-1.4.0-x64.exe -Algorithm SHA256`. Em caso de divergência, não execute. Teste em máquina virtual descartável, sem ignorar bloqueios de segurança. O Inno Setup inclui .NET 10 x64, usa C:\Nexus como padrão e oferece atalhos no Menu Iniciar e na área de trabalho.

## O que mudou

- P0 · ponto inicial 2435b73, assistente de sete etapas e seis modelos. Auditorias do Schneegans, Rufus e UEFI:NTFS. [Decisões técnicas](BOOT_CREATOR_ARCHITECTURE.md) e [licenças](THIRD_PARTY_NOTICES.md).
- P1 e P2 · baac24c, 7abd778, 02e5ce4. [Dois perfis e fila](DEPLOYMENT.md), catálogo e XSD MIT incorporados. [Inventário funcional](UNATTEND_PARITY.md) com 3 campos integrais na geração entre 470, 36 parciais, 397 pendentes e 34 excluídos. Não cobre todas as opções do gerador de referência.
- P3 e P4 · 92c020c e 843943e. [Motor independente e assistente](BOOT_CREATOR.md) com criação por cópia verificada em FAT32 existente. Duas entradas para o mesmo componente. [Segurança e limites](DISK_SAFETY.md). Sem código ou binários do Rufus.
- P5 · 142a240, a5de706, 45d3b1a e 036be4f. A primeira verificação do VHDX parou ao tratar o barramento textual como número. O teste passou a exigir File Backed Virtual. A revisão também invalida prévias antigas, confere a identidade do volume por bloco e permite seleção de GPU nos dois perfis.
- P6 · [Matriz de ensaios](TEST_MATRIX.md) e [compatibilidade](WINDOWS_COMPATIBILITY.md). A aprovação no CI cobre compilação, testes, empacotamento e instalador. Não certifica desempenho físico ou implantação.

## Evidência do CI Windows

278 testes aprovados (228 WPF, um online, 45 do núcleo e quatro da interface legada), sem falhas ou ignorados. O ensaio de atualização no runner usa a release estável anterior com hash conhecido e o instalador recém-compilado. A consulta e o download online usam a versão pública existente. Não houve publicação da 1.4.0 ou atualização online para ela.

Foram verificados abertura, hashes dos arquivos instalados, ACL, atalhos, desinstalação, atualização, reabertura, configurações e marcador de histórico. O CI criou um VHDX descartável GPT/FAT32 com XML de teste e uma ISO UDF sintética com WIM de dados. A ISO sem EFI foi rejeitada. As simulações de troca de identidade, remoção e falta de espaço não são ensaios físicos. Não houve instalação do Windows, benchmark ou modificação do ambiente do proprietário.

## Capturas reais · runner Windows, 96 DPI

[Perfis](images/nexus-wpf-deploy0.png) · [Imagem](images/nexus-wpf-deploy1.png) · [Instalação](images/nexus-wpf-deploy2.png) · [Aplicativos](images/nexus-wpf-deploy3.png) · [Editor XML](images/nexus-wpf-deploy4.png) · [Validação](images/nexus-wpf-deploy5.png) · [Exportação](images/nexus-wpf-deploy6.png) · [Boot Creator](images/nexus-wpf-deploy7.png) · [Menu independente](images/nexus-wpf-deploy-boot.png) · [Tema claro](images/nexus-wpf-deploy-light.png) · [Compacta](images/nexus-wpf-deploy-compact.png)

![Perfis](images/nexus-wpf-deploy0.png)

![Boot Creator](images/nexus-wpf-deploy7.png)
