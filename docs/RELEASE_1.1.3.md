# Nexus 1.1.3 — Sensor Compatibility Fix

Criado e desenvolvido por Gustavo Stelzer

Em **Sensores → Diagnóstico CPU**, consulte o serviço PawnIO, a versão e o caminho registrado, o acesso ao dispositivo e as leituras. Copie o relatório sem iniciar uma carga.

A detecção considera o serviço no DriverStore. A margem até TjMax e agregados antigos não autorizam cargas. Temperatura ausente, inválida, vencida ou no limite mantém o bloqueio. [Guia de diagnóstico](https://github.com/Gustavoxzz/Nexus/blob/main/docs/SENSORES.md).

A validação física no i5-10400T com PawnIO 2.2.0 permanece pendente. A causa específica da falha nessa máquina ainda não foi confirmada.

Feche o Nexus e execute `Nexus-Setup-1.1.3-x64.exe` no destino anterior ou use **Windows → Atualizações** com acesso ao repositório privado. Runtime .NET 10 incluído. Instalador sem assinatura digital. Mantenha as proteções do Windows ativas.

SHA-256 do EXE

`5bf49e7c907ff2960f505fa8af9fd3dab4afd8093f616f0a45d381fcf6f81cd8`

[CI Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/51365297591) · 142 testes aprovados. Instalação limpa, atualização do EXE oficial 1.1.2, atalhos, reabertura e desinstalação verificados no runner. A atualização online pela interface com credencial pessoal continua pendente.

[Instalação](https://github.com/Gustavoxzz/Nexus/blob/main/docs/INSTALLATION.md) · [Avisos legais](https://github.com/Gustavoxzz/Nexus/blob/main/docs/THIRD_PARTY_NOTICES.md)
