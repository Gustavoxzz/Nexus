# Changelog

## 1.4.0 — Em desenvolvimento, sem release

- O [script de compilação privada](docs/PREVIEW_140.md) identifica o instalador como 1.4.0-preview e confere a cópia local do proprietário com SHA-256.

- Boot Creator compara o SHA-256 fornecido antes de analisar uma ISO Windows x64. A extração continua restrita ao ensaio instalado com imagem conhecida e VHDX descartável. Progresso por blocos e cancelamento durante extração.
- Schneegans ganhou o modo completo de cores e a opção de remoção Game Assist para a revisão específica do catálogo.
- [Compilação privada](docs/PREVIEW_140.md) do instalador experimental com fontes fixadas e hashes por compilação. O motor nativo fica separado.

- Integração interna de Rufus por processo separado com hashes fixados, inspeção e cópia DD de IMG para arquivo novo. A gravação física permanece bloqueada.
- Sessão Schneegans com layout GPT, MBR ou automático para disco vazio no QEMU e duas remoções por versão, sem alterar a autorização de perfis salvos.
- Windows Deployment passou a usar as 13 edições visíveis do catálogo original, com opções de firmware, chave de instalação, ativação e primeiro acesso administrativo controlado. Chaves e senhas exigem cuidados mesmo após a limpeza da VM. O fuso pode ser definido com idioma interativo. O editor preserva comandos ordenados ao incluir campos complementares permitidos.
- A sessão avançada incorpora scripts do Schneegans para ferramentas de VM, ajustes de WPBT, nomes 8.3, remoção do OneDrive e política AppLocker em auditoria. O Nexus não inclui os instaladores dos convidados.
- O laboratório separa o leitor WPF dos ensaios com arquivos descartáveis. A ponte nativa usa WriteMBR, WriteDrive e ExtractISO do Rufus. O ensaio de firmware verifica o conteúdo do XML no volume de boot. Produção, gravação física e instalação automatizada continuam sem liberação.

- A enumeração de imagens no laboratório Rufus identifica conflitos com respostas vazias, duplicadas, ilegíveis ou acima do limite. O ensaio de licenciamento compara uma base USB alternativa com a original em uma recompilação separada. O teste do Schneegans passou a conferir os recursos e o XML de exemplo também no ambiente isolado de compilação.

- A sessão de implantação permite gerar WinPE para VM com particionamento manual, escolher a imagem por índice, nome ou edição, configurar paginação, Compact OS e pausa. A limpeza opcional de cópias de respostas usa o modificador original no primeiro login administrativo com contas interativas. O XML complementar rejeita novas tentativas de substituir campos protegidos.
- O laboratório de mídia usa o Rufus para extrair a ISO sintética em volumes descartáveis e dividir um WIM maior que 4 GiB. A releitura verifica os conteúdos e a preservação do XML.
- A auditoria diferencia os hashes de fontes, pacotes, recursos comprimidos e arquivos instalados. Inclui termos PCI, inventário dos ícones e verificação do Inno Setup portátil. O pacote de fontes permanece interno.

- [Integração dos motores](docs/INTEGRATION_140.md). Projeto MIT original do Schneegans fixado como submódulo, geração e serialização offline, opções de OOBE, personalização, cores, teclado, políticas locais e 29 remoções opcionais durante a instalação. O usuário precisa confirmar ações sensíveis.
- Laboratório isolado do Rufus com execução sem janela, hashes, inspeção de imagem, regras de boot e verificação de respostas preexistentes. Compilação separada do UEFI:NTFS. Sem distribuição desses componentes. A trava de gravação física substitui o fluxo experimental de cópia descrito nos registros anteriores.

- Rodada funcional com modificadores de visual, teclados e IME, país, fila por pacote, VC++ x86 opcional e progresso por etapa. Validação de SWM e FAT32 em laboratório. [Resultados](docs/FUNCTIONAL_140.md).

- [Windows Deployment](docs/DEPLOYMENT.md) com dois perfis editáveis, migração de projetos, recursos MIT de regionalização e esquema, validação de imagem e configuração de primeiro login opcional.
- [Boot Creator](docs/BOOT_CREATOR.md) na oitava etapa e no menu. Plano vinculado a ISO, XML e destino, confirmação única, cópia UEFI x64 para FAT32 vazio e releitura de arquivos. Sem formatação de USB.
- [Testes](docs/TEST_MATRIX.md) de política, VHDX de dados, ISO de laboratório, regressões e instalador. Boot, Windows SIM e implantação completa continuam pendentes.

## 1.3.0 — Foundation & Quality Update

- Atualizador público, remoção opcional da credencial anterior, confirmação de integridade e reabertura pelo Inno Setup.
- Game Boost separado, preferências de jogo, DNS IPv4 restrito, confirmação de energia por GUID, nova tentativa de RAM e reanálise de temporários.
- FPS por cadeia de apresentação e shader DXR incorporado pelo Windows SDK.
- Remoção da calculadora de gargalo, previsões de FPS e cliente de estimativas. Créditos e sensores preservados.
- [Resultados e limitações](docs/AUDIT_1.3.0.md) · [Instalação](docs/INSTALLATION.md)

## 1.2.4 — Updater Hotfix

Em **Windows → Atualizações → Configurar autenticação**, valide e salve a credencial no cofre do perfil Windows. O Nexus exibe as versões, a data, as notas, o tamanho, a conexão, o acesso e o progresso. [Guia de atualização e diagnóstico](https://github.com/Gustavoxzz/Nexus/blob/main/docs/UPDATER.md).

A página anterior dependia da criação manual de uma credencial e bloqueava também a consulta em modo administrador. A 1.2.4 separa consulta e instalação, invalida dados após falha e abre a última release estável no navegador padrão. A conta no navegador precisa de acesso próprio ao repositório privado.

O arquivo conferido permanece bloqueado para escrita até o início da instalação. O Nexus aguarda o encerramento da janela e libera seu mutex antes de chamar o Inno Setup. A instalação exige confirmação em sessão comum sem cargas ou operações ativas.

Se a consulta da 1.2.3 falhar, baixe o instalador desta release uma vez, mantenha a pasta anterior e configure o acesso na 1.2.4.

[Notas](docs/RELEASE_1.2.4.md)

## 1.2.3 — PC Boost Update

- Nexus Boost integrado à página de otimização. Métricas, seleção de janelas e redução explícita do working set.
- Análise, cancelamento e limpeza com validação por handle. Confirmações separadas para a Lixeira e o cache de entrega.
- Energia, sessão de jogos, teclado, suspensão seletiva, histórico por usuário e recuperação de falhas parciais.
- [Matriz de compatibilidade e validações pendentes](docs/BOOST.md). O problema conhecido do benchmark RTX/DXR continua para 1.3.0.

## 1.2.2 — Full Control Refinement

A 1.2.2 separa a coleta e a supervisão térmica da interface, registra eventos em **%LOCALAPPDATA%\Nexus\Logs** e diferencia falhas do WinGet de restrições por elevação. Veja [diagnóstico sem carga](https://github.com/Gustavoxzz/Nexus/blob/main/docs/SENSORES.md).

A 1.2.1 dependia de uma continuação do ThreadPool e do Dispatcher para publicar as leituras. A confirmação do supervisor ocorria depois das atualizações visuais. Corrigimos essa dependência compartilhada pelo stress e pelos benchmarks. A validade permanece em quatro segundos. A reprodução controlada cobre atraso da interface, perda e recuperação de leitura. O motivo exato do incidente físico no i5-10400T permanece inconclusivo. CPU Package continua informativo para a UHD 630.

O Software Center mantém 96 aplicativos em 12 categorias, com filtros temáticos, consulta individual, diagnóstico do alias por perfil e 21 vetores licenciados disponíveis offline. Veja [origens e limitações por aplicativo](https://github.com/Gustavoxzz/Nexus/blob/main/docs/LOGOS.md). WinGet requer sessão comum. Não houve instalação de terceiros ou validação do cliente WinGet no computador do proprietário.

Escopo reduzido às correções prioritárias. As expansões do Windows Full Control, as imagens restantes e a retomada parcial de downloads ficam pendentes. Veja o [roadmap](https://github.com/Gustavoxzz/Nexus/blob/main/docs/ROADMAP.md).

No runner, 6 ícones locais e 17 vetores adicionais identificaram 23 aplicativos, com 73 monogramas. A cobertura local varia por instalação. O CI confirmou os logos de Steam e Battle.net na interface.

[Notas](docs/RELEASE_1.2.2.md)

## 1.2.1 — Hardware & Software Center Update

A **pré-verificação** mostra as exigências da seleção e permite copiar o diagnóstico sem iniciar carga. CPU e RAM usam a proteção da CPU. O teste gráfico exige leitura própria associada ao adaptador selecionado. O teste combinado verifica ambas.

Na 1.2.0, a ausência de sensor gráfico já não bloqueava CPU isolada. Corrigimos a possibilidade de o renderizador usar outro adaptador e a validação de um limite de CPU em testes exclusivamente gráficos. A origem do bloqueio específico do i5-10400T ainda depende do diagnóstico em repouso. Para combinações reconhecidas de Comet Lake e vídeo integrado, CPU Package é apenas contexto térmico. Não há homologação física nem liberação de carga gráfica com base nessa referência.

O **Software Center** abre em cards por categoria e preserva a opção de lista. São 96 aplicativos em 12 categorias. A apresentação usa ícones locais quando disponíveis ou iniciais. Nenhuma marca de terceiros foi empacotada. Use **Verificar** nos itens detectados para consultar atualizações pelo WinGet. Resultados externos ao catálogo continuam restritos à consulta.

No runner, a inspeção dos 96 itens encontrou 6 ícones locais e 90 monogramas. Os testes de navegação verificaram a troca de visualização, a persistência, a seleção de dois cards e a abertura do diagnóstico sem carga. WinGet indisponível no runner. Ações de terceiros e cargas físicas não foram executadas.

[Notas](docs/RELEASE_1.2.1.md)

## 1.2.0 — Windows Full Control Update

O **Software Center** reúne 96 aplicativos em 12 categorias, favoritos, listas JSON e pesquisa na fonte WinGet. A fila de desinstalação é limitada a 47 IDs após verificação local. Resultados online fora do catálogo ficam disponíveis para consulta.

**Debloat** oferece seis perfis, seleção de até 20 alvos por operação e 21 identidades AppX candidatas. A elegibilidade depende do Windows, do usuário e das dependências. Não há remoção direta do Edge, WebView2, Store ou Gaming Services. A reinstalação não garante a recuperação dos dados.

**Recuperação** agrupa diário DPAPI, reversão de preferências compatíveis, consulta e solicitação de pontos de restauração e revisão de aplicativos que voltaram. A análise de temporários é somente leitura. O [guia](https://github.com/Gustavoxzz/Nexus/blob/main/docs/WINDOWS_ENHANCEMENT.md) explica o que é interno, delegado ao Windows ou adiado.

A proteção térmica e o [diagnóstico de sensores](https://github.com/Gustavoxzz/Nexus/blob/main/docs/SENSORES.md) da 1.1.3 foram mantidos. O teste no i5-10400T ainda está pendente. Não houve remoção real de terceiros nem validação de desempenho em jogos no CI.

[Notas](docs/RELEASE_1.2.0.md)

## 1.1.3 — Sensor Compatibility Fix

Em **Sensores → Diagnóstico CPU**, consulte o serviço PawnIO, a versão e o caminho registrado, o acesso ao dispositivo e as leituras. Copie o relatório sem iniciar uma carga.

A detecção considera o serviço no DriverStore. A margem até TjMax e agregados antigos não autorizam cargas. Temperatura ausente, inválida, vencida ou no limite mantém o bloqueio. [Guia de diagnóstico](https://github.com/Gustavoxzz/Nexus/blob/main/docs/SENSORES.md).

A validação física no i5-10400T com PawnIO 2.2.0 permanece pendente. A causa específica da falha nessa máquina ainda não foi confirmada.

[Notas](docs/RELEASE_1.1.3.md)

## 1.1.2 — Sobre o Nexus

- Crédito a Gustavo Stelzer na janela Sobre e verificação do texto no aplicativo instalado.

## 1.1.1 — Quick Actions Update

- Cinco atalhos no dashboard, sem alterações automáticas.
- Teste de navegação pelos atalhos internos e atualização com o EXE oficial 1.1.0. [Notas](docs/RELEASE_1.1.1.md).

## 1.1.0 — Windows Enhancement Update

- Instalador Inno Setup, atalhos, verificação de permissões, atualizador privado opcional e desinstalador.
- Área Windows, inventário de pacotes, proteção por lista fechada, simulação, catálogo, atalhos de configurações, registro DPAPI e restauração limitada do Explorador.
- Correções de sessão e identificação de processos, leituras de relatórios, uso de recursos e reinstalação. Removida a purga de RAM que podia interferir em programas não selecionados.
- [Notas, limitações e evidências](docs/RELEASE_1.1.0.md).

## 1.0.0 — Windows x64

[Notas da distribuição](docs/RELEASE_1.0.0.md). Identidade visual, painel, pesquisa, favoritos, CSV, proteção térmica e prévia do cache.

## 0.3.0-alpha.1 — testes privados no Windows x64

### Estabilização da base WPF

- Seletores do dashboard se ajustam à largura disponível. Consumo de CPU ausente e limites de GPU desconhecidos deixam de mostrar valores sem evidência.
- Publicação em pasta self-contained pelo Actions, verificação do runtime e das licenças, extração e validação do executável antes do envio do ZIP.
- Leituras de sensores inválidas ou ausentes deixam de aparecer como atuais. Resumo de discos preserva incerteza. Benchmark DXR recusa resultados sem quadros válidos.
- Monitoramento térmico mantido durante benchmarks, exclusão mútua das cargas e solicitação de cancelamento no fechamento.
- Gravação atômica das configurações, proteção de arquivos corrompidos, backups prévios e retenção dos itens que falharam na restauração.
- Confirmações para operações sensíveis, validação do SDK Corsair no carregamento, ferramentas do Windows por caminho explícito e exportação de relatórios em arquivos novos.
- Sem redistribuição de DXC nativo, utilitários nativos de depuração do TraceEvent, SDK iCUE ou drivers. Escopo e limites em [PROJECT_STATUS.md](docs/PROJECT_STATUS.md).

### Importação anterior

- Base WPF do ResetExplode v0.17 importada, com as correções do ZIP e identidade Nexus.
- Diretório de configurações próprio, elevação opcional, confirmação para ações sensíveis e mitigação de sobrescritas.
- Drivers seriais de terceiros não são distribuídos enquanto licença e autenticidade não forem verificadas.

## 0.2.0-alpha.1

- Migração inicial dos coletores WMI e do catálogo GPU da base ResetExplode, com correções para incerteza e atribuição preservada.
- Nova paleta, menu por categorias, tabela de sensores com filtros e dashboard com gráfico de CPU/GPU e intervalos selecionáveis.
- Adaptação da leitura de saúde de discos, com associação conservadora e estado desconhecido quando faltam evidências.

## 0.1.0-alpha.1

- Prioridade Windows x64, com outras plataformas no roadmap.
- Adaptação do monitor LibreHardwareMonitor do ResetExplode para leituras de sensores; não instala drivers.
- Inventário WMI parcial, CPU/RAM, interface Avalonia, temas, perfis informativos e alertas.
- Exportação filtrada JSON/HTML, histórico SQLite, backup e migração com cópia prévia.
- Pipeline de build self-contained, aplicativo portátil, instalador por usuário e arquivos de integridade.

Na Alpha 0.1, a cobertura de sensores e inventário varia por hardware; benchmarks, stress e mudanças de sistema não estão implementados. Consulte docs/STATUS.md para o estado e limitações.
