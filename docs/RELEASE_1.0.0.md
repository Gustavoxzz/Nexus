# Nexus 1.0.0 para Windows x64

Nova identidade visual e ícone, painel com CPU, GPU, RAM e disco, busca de ferramentas por Ctrl+K, favoritos, histórico com mínimo, média e máximo e exportação CSV. A coleta de sensores roda fora da interface. Um supervisor independente solicita o cancelamento de cargas se a atualização térmica parar.

## Instalação

1. Baixe Nexus-Windows-x64.zip e Nexus-Windows-x64.sha256. Compare a soma com `Get-FileHash .\Nexus-Windows-x64.zip -Algorithm SHA256`.
2. Extraia tudo em uma pasta nova. Mantenha as bibliotecas e a pasta licenses. Abra Nexus.exe como usuário comum. O .NET 10 já está incluído.
3. Comece pelas leituras passivas. O executável não tem assinatura digital. Mantenha as proteções do Windows ativas.

## Evidência e limites

[CI Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/51194783441) com 51 testes WPF, 45 do núcleo e 4 da interface legada aprovados. Inicialização do ZIP, navegação pelas 21 páginas, filtros, favoritos e temas verificados em máquina virtual. A validação física da versão anterior não cobre as mudanças desta versão.

A disponibilidade de sensores varia. DXR indisponível sem o compilador nativo DXC. Drivers e SDK iCUE não incluídos. Cargas intensivas, alterações administrativas, restaurações e integração com hardware exigem validação específica. Evite a otimização de memória e fechamento de programas em máquinas com múltiplas sessões até a próxima revisão. Faça backup antes de operações sensíveis.

Base ResetExplode v0.17 © 2026 Gustavo (GustavoReset), MIT. Créditos, fontes e licenças no ZIP.

SHA-256 `943022c4c4474ea5292a67c6b3dbb93593de555f29ef6b5f3fe66f683d32e394`
