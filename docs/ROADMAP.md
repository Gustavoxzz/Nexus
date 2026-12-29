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

## Entregas e prioridades

- **1.1.1 e 1.1.2** · ações rápidas e crédito de autoria.
- **1.1.3 — Sensor Compatibility Fix** · identificação do PawnIO, separação da margem térmica, proteção das cargas e diagnóstico copiável. A homologação física é uma pendência.
- **1.2.0 — Windows Full Control Update** · [escopo efetivamente entregue](WINDOWS_ENHANCEMENT.md). O [relatório de auditoria](AUDIT_1.2.0.md) distingue operações testadas, delegadas e pendentes.

- **1.2.1 — Hardware & Software Center Update** · diagnóstico sem carga, seleção de adaptador, proteção por componente e catálogo em cards com ícones locais. Validar as leituras no i5-10400T e em sistemas híbridos com autorização.

- **1.2.2 — Full Control Refinement** · coleta térmica, registros, diagnóstico do WinGet, imagens e temas do Software Center.

## Pendências da próxima atualização

Validar o i5-10400T em repouso, a transição para carga apenas em laboratório autorizado, WinGet real em Windows cliente e o atualizador privado. Investigar contadores gráficos por engine e a cobertura dos demais logos com permissão documentada. Antes de uma retomada parcial do instalador, validar identidade do objeto, integridade do prefixo e respostas Range. Manter download integral com conferência SHA-256 até lá.

O escopo P2 foi adiado. Inclui expansão do catálogo e das desinstalações, execução externa validada, progresso avançado da fila, redesign do Debloat, componentes do Windows, armazenamento com exclusão, reversão ampliada, opções de privacidade, otimização e personalização, personalização de atalhos e recuperação. Nenhuma dessas pendências habilita remoções forçadas.

Antes de ampliar o escopo, validar os fluxos de recuperação em Windows cliente, políticas, WinGet e atualização pública. Avaliar instalação a partir de novos IDs descobertos online, remoção suportada de outros componentes, perfis adicionais, backup de configurações mais amplo e revisão segura de caches com contabilização de espaço. Não forçar remoção da Store nem contornar componentes essenciais.

## 1.3.0 — Foundation & Quality Update

[Resultados e pendências de hardware](AUDIT_1.3.0.md). A revisão de qualidade precede o redesenho. Revalidar medições e reversão antes de ampliar as opções.

## 1.4.0 e próximo marco do Boot Creator

[Prioridade atual](INTEGRATION_140.md) · concluir as duas matrizes, validar em SIM e VM isolada, auditar a distribuição GPL e homologar o canal de gravação antes de qualquer liberação em mídia real. Manter os planos posteriores em espera.

O desenvolvimento conjunto permanece na 1.4.0 até a decisão de versionamento do proprietário. O [inventário de paridade](UNATTEND_PARITY.md) orienta a expansão. Priorizar validação do XML, compatibilidade por edição, fila pós-instalação e laboratório de boot. Para a etapa proposta 1.5.0, só considerar worker e particionamento com projeto de segurança e testes isolados aprovados. [Critérios e retomada](PROJECT_STATUS.md). Sem publicação intermediária obrigatória.

## 2.0 — Planejamento, sem implementação nesta etapa

Identidade visual própria, dashboard, menu lateral e navegação novos. Integrar overlay aos benchmarks gráficos, desenvolver Hardware Advisor, avaliar recomendações fundamentadas de overclock e undervolt e revisar a experiência geral. Os temas anteriores de histórico de sensores, perfis, manutenção e implantação seguem sem data.
