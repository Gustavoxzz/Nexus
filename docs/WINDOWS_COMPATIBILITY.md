# Compatibilidade do Windows · 28/12/2026

[Suporte do Windows](https://learn.microsoft.com/windows/release-health/supported-versions-windows-client) · [ADK e WinPE](https://learn.microsoft.com/windows-hardware/get-started/adk-install) · [Automatização do Setup](https://learn.microsoft.com/windows-hardware/manufacture/desktop/automate-windows-setup) · [Windows SIM](https://learn.microsoft.com/windows-hardware/customize/desktop/wsim/validate-an-answer-file)

| Windows | Build | Ciclo regular na consulta | ADK de referência |
|---|---:|---|---|
| 11 26H2 | 26300 | Em suporte | 10.1.26100.9457 |
| 11 26H1 | 28000 | Em suporte | 10.1.28000.3481 |
| 11 25H2 | 26200 | Em suporte | 10.1.26100.9457 |
| 11 24H2 | 26100 | Enterprise e Education | 10.1.26100.9457 |
| 11 LTSC 2024 | 26100 | Ciclo LTSC por edição | 10.1.26100.9457 |
| 11 23H2 | 22631 | Encerrado | Confirmar ferramenta para a mídia antiga |
| 10 22H2 | 19045 | Encerrado, verificar ESU | Confirmar ferramenta para a mídia antiga |
| 10 Enterprise LTSC 2021 | 19044 | Até 12/01/2027 | 10.1.26100.9457 |

Aplique os patches oficiais do ADK. Os nomes LTSC exigem EditionId compatível. Outras edições, inclusive IoT, exigem verificação separada. DeploymentMatrix.cs contém dados locais por opção. O reconhecimento da família não certifica revisões, edições, OOBE, WinPE ou aplicação efetiva de preferências. Não existe uma lista de revisões homologadas.

## Por operação

| Operação | Requisito e bloqueio | O que ainda conferir |
|---|---|---|
| Instalação | Imagem única por nome ou índice, amd64, build e família reconhecidas. Seleção manual sem metadados continua possível no editor. | Catálogo do Windows SIM por SKU e idioma. |
| Regionalização | UILanguage da instalação presente no índice escolhido. Até três layouts, LCID e fuso dos catálogos. | Idioma de WinPE e pacotes de idioma, layouts IME. |
| Barra | Alinhamento e Finalizar tarefa exigem imagem reconhecida com build 22631 ou superior. | Revisão cumulativa, Shell e políticas podem ignorar valores HKCU. |
| Demais ajustes da sessão | Conta apta a usar FirstLogonCommands. A fila depende do contexto, PowerShell permitido e estado da rede. | Perfis adicionais, ordem em relação a outros comandos, S mode. |
| Apps e Debloat | App Installer confiável, internet, IDs do catálogo. Appx removível somente no perfil atual. | LTSC pode não oferecer Store ou WinGet. Preservar itens protegidos. |
| GPU e energia | Conferência de fornecedor PCI e plano existente. | Sistemas híbridos, VMs, notebooks e Modern Standby. |
| USB | UEFI x64, FAT32 de dados único e vazio. WIM grande exige DISM. | BIOS/CSM, NTFS e UEFI:NTFS indisponíveis. Secure Boot depende da mídia e do firmware. |

Uma imagem pode informar uma build-base anterior à habilitação da versão. Não inferir compatibilidade pelo nome da ISO. O ciclo de suporte deve ser reconferido antes de cada entrega. [Plano de ensaios](TEST_MATRIX.md).
