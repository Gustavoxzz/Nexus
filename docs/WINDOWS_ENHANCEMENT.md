# Windows Enhancement · guia técnico da 1.1.0

Abra **Windows** no menu lateral ou use Ctrl+K. As 21 páginas anteriores continuam acessíveis. O inventário é sob demanda. Não há serviço residente, tarefa agendada, benchmark automático ou remoção no início.

## Debloat

1. Abra **Atualizar inventário**. A leitura usa o Windows PowerShell do sistema, sem perfil, e as chaves de desinstalação Win32. Uma fonte indisponível gera um aviso. Sem elevação, o Nexus consulta o usuário e as listas Win32 acessíveis. Recursos opcionais, capabilities e pacotes provisionados exigem acesso ao DISM e são somente leitura. O aplicativo não interpreta comandos de desinstalação do Registro.
2. Pesquise por nome, fabricante, origem, identificador, escopo, risco ou estado. Clique no cabeçalho para ordenar. Use Ctrl e Shift para selecionar. Os detalhes mostram versão, identificador, dependências declaradas e tamanho estimado quando informado. A ausência de uma dependência declarada não prova que nenhum fluxo do usuário precisa do aplicativo.
3. Os perfis substituem a seleção dentro do filtro. Conservador inclui apenas Notícias, Moderado acrescenta Clima e Avançado inclui Solitaire após uma confirmação adicional. A classificação considera o impacto da perda de preferências e progresso. Nenhum aplicativo é universalmente dispensável. Um programa pode continuar presente para outra conta ou ser provisionado novamente pelo Windows.
4. **Simular** não grava arquivos, não invoca desinstaladores e não faz mudanças. A revisão mostra os alvos e os riscos. Use **Revisar remoção** somente se tiver uma cópia dos dados e quiser remover o aplicativo do usuário. Um pacote protegido invalida todo o plano. Há no máximo 20 alvos distintos. A consulta é cancelável. Durante alterações, cancelar impede os próximos itens, sem encerrar o instalador em andamento.
5. O provedor exige identidade completa do catálogo, assinatura Store, publicador Microsoft, escopo de usuário, estado Ok e ausência de flags de proteção, framework, desenvolvimento, recurso ou dependência reversa detectada. Refaz a consulta antes da operação e confere a ausência depois. Não usa AllUsers, remoção de provisionados, comandos vindos da UI ou scripts baixados. A lista fechada protege inclusive Store, segurança, runtimes, autenticação, drivers e jogos essenciais.
6. Atualize a lista após executar ou interromper. O histórico oferece acesso manual à página oficial na Store quando mapeada. A loja decide sobre disponibilidade e compatibilidade. O backup inclui **metadados**, nunca o conteúdo do pacote, licenças de uso ou dados pessoais do aplicativo. Reinstalar pode não recuperar dados.

## Software Center e guias

- **Software Center** reutiliza o catálogo do Nexus. A detecção Win32 por nome pode ser imprecisa. A lista não representa todos os pacotes do WinGet. Verificar versões consulta os selecionados detectados. A remoção de terceiros é delegada ao painel Aplicativos instalados do Windows. Instalação e solicitação de atualização usam IDs exatos da fonte winget. A confirmação abrange termos e possíveis dependências. Não há desinstalação arbitrária de terceiros nem promessa de versão mais recente.
- **Privacy**, **Optimize**, **Gaming** e **Customization** oferecem links fixos para Configurações e ferramentas existentes. O Windows aplica políticas e controla disponibilidade. O Nexus não registra nem desfaz alterações feitas fora dele. Sem intervenção em processos de jogos, anticheat ou serviços.
- **Customization** permite revisar a exibição de extensões conhecidas quando há um DWORD HideFileExt igual a 1 e nenhuma política detectada do Explorador. O valor 0 exibe as extensões. Se a preferência já estiver ativa, o Nexus não tenta alterá-la. O Explorer pode refletir o efeito apenas em uma próxima sessão.

## Backup e histórico

A central valida o plano, exige usuário sem elevação, grava a imagem anterior protegida com DPAPI do usuário em %APPDATA%\Nexus\Wpf\Operations e só então executa. Um segundo arquivo registra o resultado. Falha no backup impede a ação. Falha após a gravação inicial pode deixar um registro pendente. Confira o estado real antes de repetir. Preserve os arquivos e o perfil do Windows.

A restauração do Explorador exige o backup mais recente, o valor esperado e ausência de conflito. Não há reprodução irrestrita do histórico, execução de JSON externo, restauração em lote nem ponto de restauração automático. A exportação JSON inclui os registros filtrados em texto legível. Revise antes de compartilhar. Operações anteriores à central preservam seus mecanismos específicos de backup e confirmação.

## Referências

- [Appx](https://learn.microsoft.com/powershell/module/appx/), [DISM](https://learn.microsoft.com/powershell/module/dism/), [WinGet](https://learn.microsoft.com/windows/package-manager/winget/), [Configurações do Windows](https://learn.microsoft.com/windows/apps/develop/launch/launch-settings-app).
- [Releases](https://docs.github.com/rest/releases/releases) e [ativos privados](https://docs.github.com/rest/releases/assets) do GitHub.
