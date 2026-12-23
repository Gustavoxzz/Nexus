# Nexus 1.2.0 — Windows Full Control Update

Criado e desenvolvido por Gustavo Stelzer

O **Software Center** reúne 96 aplicativos em 12 categorias, favoritos, listas JSON e pesquisa na fonte WinGet. A fila de desinstalação é limitada a 47 IDs após verificação local. Resultados online fora do catálogo ficam disponíveis para consulta.

**Debloat** oferece seis perfis, seleção de até 20 alvos por operação e 21 identidades AppX candidatas. A elegibilidade depende do Windows, do usuário e das dependências. Não há remoção direta do Edge, WebView2, Store ou Gaming Services. A reinstalação não garante a recuperação dos dados.

**Recuperação** agrupa diário DPAPI, reversão de preferências compatíveis, consulta e solicitação de pontos de restauração e revisão de aplicativos que voltaram. A análise de temporários é somente leitura. O [guia](https://github.com/Gustavoxzz/Nexus/blob/main/docs/WINDOWS_ENHANCEMENT.md) explica o que é interno, delegado ao Windows ou adiado.

A proteção térmica e o [diagnóstico de sensores](https://github.com/Gustavoxzz/Nexus/blob/main/docs/SENSORES.md) da 1.1.3 foram mantidos. O teste no i5-10400T ainda está pendente. Não houve remoção real de terceiros nem validação de desempenho em jogos no CI.

Feche o Nexus e execute `Nexus-Setup-1.2.0-x64.exe` no destino anterior ou use **Windows → Atualizações** com acesso ao repositório privado. Runtime .NET 10 incluído. Instalador sem assinatura digital. Mantenha as proteções do Windows ativas.

SHA-256 do EXE

`5515c5623089319ed460cb911cbc7cef905200feb13cec31c87fd7ec92c031a8`

[CI Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/51369109753) · 166 testes aprovados. Instalação limpa, atualização do EXE oficial 1.1.3, atalhos, reabertura e desinstalação verificados no runner. A atualização online pela interface com credencial pessoal continua pendente.

[Instalação](https://github.com/Gustavoxzz/Nexus/blob/main/docs/INSTALLATION.md) · [Avisos legais](https://github.com/Gustavoxzz/Nexus/blob/main/docs/THIRD_PARTY_NOTICES.md)
