# Prioridades do Nexus

## Etapa atual · Alpha privada Windows x64

A base WPF v0.17 está importada. Preserve o trabalho de adaptação. Acompanhe os resultados em [PROJECT_STATUS.md](PROJECT_STATUS.md).

1. Exigir compilação Release, testes WPF, publicação self-contained, checagem de licenças e dependências, ZIP com integridade confirmada, abertura e navegação no Windows. Bloquear a distribuição se qualquer etapa falhar.
2. Validar a Alpha em PCs físicos, primeiro sem elevação. Registrar equipamento, versão do Windows, drivers, permissões, fontes de comparação, ações e resultados. Remover dados pessoais antes de compartilhar.
3. Tratar falhas de inicialização, medições incorretas, persistência, cancelamento e recuperação como prioritárias. Testar alterações administrativas e recuperação somente em laboratório descartável apropriado, mediante autorização.
4. Reavaliar riscos térmicos, sensores ausentes ou obsoletos, múltiplas GPUs, drivers e dependências nativas antes de liberar cargas. Resolver licenças do DXC e SDKs separadamente. Repetir todo o CI após ajustes.

## Limites

Aprovação do CI habilita validação manual da Alpha. A decisão de estabilidade e qualquer release dependem do proprietário e dos resultados físicos. Fase 2, expansão funcional, Windows x86 e Linux x64 ficam adiados. A implementação Avalonia foi arquivada.
