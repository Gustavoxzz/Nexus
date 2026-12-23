# Segurança do Nexus para Windows x64

Informe falhas ao proprietário deste repositório em canal privado. Inclua a revisão e passos mínimos, sem chaves de API, números de série ou relatórios pessoais. A documentação do projeto de origem descreve outro produto.

O manifesto usa `asInvoker`. A elevação opcional vale para o processo inteiro. Prefira executar sem privilégios administrativos. Abra apenas uma cópia íntegra em diretório novo, sem misturar DLLs de outras versões. Não contorne bloqueios de assinatura, do Defender ou do SmartScreen.

As ferramentas podem gravar no Registro, alterar energia, encerrar aplicativos, editar configurações de jogos, executar WinGet e administrar drivers. Algumas ações têm efeito permanente. A restauração pode ser parcial. A proteção térmica depende do processo e da resposta do hardware. A primeira validação deve permanecer nas telas de leitura. Consulte [riscos e pendências](docs/PROJECT_STATUS.md).

O diretório de configurações, backups, relatórios e a captura do CI podem conter identificadores. Não publique esses arquivos. Consultas a fabricantes, serviços de FPS e testes de rede podem enviar dados para terceiros.

## Windows Enhancement

O instalador requer elevação e isola binários de dados graváveis. O aplicativo usa o usuário atual. As novas mudanças da central e o WinGet exigem sessão comum. Evite remover aplicativos sem cópia dos dados. Não importe comandos nem edite o diário de operações. DPAPI restringe a leitura ao usuário e não protege contra software malicioso na mesma sessão.

O token refinado opcional pertence ao Gerenciador de Credenciais do Windows. Nunca o compartilhe ou inclua no repositório. Use o mínimo de acesso e revogue-o em caso de suspeita. A fonte autenticada e a verificação de integridade são complementares. O projeto não possui certificado de assinatura de código.

Consulte o [guia de instalação](docs/INSTALLATION.md), a [central de operações](docs/WINDOWS_ENHANCEMENT.md) e os [limites da auditoria](docs/AUDIT_1.1.0.md).
