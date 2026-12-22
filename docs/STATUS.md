# Estado do projeto

## Não lançado — Fases 0 e 1 incompletas

Protótipo de código: shell Avalonia, dados básicos de SO/CPU/memória, diagnóstico parcial, seleção de perfil não persistida e exportação de lista permitida. No commit 576e385, CI passou: 7 testes em Windows e 7 em Ubuntu e publicação de build self-contained nos três RIDs; isso não produz instaladores. Smoke manual de win-x64 abriu sem solicitação de elevação, exibiu CPU/memória e executou o diagnóstico parcial; o diálogo de exportação abriu, mas a gravação não foi verificada. Linux e win-x86 não tiveram execução visual validada. A exportação não tem garantia de anonimato absoluto.

Faltam: auditoria completa da referência, inventário de GPU/placa-mãe/discos, temperaturas e demais sensores, séries, histórico, configurações persistentes, i18n, modo demo, navegação, temas, matriz de capacidades completa, testes de interface, revisão de dependências e licenças, empacotamento, verificação e release dos três alvos. Nenhuma release instalável deve ser declarada até cumprir os gates.
