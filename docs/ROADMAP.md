# Nexus · Roadmap

## 1.0.0 — Foundation

**Publicado**, conforme registro de entrega do proprietário. Windows x64, WPF, dashboard, monitoramento, favoritos, busca e exportação CSV. O relatório de entrega informa 100 testes aprovados e 21 páginas verificadas no runner.

## 1.1.0 — Windows Enhancement Update

**Planejado — implementação ainda não iniciada.**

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

## Histórico de prioridades anteriores

# Prioridades do Nexus

## Etapa atual · Alpha privada Windows x64

A base WPF v0.17 está importada. Preserve o trabalho de adaptação. Acompanhe os resultados em [PROJECT_STATUS.md](PROJECT_STATUS.md).

1. Exigir compilação Release, testes WPF, publicação self-contained, checagem de licenças e dependências, ZIP com integridade confirmada, abertura e navegação no Windows. Bloquear a distribuição se qualquer etapa falhar.
2. Validar a Alpha em PCs físicos, primeiro sem elevação. Registrar equipamento, versão do Windows, drivers, permissões, fontes de comparação, ações e resultados. Remover dados pessoais antes de compartilhar.
3. Tratar falhas de inicialização, medições incorretas, persistência, cancelamento e recuperação como prioritárias. Testar alterações administrativas e recuperação somente em laboratório descartável apropriado, mediante autorização.
4. Reavaliar riscos térmicos, sensores ausentes ou obsoletos, múltiplas GPUs, drivers e dependências nativas antes de liberar cargas. Resolver licenças do DXC e SDKs separadamente. Repetir todo o CI após ajustes.

## Limites

Aprovação do CI habilita validação manual da Alpha. A decisão de estabilidade e qualquer release dependem do proprietário e dos resultados físicos. Fase 2, expansão funcional, Windows x86 e Linux x64 ficam adiados. A implementação Avalonia foi arquivada.

