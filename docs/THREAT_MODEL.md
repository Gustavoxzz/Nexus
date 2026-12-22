# Modelo de ameaças inicial

O aplicativo não contém downloads, IPC, broker, drivers, execução de comandos do usuário ou testes de carga. Sua superfície atual inclui leitura WMI/procfs/sysfs, SQLite local, backup e exportação para arquivo selecionado, dependências gerenciadas e nativas.

- **Privacidade:** apenas agregados de CPU/RAM e preferências são persistidos. O relatório restringe o SO à família e usa contagens agregadas de volumes, sem hostname, nomes de volume ou caminhos explícitos. A combinação de dados e horários pode identificar indiretamente a máquina; revise antes de compartilhar.
- **Persistência:** nova pasta Unix recebe permissões do usuário; no Windows a pasta herda ACLs. O backup recusa sobrescrever arquivos existentes e usa a API de backup SQLite, mas erros podem deixar arquivo parcial. ACLs existentes, links, hard links, substituições concorrentes, migrações e recuperação de corrupção ainda precisam de análise e testes adicionais.
- **Alertas:** limites são escolhidos pelo usuário e são apenas informativos. Leituras com falha, inválidas ou obsoletas não limpam um alerta ativo na sessão; o estado reinicia quando o aplicativo fecha. Não são um controlador de proteção térmica nem um mecanismo de parada de carga.
- **Conteúdo ativo:** HTML codifica dados; testes cobrem entrada com marcação. O relatório é preparado antes de truncar stream selecionado quando possível. Um seletor de arquivos pode abrir/truncar por sua própria implementação; teste nativo ainda pendente.
- **Dependências:** versões e hashes NuGet estão em lockfiles e o CI consulta vulnerabilidades. Revisão de licenças e avisos de nativos, SBOM e assinatura legítima seguem pendentes; não declarar release segura com base somente na ausência de alertas.
- **Futuro:** qualquer operação privilegiada requer identidade de sessão, autorização por ação, validação estrita, falha segura e recovery; sem execução arbitrária, listener de rede ou elevação permanente.
