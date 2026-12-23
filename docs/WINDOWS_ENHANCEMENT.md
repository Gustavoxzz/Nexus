# Gerenciamento do Windows na 1.2.2

Abra **Windows** no menu. As oito abas mantêm a mesma navegação. Ações rápidas do dashboard apenas abrem a ferramenta correspondente. Use o Nexus como usuário comum para trabalhar no catálogo e alterar preferências. Em equipamentos gerenciados, respeite as restrições de TI.

## Software Center

A apresentação padrão usa cards. **Lista** alterna para a grade compacta mantendo a pesquisa, a seleção visível e os filtros. A preferência de apresentação é salva no perfil. Os campos de filtro abrangem categoria, estado, favoritos e seleção. Revise os itens após trocar um filtro, pois apenas os visíveis participam da fila. A estrela altera o favorito e **Selecionar** marca o aplicativo para operações em lote. A ação individual substitui a seleção pelo item escolhido. A revisão da fila e a confirmação continuam obrigatórias.

**Verificar** consulta o WinGet nos aplicativos detectados. **Com atualização** inclui somente resultados positivos dessa verificação. Atualizar o catálogo local limpa a informação transitória. Sem WinGet ou com privilégios incompatíveis, a ação do card fica indisponível. **Consultar** mostra os dados dos resultados externos.

Na 1.2.1 a sessão elevada fazia todos os cards conhecidos exibirem a mesma indisponibilidade que um alias ausente. Agora o motivo aparece separado. Se o serviço de sensores exigir elevação, feche o Nexus após o diagnóstico e reabra como usuário comum para o WinGet. Em **Catálogo → Diagnóstico WinGet e logs**, escolha **Diagnosticar WinGet** para consultar a versão, nomes das fontes HTTP e buscas exatas de Steam, Chrome e Discord, sem instalação. Confira o alias do perfil e os códigos de saída. **Detalhes** solicita uma consulta individual e permite tentar novamente. A disponibilidade da fonte difere da detecção local por nome. Pode haver resultados inconclusivos em tabelas truncadas.

Um ícone local válido tem preferência. Na ausência dele, há 21 vetores incluídos no EXE e monogramas nos demais casos. Veja [origens por ID](LOGOS.md). Para renovar uma cópia, selecione um item e escolha **Catálogo → Atualizar logo da seleção via HTTPS**. O arquivo validado dura 30 dias em %LOCALAPPDATA%\Nexus\Icons. Há no máximo um arquivo definitivo por vetor de até 64 KiB, duas operações simultâneas e imagens congeladas em memória. Falhas ou expiração conservam a versão embutida. Mudanças de desenho exigem nova revisão do hash.

1. Consulte o catálogo local. São 96 identificadores verificados no índice da [fonte WinGet](https://cdn.winget.microsoft.com/cache/source.msix) em 23/12/2026, divididos em 12 categorias. Os cards são agrupados por categoria. Nome e prefixo no registro local indicam uma possível instalação. Uma instalação portátil pode não aparecer. Versão e editor ficam sem valor quando não há identificação única.
2. Busque por nome, ID, categoria, descrição, editor disponível ou estado. Clique no título da coluna para ordenar. Use Ctrl ou Shift para selecionar. Em **Catálogo**, alterne favoritos ou filtre por eles. A tela antiga Instalar apps conserva os sete essenciais para evitar que Selecionar todos inclua acesso remoto.
3. Para consulta dinâmica, digite um nome, editor ou ID e selecione **Catálogo → Pesquisar texto no WinGet**. A fonte winget decide a correspondência. Até 50 resultados. A coluna Disponível é preenchida para linhas com ID e versão legíveis. O formato textual varia entre versões, idiomas e larguras. Linhas truncadas podem faltar. Volte com **Catálogo local**. Resultados sem ID revisado são somente consulta.
4. Selecione itens no mesmo estado e revise a fila antes de confirmar. A instalação e a atualização usam o ID exato e a fonte winget, em modo silencioso quando disponível. Revise termos comerciais, riscos de software remoto, possíveis dependências e elevação. A confirmação inclui os termos do pacote e da fonte. O Nexus não inicia testes ou benchmarks após instalar.
5. Em **Catálogo → Revisar desinstalação via WinGet**, 47 IDs admitem revisão. O WinGet precisa identificar o ID instalado antes de executar e confirmar a ausência depois. As demais remoções são encaminhadas ao Windows. Não há execução de linhas de desinstalação copiadas do Registro.

O catálogo não cobre todo o pedido original. Entre os itens sem ID independente selecionado estão Riot Client, Xbox App, 3DMark, DaVinci Resolve, WhatsApp, MusicBee e RustDesk. Um ID presente na fonte não garante funcionamento, licenciamento, arquitetura ou disponibilidade futura. Clientes sem WinGet, sem termos aceitos ou sujeitos a política podem não conseguir consultar a fonte.

## Debloat

**Atualizar inventário** consulta AppX/MSIX da conta, registros Win32 e MSI. Recursos opcionais, capacidades e provisionados dependem de DISM e de permissão administrativa. Esses escopos são somente leitura. A lista pode ser parcial. A ausência de uma dependência declarada não garante que o usuário não precise do aplicativo.

Selecione um perfil, confira as dependências e use **Simular** antes de **Revisar remoção**. A lista é filtrada pela elegibilidade atual. Conservador seleciona baixo risco. Equilibrado inclui moderado. Gamer sugere itens sem relação direta com jogos. Minimalista amplia a seleção. Full Control inclui também alto risco com confirmação. O perfil personalizado usa a seleção manual salva em **Listas e perfis**. Nenhum perfil aplica alterações sozinho.

São 21 identidades candidatas, dependendo de disponibilidade, versão, escopo e proteção. Incluem Notícias, Clima, Solitaire, Hub de Comentários, Mapas, To Do, Microsoft 365 Hub, Outlook para Windows, Vincular ao Celular, Gravador de Som, Câmera, Calculadora, Bloco de Notas, Paint, Fotos, Filmes e TV, Media Player, Xbox, Notas Autoadesivas, Copilot e MSTeams. Algumas distribuições usam outra identidade ou assinatura. O Nexus não remove essas variantes.

A remoção verifica novamente o alvo pelo nome completo, o publicador, a assinatura Store, o estado, as dependências reversas e os indicadores de proteção. Confere a ausência na conta ao final. Frameworks, recursos, pacotes protegidos, outros usuários e itens desconhecidos ficam bloqueados. Não há remoção de serviços essenciais, drivers ou dados de outros perfis.

| Componente | Comportamento |
| --- | --- |
| Edge | Examina registro do desinstalador, NoRemove e indícios de outro navegador. O Windows determina se a região, a build e a política permitem Desinstalar em Aplicativos instalados. O Nexus não executa remoção direta. |
| WebView2 | Runtime compartilhado protegido e distinto do navegador. |
| Microsoft Store | A remoção da loja [não é suportada pela Microsoft](https://learn.microsoft.com/troubleshoot/windows-client/shell-experience/cannot-remove-uninstall-or-reinstall-microsoft-store-app). Afeta atualizações, Xbox e reinstalação. |
| Gaming Services, Widgets, Game Bar, outros componentes não elegíveis | Sem remoção interna validada. Não há alteração forçada de permissões. |

## Fila, perfis e recuperação

A fila aceita até 20 alvos distintos por confirmação. Para lotes maiores, filtre e divida a seleção. O status mostra o item atual. Cancelar impede os itens seguintes e permite que uma alteração já iniciada termine. Confira falhas parciais no histórico. Os arquivos de perfis e listas são JSON de até 64 KiB. A importação exige correspondência exata no inventário visível e apenas seleciona itens.

A aba **Recuperação** mostra o diário em %APPDATA%\Nexus\Wpf\Operations. Cada operação da fila grava o estado anterior protegido por DPAPI antes de agir. Uma falha nessa gravação interrompe a fila. Uma falha posterior pode deixar uma pendência. Preserve a conta, o perfil e os arquivos. Confira o estado atual antes de repetir. Para ajustes reversíveis, selecione os últimos registros compatíveis e clique em Restaurar. Um estado inesperado bloqueia a gravação. Os mecanismos próprios das ferramentas anteriores continuam separados.

- **Pontos de restauração** consulta o WMI. Confira a proteção por volume na ferramenta oficial. Criar um ponto exige administração autorizada, confirmação individual e suporte do Windows. O Nexus não habilita a proteção, não altera sua frequência e só informa êxito se encontrar o novo ponto. A restauração do sistema é feita pelo Windows.
- **Aplicativos** preserva metadados. A Store permite tentar reinstalação manual quando há mapeamento. Remoções WinGet concluídas e ainda permitidas admitem nova instalação em lote. A consulta de aplicativos reaparecidos compara o inventário AppX com remoções concluídas. Não determina a causa nem repete a remoção.
- **Exportar JSON** grava o histórico filtrado em arquivo novo e legível. Revise antes de compartilhar. Não recupera dados pessoais, credenciais, mensagens, licenças ou progresso de jogos.

## Preferências, armazenamento e jogos

- **Privacidade** consulta o ID de publicidade e experiências personalizadas. Permite solicitar a desativação quando o valor local existe e passa pelas verificações de política. Localização, permissões, diagnósticos, atividade e aplicativos em segundo plano continuam em páginas oficiais.
- **Personalização** consulta e permite exibir extensões, arquivos ocultos e alinhar a barra à esquerda em versões compatíveis. O Nexus exige o tipo e o estado esperados e preserva o valor anterior. Os efeitos podem depender de outra sessão. Temas do sistema, notificações e recomendações continuam no Windows.
- **Otimização → Analisar temporários e discos** mostra volumes fixos, espaço ocupado por até 2.000 arquivos .tmp com mais de sete dias na raiz temporária e os 20 maiores encontrados. Não percorre subpastas nem remove arquivos. A limpeza e a medição de espaço recuperado ficam com o Windows.
- **Jogos** mantém os recursos anteriores, energia, configurações gráficas e modo de jogo. HAGS depende do suporte em Configurações. Nenhum ajuste automático de processos, anticheat ou arquivos de jogos.

[Instalação e atualizador](INSTALLATION.md) · [Sensores](SENSORES.md) · [Segurança](../SECURITY.md)
