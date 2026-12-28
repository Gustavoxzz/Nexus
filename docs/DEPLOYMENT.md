# Windows Deployment · desenvolvimento da 1.4.0

Criado e desenvolvido por Gustavo Stelzer. A release de referência continua sendo a 1.3.0. A branch não está aprovada para preparar máquinas de produção. **Zero instalações de Windows validadas**. Não confunda instalação do Nexus com instalação do sistema operacional.

## Como experimentar em laboratório

1. Abra **Windows Deployment** e escolha um perfil antes de editar. Aplicar um modelo redefine os campos e a imagem. Projetos JSON guardam o nome, organização e preferências. Não insira segredos nesses campos.
2. Em **ISO Analyzer** selecione uma mídia oficial confiável. O PowerShell do sistema usa DISM para enumerar cada índice. A ISO exige montagem temporária somente leitura e sem letra, com desmontagem ao concluir. Se a mídia já estiver montada, selecione a raiz que contém sources. Não interrompa o processo durante a montagem. Não há execução de arquivos da imagem. A leitura da família SWM depende do DISM instalado.
3. Confira nome, edição, índice, arquitetura, versão reportada e idiomas. O nome do arquivo não identifica a versão. Imagens de habilitação podem reportar uma build de base. Verifique a revisão e o idioma de boot.wim separadamente. Escolher imagem não seleciona disco. O Windows Setup permanece interativo.
4. Em **Unattend Creator**, revise nome do computador, organização e regionalização. O perfil brasileiro usa pt-BR, 0416:00010416 e E. South America Standard Time. Desmarque se o idioma não estiver disponível. Sem mídia selecionada, o Nexus não pode atestar compatibilidade.
5. Gere a prévia em **Editor XML**. Confira os comandos visíveis de registro antes de exportar. O primeiro perfil pode precisar de novo login. Não há garantia de alteração no perfil de outros usuários. A lista de CMD, PS1 e REG é temporária, somente para leitura. Não se exportam scripts importados. Não importe credenciais. Base64 é reversível.
6. Em **Validação**, confira o XML contra o modelo do projeto. Importar XML não altera o formulário. Modificações divergentes exigem nova geração pelo formulário. DTDs, entidades externas e instruções de processamento não são aceitas. A comparação informa a primeira linha divergente após formatação. A verificação local não equivale a XSD ou Windows SIM.
7. Exporte em pasta vazia. Nenhum arquivo preexistente será substituído. Guarde a mídia separada de computadores em produção. A presença de autounattend.xml na raiz pode automatizar o Setup ao iniciar. Não há formatação ou criação de ISO. O relatório contém o XML e pode identificar seu computador.
8. Exporte listas JSON separadas para Software Center e Debloat. Na instalação de destino, abra o módulo correspondente no Nexus, atualize o inventário e importe a seleção. Se um pacote estiver indisponível ou protegido, revise a lista. Avalie dependências e risco de perda de dados antes de decidir. Não há instalação ou remoção automática.

## Auditoria de referência em 28/12/2026

Avaliei o [site](https://schneegans.de/windows/unattend-generator/) e o [código fixado para revisão](https://github.com/cschneegans/unattend-generator/tree/cd033fc466bf3ba68c0799eda70796cbb4b7114d). MIT, copyright 2024–2026 Christoph Schneegans. UnattendGenerator.csproj inclui net10.0 entre os alvos e Newtonsoft.Json 13.0.4. Main.cs define modelos de configuração e GenerateXml compõe modificadores de XmlDocument. Validation.cs verifica argumentos e há recursos JSON, XSD e PowerShell. A classificação em etapas e o catálogo de opcionais inspiraram a organização.

A integração binária é tecnicamente possível. Não foi aprovada para esta revisão. Há caminhos com bypass de requisitos, alterações de segurança, disco e scripts que exigiriam auditoria de cada combinação, além de testes por edição. A validação de argumentos não garante suporte na mídia escolhida. Nenhum código, recurso ou pacote de terceiros foi incorporado. Deployment.cs usa System.Xml.Linq e XmlReader do .NET. O gerador só emite campos previstos e comandos fixos de preferências. Não busca instruções remotas.

## Matriz offline

[Suporte do Windows](https://learn.microsoft.com/windows/release-health/supported-versions-windows-client) · [ADK e WinPE](https://learn.microsoft.com/windows-hardware/get-started/adk-install) · [Automatização do Setup](https://learn.microsoft.com/windows-hardware/manufacture/desktop/automate-windows-setup) · [Windows SIM](https://learn.microsoft.com/windows-hardware/customize/desktop/wsim/validate-an-answer-file)

| Windows | Build | Ciclo regular na consulta | ADK de referência |
|---|---:|---|---|
| 11 26H2 | 26300 | Em suporte | 10.1.26100.9457 |
| 11 26H1 | 28000 | Em suporte | 10.1.28000.3481 |
| 11 25H2 | 26200 | Em suporte | 10.1.26100.9457 |
| 11 24H2 | 26100 | Enterprise e Education | 10.1.26100.9457 |
| 11 LTSC 2024 | 26100 | Ciclo LTSC por edição | 10.1.26100.9457 |
| 11 23H2 | 22631 | Encerrado | Confirmar ferramenta para a mídia antiga |
| 10 22H2 | 19045 | Encerrado, verificar ESU | Confirmar ferramenta para a mídia antiga |
| 10 Enterprise LTSC 2021 | 19044 | Até 12/01/2027 | 10.1.26100.9457 |

Aplique os patches oficiais do ADK. Os nomes LTSC exigem EditionId compatível. Outras edições, inclusive IoT, exigem verificação separada. DeploymentMatrix.cs contém dados locais por opção. O reconhecimento da família não certifica revisões, edições, OOBE, WinPE ou aplicação efetiva de preferências. Não existe uma lista de revisões homologadas.

## Ponto de retomada

- Obter acesso a VMs descartáveis com mídia oficial autorizada. Começar por 25H2 e 26H2 x64 pt-BR. Registrar origem, SHA-256, índice, SKU, revisão, edição do ADK e WinPE. Validar cada arquivo no Windows SIM contra o catálogo correspondente. Testar em disco virtual vazio isolado, sem passthrough, com snapshot. Confirmar regionalização, escolha de disco, OOBE, comandos, estado de segurança e restauração. Nunca usar discos físicos.
- Conferir ISO, ESD, SWM, caminhos com espaços, desmontagem, versões dos componentes e idiomas de boot. Evoluir a matriz com evidência por opção, revisão e SKU. Testar contas interativas e os limites de OOBE.
- Ainda faltam os fluxos avançados de licença, particionamento, WinRE, CompactOS, paginação, contas, rede, personalização visual, acessibilidade, privacidade e Game Boost na instalação. Não automatizar essas operações com valores presumidos.
- Pendentes drivers, integração de VMs, scripts auxiliares, instalação automática do Nexus e do catálogo, comparação avançada e realce do editor, empacotamento da estrutura e avaliação da ISO de respostas. Preservar confirmação e integridade na máquina de destino.
- Só liberar a tag e Latest após completar o escopo e ensaios. O proprietário relatou sucesso de stress e benchmark na 1.3.0 no computador do trabalho. Isso não valida a nova revisão.

## Evidências da revisão f5db44b

[CI Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/52298673174) · 207 testes WPF, um online, 45 do núcleo e quatro da interface legada. Total de 257 aprovados, zero falhas e zero ignorados. WIM temporária contendo um arquivo de texto, leitura pelo DISM, 22 páginas, sete etapas de Deployment e prévia brasileira conferidas. O teste de navegação compara o XML com o projeto. O instalador foi testado em instalação limpa, atualização da 1.3.0, reabertura, preservação e desinstalação. Nada disso instala o Windows.

Artefato temporário sem assinatura, 60.654.622 bytes. SHA-256 do EXE gerado no CI `7136895ec929e0314371c970bcb2c025f9a8d22883dd9fa4108bff79c5a6c166`. Não promover este artefato. A captura inicial do editor mostra linha 0 até o primeiro movimento do cursor. Corrigir ao implementar a numeração completa.

![Configurações](images/nexus-wpf-deploy2.png)
![Prévia XML](images/nexus-wpf-deploy4.png)
