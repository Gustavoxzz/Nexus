# Windows Deployment · 1.4.0 em desenvolvimento

## Homologação pendente em VM descartável

1. Use mídia oficial Windows x64 com hash conferido, um arquivo de disco novo de 128 GiB com alocação dinâmica e uma VM QEMU sem pastas compartilhadas, hotplug, discos físicos ou credenciais reais. Comece sem rede. Registre build, SKU, hash da ISO e firmware.
2. Teste primeiro Setup padrão com particionamento manual. Carregue a resposta na raiz da mídia de respostas, sem outro XML em sources, raiz ou Panther. Verifique em separado a inicialização da mídia, a abertura do Setup, o processamento dos passes em Panther, a edição, pt-BR, ABNT2, OOBE e chegada à área de trabalho.
3. Em um disco novo para cada teste, compare o fluxo WinPE do Schneegans com UEFI/GPT e, para imagem compatível, BIOS/MBR. Esse fluxo usa DISM e BCDBoot. O resultado não comprova o caminho interativo do Setup. Confira o esquema, a partição de recuperação e o estado de WinRE.
4. O modo manual é padrão. O modo opcional requer duas confirmações e pausa antes de apagar o disco. Requer WMI, VBScript, fabricante QEMU, modelo QEMU HARDDISK, disco único 0 sem partições, IDE/SCSI fixo, capacidade compatível e letras disponíveis. A identificação virtual não prova isolamento. Nunca use passthrough. Interrompa se o destino mudar. Verifique recusa com dois discos virtuais, disco já particionado e firmware incompatível. Nenhum modo permite enviar essa configuração WinPE ao USB pelo Nexus.
5. Em outra VM descartável confira o seletor Family no Windows 11 e o reconhecimento facial conforme o catálogo do Windows 10/11. Verifique contas, teclado, aplicativos solicitados, scripts selecionados e limpeza dos segredos antes de testar com rede. Não publique XML com dados reais nem logs brutos do Panther. Registre só resultados anonimizados. Descarte a VM e as mídias após o teste.

Criado e desenvolvido por Gustavo Stelzer. A versão estável permanece 1.3.0. Não há instalação de Windows homologada. Reserve as exportações para laboratório.

## Sessão avançada de teste

O WinPE gerado usa o modificador Disk do Schneegans. Escolha uma imagem de cliente x64 conhecida, confirme a execução restrita à VM com `APLICAR NA VM` e revise o XML antes de exportar. O índice vem do DISM. O nome precisa ser seguro para CMD e a edição precisa corresponder à lista do motor. Escolher edição e nome ao mesmo tempo é inválido. O modo PE rejeita blocos suplementares de windowsPE e não adiciona um segundo ImageInstall. A checagem de integridade permanece ligada.

Na VM descartável, sem passagem de dispositivos físicos ou pastas do anfitrião, prepare manualmente as partições do disco virtual isolado quando o script solicitar. Confira S: para o sistema e W: para o Windows antes de continuar. O script usa DISM e BCDBoot e pode substituir dados nessas unidades. Pare em caso de dúvida sobre qualquer destino. Teste separadamente paginação automática e personalizada, Compact OS e pausa antes de reiniciar. Não use esse XML em um computador físico. A transferência do modo PE pelo Boot Creator está bloqueada.

### Edição, login e mídia de teste

Para o Setup padrão, escolha uma imagem e use o modo interativo, firmware, catálogo ou chave própria. O catálogo original oferece 13 edições. A chave genérica seleciona a edição sem ativar o produto. O Nexus não aceita o contrato do Windows pelo operador. Fuso e idioma podem ser definidos separadamente.

Chaves próprias e login automático exigem consentimento separado, senhas obscurecidas e a opção de limpeza. O login automático vem desligado. Ao ativá-lo, o motor solicita um acesso com o primeiro administrador local da lista e tenta zerar o contador no primeiro login. Use uma senha temporária de pelo menos 12 caracteres. Não há opção para a conta interna Administrator. O Windows pode repetir a entrada se o script falhar. Verifique a segunda inicialização e descarte a VM.

A limpeza no primeiro login administrativo tenta remover unattend.xml e unattend-original.xml do Panther e Wifi.xml de Setup/Scripts. Com contas automatizadas ela exige o primeiro acesso automático autorizado. A execução depende das políticas de scripts. **Os dados continuam recuperáveis na prévia, no XML e em cópias da mídia.** Chaves de produto ficam em texto claro. Não anexe XML, credenciais nem conteúdo privado aos relatórios. Use apenas dados descartáveis.

Selecione uma única ferramenta de VM. Os scripts originais procuram instaladores nas unidades do convidado e não autenticam a origem por conta própria. Use mídias oficiais verificadas, sem outras unidades ou pastas compartilhadas. O VirtualBox também importa certificados. O VirtIO pode carregar drivers. O conjunto de configuração pode copiar o volume inteiro. AppLocker aceita apenas coleções de auditoria em VM limpa e substitui a política local. As opções ficam desligadas por padrão. A desativação de nomes 8.3 em W: pode quebrar programas legados.

### Componentes

O editor usa o catálogo local, valida os passes e preserva a ordem dos comandos do gerador. Campos já definidos não podem ser sobrescritos. A mescla em componentes reservados aceita somente os campos e valores definidos em `DeploymentSession.CanExtend`. O catálogo x64, o XSD e a comparação com o projeto não comprovam a aplicação de uma configuração em uma SKU específica.

## As oito etapas

1. **Visão geral.** Nexus Gaming sugere Steam, Discord, Visual C++ x64, extensões e Modo de Jogo. Personalizado inicia sem apps, remoções ou otimizações extras. Os dois permitem edição. Projetos antigos compatíveis preservam as seleções e migram os quatro perfis descontinuados para Personalizado. JSON não guarda o caminho da ISO nem permissões de escrita. Se um item não estiver no catálogo permitido, a importação é recusada.
2. **Imagem.** Use mídia oficial confiável, WIM, ESD, SWM ou pasta. O DISM pode exigir privilégios. Confira build, revisão, arquitetura, edição, índice e idiomas. Um arquivo SWM isolado pode ser insuficiente. A análise de um índice não homologa o boot.
3. **Instalação.** Confira identificação do PC, organização, região, teclado, fuso, opções do Explorer, visual e Game Boost. A seleção do disco e o aceite da licença continuam interativos. Revise OOBE, rede e políticas locais. O primeiro login pode alterar HKCU. A preferência de caminhos longos usa HKLM em specialize. Não se prometem ganhos de FPS.
4. **Aplicativos.** Escolha lojas, runtimes, catálogo do Software Center e pacotes opcionais. A fila é opcional e começa desligada. O plano de energia pode elevar consumo e temperatura. O fabricante da GPU é conferido no destino, sem instalar driver.
5. **Editor XML.** Confira as escolhas e leia a fila antes de gerar. Há numeração, prévia de sintaxe, pesquisa, formatação e comparação. CMD, REG e PS1 importados são temporários e só para revisão. Não use credenciais. Importar XML não reconstrói o formulário.
6. **Validação.** O XML precisa corresponder ao projeto. DTD, resolução externa e instruções de processamento são bloqueadas. A verificação inclui o XSD da referência e os passes dos componentes. Ainda é necessário usar Windows SIM com a imagem exata.
7. **Revisão e exportação.** Escolha uma pasta vazia, sem redirecionamentos. Confira a estrutura inteira. Se falhar, descarte a saída parcial após inspeção. A presença de autounattend.xml na raiz pode automatizar o Setup. Os relatórios também contêm dados do projeto. Listas JSON continuam importáveis separadamente pelo Nexus.
8. **[Boot Creator](BOOT_CREATOR.md).** Planeja com ou sem XML. Gravação física e formatação permanecem bloqueadas.

## Primeiro login no destino

Com autorização expressa, o gerador produz `sources\$OEM$\$$\Setup\Scripts\Nexus-FirstLogin.ps1`. A resposta verifica a soma do script sob Windows/Setup/Scripts. A [execução de primeiro login](https://learn.microsoft.com/windows-hardware/customize/desktop/unattend/microsoft-windows-shell-setup-firstlogoncommands) pode exigir uma conta administrativa. O Windows pode iniciar comandos em paralelo. As tarefas internas da fila são sequenciais. Não desative políticas para executá-la.

- Antes de mudar energia, a fila registra o GUID ativo. Só tenta ativar um plano existente e confere o resultado. Restaure a seleção anterior pelas opções de energia. Não cria duplicatas.
- Compara o fornecedor PCI com o escolhido. O aplicativo gráfico e a instalação de drivers exigem revisão manual do modelo.
- Restringe o Debloat ao Appx Store removível do usuário atual, com checagem de dependentes. Pode apagar dados. Não remove provisionamento de outros usuários.
- Confere WinGet, lista pacotes e tenta instalar os ausentes por ID exato. Pode aceitar contratos quando autorizado. Registra falhas e reconsulta o inventário. Um instalador demorado pode continuar. Não reinicie a fila até ele encerrar.
- A opção Nexus consulta a release pública e verifica o EXE quando possível. Sem assinatura e editor homologado, a instalação automática permanece bloqueada. O atualizador existente não foi trocado.

Confira `Nexus-Deployment-*.log` em Windows/Logs ou no LocalAppData do usuário de destino. Em caso de falha, confirme integridade, políticas, conta, internet e dependências antes de revisar as operações pendentes. Retomada manual em laboratório. A fila não é uma transação nem garante reversão integral.

## Integração Schneegans

A [biblioteca original MIT](https://github.com/cschneegans/unattend-generator/tree/cd033fc466bf3ba68c0799eda70796cbb4b7114d) é compilada para .NET 10. O adaptador usa modelos tipados, recursos embarcados, modificadores, validação e serialização da biblioteca sem consultar o site. Consulte [versões, ajustes e riscos](INTEGRATION_140.md).

Em **Instalação**, use as opções pesquisáveis para OOBE, aplicativos do sistema e Explorador. A tela controla dependências de teclado, barra, conta e privacidade. As políticas locais avançadas começam vazias. Definir limites incorretos pode bloquear o acesso ao destino. Os controles de cores aceitam #RRGGBB. O tema completo exige cor de realce. Os valores isolados antigos continuam disponíveis.

Em **Aplicativos**, a lista Schneegans é separada do Debloat e da fila. Atua em specialize no destino. A remoção de provisionamento usa AllUsers, pode afetar dados e exige imagem compatível, revisão e autorização na exportação. Não execute em uma instalação com dados reais. A política de execução pode bloquear os scripts. Confira a imagem, confirme os pacotes e revise o XML em VM descartável.

Importação externa continua limitada à inspeção e comparação com o projeto. O editor bloqueia DTD, processamento externo e campos de credenciais conhecidos. Não cole segredos em texto livre. O XML pode identificar a máquina e a organização e conter scripts administrativos. A seleção da resposta não aceita sobreposição na mídia.

## Atualização funcional · segundo instalador experimental

Em Instalação, ative a regionalização para configurar até três layouts e um país ou região inicial. O terceiro layout depende do segundo. O gerador reconhece os identificadores IME completos e usa a localidade de exibição como alternativa para LCID 1000. Confira se o WinPE inclui os layouts e idiomas selecionados. O país é aplicado no primeiro login. O arquivo não transporta pacotes de idioma.

As quatro seções de personalização começam em **Manter padrão**. Em **Personalizado**, marque todos os itens que deseja habilitar. Desmarcar equivale a desligar ou ocultar naquele grupo. Os efeitos usam os valores de sistema no specialize e a seleção de perfil no primeiro login. Não marque simultaneamente os controles isolados de miniaturas ou fontes. Ícones e pastas usam os catálogos e formatos da referência. O modo de teclas de aderência atinge só o primeiro usuário. Reveja impactos de acessibilidade. Menu Iniciar e Explorer podem exigir novo login ou ignorar preferências por política da edição.

Para jogos de 32 bits no Windows x64, escolha o redistribuível Visual C++ x86 em Schneegans · OOBE, sistema e aparência. O redistribuível x64 continua no catálogo. Confira as seleções após usar os botões de lote. A fila requer confirmação e pode instalar muitos programas se todos forem marcados.

A fila grava também `Nexus-Queue-<SHA do script>.json` ao lado do log. Um relatório é atualizado a cada tentativa. Sem interface de rede disponível, os itens recebem o estado offline. Com rede local e internet indisponível, a consulta pode expirar. Só o retorno WinGet de pacote ausente autoriza tentar instalar. Uma verificação inconclusiva não dispara reinstalação. A retomada é manual e reconsulta o catálogo, sem consumir comandos do relatório. Não há agente agendado. Revise as ações antes de repetir a execução no destino, pois energia e Appx também são reavaliados.

## Windows SIM · procedimento pendente

1. Em VM isolada, obter ISO oficial e conferir SHA-256 independente. Registrar revisão, idioma, edição, índice e modo de firmware. Usar a versão compatível do ADK com Deployment Tools.
2. Copiar install.wim para diretório local gravável. Abrir o índice exato em Windows System Image Manager e criar ou carregar o catálogo correspondente.
3. Abrir a resposta exportada. Em Tools, escolher Validate Answer File. Guardar os avisos por passe, inclusive componentes, valores e arquitetura. Repetir para cada SKU e perfil.
4. Conferir a estrutura OEM e os comandos separadamente. Inicializar apenas VM descartável e guardar os logs do Setup, do primeiro login e da fila. Restaurar o snapshot antes do próximo caso. O SIM não executa nem homologa scripts.
