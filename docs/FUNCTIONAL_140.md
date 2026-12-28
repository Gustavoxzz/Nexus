# Nexus 1.4.0 · segunda compilação experimental

Criado e desenvolvido por Gustavo Stelzer. A branch de trabalho é `feat/windows-deployment-140`. A versão estável permanece 1.3.0. Este instalador de laboratório não possui assinatura digital. Não o use em produção. O repositório era público na retomada e a visibilidade foi preservada.

[CI Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/52369975493) · [EXE](https://github.com/Gustavoxzz/Nexus/actions/runs/52369975493/artifacts/18081571806) · [SHA-256](https://github.com/Gustavoxzz/Nexus/actions/runs/52369975493/artifacts/18079549627) · [Capturas](images/functional) · [Revisão 597e518](https://github.com/Gustavoxzz/Nexus/commit/597e51884d9849d0865d4273b27b875ac0f1d6ae)

Windows x64, WPF, .NET 10 self-contained e Inno Setup com diretório padrão C:\Nexus. O nome do instalador é o mesmo da [primeira compilação](DEV_1.4.0.md). Diferencie os arquivos pela execução e pelo SHA-256. O GitHub pode exigir login. Baixe a soma e compare com `Get-FileHash .\Nexus-Setup-1.4.0-x64.exe -Algorithm SHA256`. Use uma VM de laboratório e não ignore bloqueios de segurança.

**327 testes aprovados, zero falhas e zero ignorados.** 277 WPF, um online, 45 do núcleo e quatro da interface legada. Instalação limpa, atualização, atalhos, preservação de configurações e marcador de histórico, reabertura, desinstalação e capturas a 96 DPI passaram no runner Windows.

EXE de 60.724.312 bytes. Expiração prevista em 11/01/2027 UTC. SHA-256 conferido com o arquivo de soma, a saída do CI e o digest do artefato.

`b6c2bc417e65730ce7093c243ec9c1f3e7726e2d00d7da96f8ca5b7307738766`

WIM de dados de 4.362.087.026 bytes. Segmentos de 3.489.670.064 e 872.418.028 bytes. DISM reconstruiu os cinco arquivos com correspondência de todos os hashes SHA-256.

## Windows Deployment

| Geração no escopo indicado | Antes | Agora |
|---|---:|---:|
| Integrais | 3 | 54 |
| Parciais | 36 | 38 |
| Pendentes | 397 | 344 |
| Exclusões e adiamentos de segurança | 34 | 34 |
| Cobertura integral | 0,64% | 11,49% |
| Integrais entre 436 elegíveis | 0,69% | 12,39% |

A mudança resulta de 42 campos de efeitos, ícones e pastas e nove de localidade, teclados e país, incluindo cinco que antes eram parciais. Teclas de aderência somam sete campos parciais. O denominador continua 470. A classificação mede geração com dependências, persistência e ensaios representativos. Não equivale à homologação de efeito em instalação. A meta de 25% continua aberta. [Inventário](UNATTEND_PARITY.md) · [Uso e Windows SIM](DEPLOYMENT.md).

Reutilização seletiva do código MIT em Optimizations.cs e Locales.cs, mais catálogos originais. Comandos gerados pelo Nexus com limites fixos. A integração completa do pipeline original segue pendente. O modo de edição de XML permanece vinculado ao projeto. Contas, Wi-Fi com credenciais, chaves legítimas, scripts livres e regras avançadas de instalação exigem tratamento adicional. [Licenciamento e decisões reservadas ao proprietário](THIRD_PARTY_NOTICES.md).

## Boot Creator

| Recurso | Evidência e limite |
|---|---|
| Descoberta e proteção | Storage, identidade composta, recusa de discos protegidos, consentimento único. Simulações de troca e cancelamento. Nenhuma gravação física executada. |
| Worker | Filho restrito ao laboratório com dois pipes, desafio, mutex e criação exclusiva de VHDX novo. Rejeição de nonce incorreto, duplicação e cancelamento. Não há worker UAC de produção. |
| Partição e formatação | GPT e MBR, FAT32, escrita e releitura em dois VHDX novos. Reparticionamento e recriação de mídias ocupadas não habilitados. |
| UEFI e resposta | Produto copia para FAT32 existente vazio, com opção de XML e fila. XML relido no VHDX GPT. Sem ensaio completo de mídia inicializável. |
| WIM | WIM de dados criado e dividido por DISM. Retorno dos dados em diretório de ensaio. Sem Windows Setup. |
| Outros | Sem NTFS, UEFI:NTFS ou BIOS Legacy. Secure Boot não homologado. Nenhuma instalação em VM ou mídia física. |

A estimativa de tempo usa bytes e duração da fase mensurável. [Proteções e restrições](DISK_SAFETY.md) · [Critérios de laboratório](TEST_MATRIX.md).

## Nexus Gaming

- GPU conferida por fornecedor PCI no destino. Nenhum método silencioso com pacote, versão, modelo e publicador validados para NVIDIA App, AMD Adrenalin ou Intel Graphics Software. Instalação manual pelo fabricante. Não foram adicionados drivers.
- Seleção por aplicativo, lojas ou catálogo. Mantidos os IDs já cadastrados. Sem instalação de jogos ou inclusão de identificadores especulativos. Visual C++ x86 opcional, x64, DirectX e .NET pelo WinGet. Sem validação de instalação de cada pacote.
- Estados em JSON por hash do script, verificação por ID e limites de tempo. Rede ausente simulada duas vezes. Retomada por reexecução manual e nova consulta. Não há retomada automática após reinício.
- Game Boost restrito às preferências disponíveis. Debloat limitado ao usuário atual. Energia apenas para planos já existentes. Esses efeitos aguardam instalação de laboratório.
- O atualizador real consultou e baixou a release pública com verificação. O ensaio de atualização usou o EXE experimental local sobre a versão 1.3.0. Não há atualização online para o experimental. A instalação automática de Nexus pela fila permanece bloqueada sem identidade de editor validada.

## Histórico e retomada

Checkpoint `checkpoint/pre-functional-140` em 9d8108c. Preferências a5de237, WIM 4adfa74, fila 9ee4777, idiomas acb53be, laboratório 2e78fff, tempo e fila offline 1e40b7b, correção de aspas em chaves com espaços ba1565a, inventário 597e518. [Primeiro CI desta rodada](https://github.com/Gustavoxzz/Nexus/actions/runs/52368881422) com 325 testes aprovados.

Próxima prioridade em ambiente isolado com mídia oficial autorizada, catálogo Windows SIM e snapshot limpo. Conferir XML por edição, boot UEFI, Secure Boot, Setup e aplicação da fila. Nenhuma publicação até homologação e autorização.
