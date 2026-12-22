# Modelo de ameaças inicial

Protótipo coleta somente dados locais; não há downloads, IPC, broker, drivers ou execução de comandos do usuário. A exportação usa modelo explícito de campos, e HTML recebe escape; mesmo dados agregados podem identificar indiretamente o dispositivo. Ainda são necessários revisão de caminhos/links, ACLs, retenção, dependências e testes de segurança antes de expandir. Futuras operações privilegiadas exigem identidade de sessão, autorização por ação, validação estrita e falha segura; nunca comandos arbitrários ou listener de rede.
