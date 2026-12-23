# Nexus 1.1.0 — Windows Enhancement Update

[Instalador Windows x64](https://github.com/Gustavoxzz/Nexus/releases/download/v1.1.0/Nexus-Setup-1.1.0-x64.exe) · [SHA-256](https://github.com/Gustavoxzz/Nexus/releases/download/v1.1.0/Nexus-Setup-1.1.0-x64.exe.sha256)

## Instalação e atualização

1. Compare o resultado de `Get-FileHash .\Nexus-Setup-1.1.0-x64.exe -Algorithm SHA256` com `8b251c0e4d6ac05d706f5a538ea188c93b85689e319102f598f528c50fd646b3`.
2. Feche o Nexus. Se usa a versão portátil 1.0.0, mantenha os arquivos antigos em outra pasta e preserve o perfil do usuário. O instalador requer elevação. Use C:\Nexus ou a pasta Nexus de Arquivos de Programas.
3. Abra o atalho Nexus como usuário comum. O .NET 10 está incluído. Sem assinatura digital. Mantenha as proteções do Windows ativas.

## Novidades

- Área Windows com inventário sob demanda, filtros, perfis de seleção, simulação e confirmação. A remoção AppX fica limitada a Notícias, Clima e Solitaire elegíveis da conta atual. Componentes essenciais, dependências detectadas e pacotes desconhecidos são protegidos.
- Catálogo WinGet com seleção, consulta de atualizações e processamento em lote. Atalhos para privacidade, desempenho, jogos e personalização. Backup e recuperação da exibição de extensões quando compatível.
- Histórico de operações da central protegido por DPAPI e exportação JSON. A remoção de apps preserva metadados. A Store não garante reinstalação nem recuperação dos dados.
- Atualizações privadas opcionais com credencial no Windows, canal estável, validação do ativo e confirmações separadas. A opção manual permanece disponível.
- Seleção explícita de processos com validação de sessão e identidade. Remoção da purga global de memória. Relatórios usam cópias independentes das leituras.

## Evidência e limites

[CI Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/51302156947) · revisão `04d211e`. 133 testes aprovados, sem falhas ou testes ignorados. Verificados instalação, permissões, atalhos, navegação, atualização com binários 1.0 em instalação de ensaio, reabertura e desinstalação. As mutações AppX e chamadas de atualização foram testadas em isolamento. O ciclo online para uma versão futura e a validação física continuam pendentes.

O suporte depende do Windows, hardware, permissões e políticas. O DXR continua indisponível sem DXC nativo. Não há instalação automática de drivers. A desinstalação preserva o perfil e não reverte alterações anteriores do Windows.

[Instalação](https://github.com/Gustavoxzz/Nexus/blob/main/docs/INSTALLATION.md) · [Guia de recursos](https://github.com/Gustavoxzz/Nexus/blob/main/docs/WINDOWS_ENHANCEMENT.md) · [Auditoria](https://github.com/Gustavoxzz/Nexus/blob/main/docs/AUDIT_1.1.0.md) · [Créditos e avisos legais](https://github.com/Gustavoxzz/Nexus/blob/main/docs/THIRD_PARTY_NOTICES.md). Consulte também a pasta licenses instalada.
