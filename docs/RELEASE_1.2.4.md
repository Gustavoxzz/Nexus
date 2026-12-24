# Nexus 1.2.4 — Updater Hotfix

Criado e desenvolvido por Gustavo Stelzer

Em **Windows → Atualizações → Configurar autenticação**, valide e salve a credencial no cofre do perfil Windows. O Nexus exibe as versões, a data, as notas, o tamanho, a conexão, o acesso e o progresso. [Guia de atualização e diagnóstico](https://github.com/Gustavoxzz/Nexus/blob/main/docs/UPDATER.md).

A página anterior dependia da criação manual de uma credencial e bloqueava também a consulta em modo administrador. A 1.2.4 separa consulta e instalação, invalida dados após falha e abre a última release estável no navegador padrão. A conta no navegador precisa de acesso próprio ao repositório privado.

O arquivo conferido permanece bloqueado para escrita até o início da instalação. O Nexus aguarda o encerramento da janela e libera seu mutex antes de chamar o Inno Setup. A instalação exige confirmação em sessão comum sem cargas ou operações ativas.

Se a consulta da 1.2.3 falhar, baixe o instalador desta release uma vez, mantenha a pasta anterior e configure o acesso na 1.2.4.

Feche o Nexus e execute `Nexus-Setup-1.2.4-x64.exe` no destino anterior ou use **Windows → Atualizações** com acesso ao repositório privado. Runtime .NET 10 incluído. Instalador sem assinatura digital. Mantenha as proteções do Windows ativas.

SHA-256 do EXE

`3b6c018bfae18ede3038837150ebd2914a20b9f3e15c98395abbccf70269f28f`

[CI Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/51606320663) · 239 testes aprovados. Instalação limpa, atualização do EXE oficial 1.2.3, atalhos, reabertura e desinstalação verificados no runner. A atualização online pela interface com credencial pessoal continua pendente.

[Instalação](https://github.com/Gustavoxzz/Nexus/blob/main/docs/INSTALLATION.md) · [Avisos legais](https://github.com/Gustavoxzz/Nexus/blob/main/docs/THIRD_PARTY_NOTICES.md)
