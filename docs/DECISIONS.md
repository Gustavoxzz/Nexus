> **Histórico anterior à estabilização WPF.** Para a implementação e os critérios de entrega atuais consulte [PROJECT_STATUS.md](PROJECT_STATUS.md) e [ROADMAP.md](ROADMAP.md).

# Decisões

- .NET 10 LTS para os RIDs visados; verificar suporte de cada SO no momento do release.
- Avalonia para shell comum Windows/Linux; testes headless passaram em processo Windows x86, mas falta validar SO 32 bits e ambientes gráficos reais.
- Sem elevação para o shell; broker ainda não implementado.
- Sem licença própria definida até decisão do proprietário; repositório privado.
- CI remoto compila e testa pois o host não dispõe de SDK; não instalar ferramentas no host sem autorização.

- Lockfiles fixam as dependências dos três RIDs; CI usa restauração bloqueada. A inspeção de vulnerabilidades é informativa e não substitui auditoria manual.
- Windows x64 usa LibreHardwareMonitor 0.9.6 sem solicitar elevação global e sem instalar PawnIO; acesso de baixo nível depende de permissões, driver e hardware existentes. Algumas leituras podem ficar indisponíveis; validar fisicamente em versões futuras. O pacote inclui módulos PawnIO separados do driver e seus avisos LGPL.

- Entregas Alpha Windows x64 não dependem dos builds x86/Linux; testes CI, verificações dos executáveis e instalação em runner são exigidos antes da publicação.
