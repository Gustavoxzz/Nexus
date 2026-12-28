# Segurança do Nexus para Windows x64

Consulte a [política do Boot Creator](docs/DISK_SAFETY.md). Não use mídia de origem desconhecida ou destinos contendo dados. XML e fila de primeiro login podem executar alterações administrativas no destino. Proteja a mídia contra adulteração e mantenha o bloqueio da publicação até os [ensaios](docs/TEST_MATRIX.md).

Informe falhas ao proprietário deste repositório em canal privado. Inclua a revisão e passos mínimos, sem chaves de API, números de série ou relatórios pessoais. A documentação do projeto de origem descreve outro produto.

O manifesto usa `asInvoker`. A elevação opcional vale para o processo inteiro. Prefira executar sem privilégios administrativos. Abra apenas uma cópia íntegra em diretório novo, sem misturar DLLs de outras versões. Não contorne bloqueios de assinatura, do Defender ou do SmartScreen.

As ferramentas podem gravar no Registro, alterar energia, encerrar aplicativos, editar configurações de jogos, executar WinGet e administrar drivers. Algumas ações têm efeito permanente. A restauração pode ser parcial. A proteção térmica depende do processo e da resposta do hardware. A primeira validação deve permanecer nas telas de leitura. Consulte [riscos e pendências](docs/PROJECT_STATUS.md).

O diretório de configurações, backups, relatórios e a captura do CI podem conter identificadores. Não publique esses arquivos. Consultas a fabricantes, serviços de FPS e testes de rede podem enviar dados para terceiros.

## Windows Enhancement

O instalador requer elevação e isola binários de dados graváveis. O aplicativo usa o usuário atual. As novas mudanças da central e o WinGet exigem sessão comum. Evite remover aplicativos sem cópia dos dados. Não importe comandos nem edite o diário de operações. DPAPI restringe a leitura ao usuário e não protege contra software malicioso na mesma sessão.

A partir da 1.3.0 o atualizador público não usa token. [Remova credenciais antigas](docs/UPDATER.md) e revogue tokens em desuso. O projeto não possui certificado de assinatura de código.

Consulte o [guia de instalação](docs/INSTALLATION.md), a [central de operações](docs/WINDOWS_ENHANCEMENT.md) e os [limites da auditoria](docs/AUDIT_1.1.0.md).

## Operações na 1.2.0

O catálogo usa IDs revistos e argumentos separados. Aplicativos de acesso remoto podem expor sua sessão a terceiros. Instale apenas se reconhecer a origem e a finalidade. A pesquisa online, uma lista importada ou um perfil nunca constituem consentimento. A fila de desinstalação usa uma lista menor. O WinGet pode solicitar elevação conforme o pacote. Não aceite pedidos inesperados.

O histórico registra intenção e resultado. Um registro pendente não comprova sucesso. A restauração de preferências verifica o estado atual e o último registro. Metadados não recuperam dados apagados. A criação de pontos é uma operação isolada, exige elevação autorizada e não altera políticas. O Nexus não desativa o Defender, o SmartScreen ou o controle de conta. O hash detecta divergências com a cópia publicada. Não identifica o autor como faria uma assinatura digital válida.

## Diagnóstico e catálogo da 1.2.2

O registro de diagnóstico é texto local por usuário. O histórico de alterações protegido por DPAPI continua separado. Revise horários, nomes de fontes e caminhos mostrados nos relatórios antes de compartilhar. A limpeza na central de diagnóstico exige confirmação e afeta os logs atuais e rotacionados. Novos eventos podem voltar a criá-los.

O Nexus não executa o alias por usuário com privilégios elevados. O caminho de consulta permanece restrito a Microsoft/WindowsApps no LocalAppData do perfil. Um comando resolvido por PATH em outro contexto pode ter origem diferente. Respeite a política da organização. Nenhuma consulta deve aceitar termos, redefinir fontes ou instalar pacotes automaticamente.

A atualização de um ícone é opcional, individual e confirmada. Ela contata cdn.jsdelivr.net por HTTPS com endereço predefinido, sem cookies ou redirecionamentos. Os bytes precisam corresponder ao SHA-256 revisado. O aplicativo lê somente a geometria prevista. A carga inicial dispensa rede. O instalador sem assinatura deve ser conferido com a soma oficial, mantendo SmartScreen e Defender habilitados.
