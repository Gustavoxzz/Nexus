# Plano de validação

CI deve executar testes unitários no Windows e Linux e compilar os três RIDs. Ainda faltam testes de UI, exportação real, privacidade, arquitetura de binários e testes manuais em ambientes apropriados. Compilar não comprova funcionamento em hardware. Instalação/desinstalação e publicação dependem de pacotes reais.

## Evidência inicial

No commit 576e385, GitHub Actions run 51039864427: 7/7 testes em cada runner Windows e Ubuntu; builds self-contained para win-x64, win-x86 e linux-x64. A execução interativa do build win-x64 mostrou CPU e memória reais e diagnóstico; diálogo de exportação aberto, sem verificação de gravação. Nenhum instalador ou release validado. Uma correção posterior de rótulo do sistema exige novo CI.
