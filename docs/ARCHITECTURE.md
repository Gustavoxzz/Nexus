# Arquitetura inicial

Core define snapshot tipado, achados e relatório de campos permitidos; Platform coleta memória/CPU por APIs nativas Windows ou procfs Linux; App Avalonia apresenta os dados. A UI roda sem elevação e a coleta acontece em background. Uma única coleta por vez evita sobreposição. Leituras ausentes não viram zero. Nenhum broker, worker, persistência, sensor de baixo nível ou módulo mutável foi implementado.

A seleção de perfil ainda não persiste nem aplica alterações. O relatório omite identificadores explícitos, mas SO e hardware ainda podem identificar indiretamente um equipamento. Anonimização não é garantia absoluta.
