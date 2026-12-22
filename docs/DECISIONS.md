# Decisões

- .NET 10 LTS para os RIDs visados; verificar suporte de cada SO no momento do release.
- Avalonia para shell comum Windows/Linux; testes headless passaram em processo Windows x86, mas falta validar SO 32 bits e ambientes gráficos reais.
- Sem elevação para o shell; broker ainda não implementado.
- Sem licença própria definida até decisão do proprietário; repositório privado.
- CI remoto compila e testa pois o host não dispõe de SDK; não instalar ferramentas no host sem autorização.

- Lockfiles fixam as dependências dos três RIDs; CI usa restauração bloqueada. A inspeção de vulnerabilidades é informativa e não substitui auditoria manual.
- Não usar LibreHardwareMonitor no shell por padrão enquanto não se resolver o acesso a sensores de baixo nível sem instalação de driver ou elevação global.
