# Nexus · Roadmap

## 1.0.0 — Foundation

**Publicado**, conforme registro de entrega do proprietário. Windows x64, WPF, dashboard, monitoramento, favoritos, busca e exportação CSV. O relatório de entrega informa 100 testes aprovados e 21 páginas verificadas no runner.

## 1.1.0 — Windows Enhancement Update

**Publicado com escopo limitado.** Veja [notas](RELEASE_1.1.0.md) e [auditoria](AUDIT_1.1.0.md). A tabela registra a prioridade original de cada módulo.

| Prioridade | Módulo | Escopo |
| --- | --- | --- |
| P0 | Estabilidade | Auditoria de bugs, regressões e gerenciamento de processos |
| P0 | Segurança | Operações permitidas, compatibilidade, confirmação e logs |
| P1 | Debloat | Inventário, seleção, remoção e reinstalação quando suportada |
| P1 | Backup e simulação | Dry run, histórico e reversão quando viável |
| P2 | Software Center | Gerenciamento de aplicativos via WinGet |
| P2 | Privacy | Configurações de privacidade suportadas |
| P2 | Optimize e Gaming | Preferências de desempenho e jogos |
| P3 | Customization | Personalização do Windows |

Referência funcional: [Winhance](https://github.com/memstechtips/Winhance). Implementação independente, respeitando a licença PolyForm Shield e demais direitos aplicáveis. Não incorporar código incompatível com a licença.

## Critérios de entrega

- Preservar as funcionalidades e arquitetura WPF existentes.
- Priorizar Windows x64; Windows x86 e Linux permanecem adiados.
- Executar CI, testes de regressão, análise de dependências e verificação do pacote.
- Não executar alterações administrativas, automação de interface ou benchmarks no computador anfitrião durante o desenvolvimento.
- Validar operações sensíveis em ambientes descartáveis apropriados.
- Publicar apenas funcionalidades efetivamente validadas, com limitações documentadas.
- Manter o repositório privado e preservar releases e branches de segurança.

## Pendências da versão 1.0.0

Validação física da nova interface, operações avançadas, gerenciamento de processos e assinatura digital. Consulte [PROJECT_STATUS.md](PROJECT_STATUS.md) para evidências históricas.

## Próximas entregas

1. Validar mais configurações físicas, perfis de hardware, DPI, permissões e recuperação após falha. Validar o ciclo de atualização online com uma versão posterior.
2. Ampliar a central para as ferramentas legadas e testar políticas corporativas. Avaliar mais pacotes somente com dados de dependências e recuperação. Provisionados, capacidades, Win32 e recursos opcionais continuam protegidos no Debloat.
3. Avaliar backup e reversão em lote, importação segura, pontos de restauração, catálogo ampliado, personalização adicional e assinatura de código. Não há integração de ISO, WIM ou implantação na 1.1.0.
