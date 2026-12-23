# Nexus 1.2.2 — Full Control Refinement

Criado e desenvolvido por Gustavo Stelzer

A 1.2.2 separa a coleta e a supervisão térmica da interface, registra eventos em **%LOCALAPPDATA%\Nexus\Logs** e diferencia falhas do WinGet de restrições por elevação. Veja [diagnóstico sem carga](https://github.com/Gustavoxzz/Nexus/blob/main/docs/SENSORES.md).

A 1.2.1 dependia de uma continuação do ThreadPool e do Dispatcher para publicar as leituras. A confirmação do supervisor ocorria depois das atualizações visuais. Corrigimos essa dependência compartilhada pelo stress e pelos benchmarks. A validade permanece em quatro segundos. A reprodução controlada cobre atraso da interface, perda e recuperação de leitura. O motivo exato do incidente físico no i5-10400T permanece inconclusivo. CPU Package continua informativo para a UHD 630.

O Software Center mantém 96 aplicativos em 12 categorias, com filtros temáticos, consulta individual, diagnóstico do alias por perfil e 21 vetores licenciados disponíveis offline. Veja [origens e limitações por aplicativo](https://github.com/Gustavoxzz/Nexus/blob/main/docs/LOGOS.md). WinGet requer sessão comum. Não houve instalação de terceiros ou validação do cliente WinGet no computador do proprietário.

Escopo reduzido às correções prioritárias. As expansões do Windows Full Control, as imagens restantes e a retomada parcial de downloads ficam pendentes. Veja o [roadmap](https://github.com/Gustavoxzz/Nexus/blob/main/docs/ROADMAP.md).

No runner, 6 ícones locais e 17 vetores adicionais identificaram 23 aplicativos, com 73 monogramas. A cobertura local varia por instalação. O CI confirmou os logos de Steam e Battle.net na interface.

Feche o Nexus e execute `Nexus-Setup-1.2.2-x64.exe` no destino anterior ou use **Windows → Atualizações** com acesso ao repositório privado. Runtime .NET 10 incluído. Instalador sem assinatura digital. Mantenha as proteções do Windows ativas.

SHA-256 do EXE

`941619ed94370858901bf62ffa9b9fafcefec522167abc126835953291d709ca`

[CI Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/51466436847) · 208 testes aprovados. Instalação limpa, atualização do EXE oficial 1.2.1, atalhos, reabertura e desinstalação verificados no runner. A atualização online pela interface com credencial pessoal continua pendente.

[Instalação](https://github.com/Gustavoxzz/Nexus/blob/main/docs/INSTALLATION.md) · [Avisos legais](https://github.com/Gustavoxzz/Nexus/blob/main/docs/THIRD_PARTY_NOTICES.md)
