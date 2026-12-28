# Windows Deployment · 1.4.0 em desenvolvimento

Criado e desenvolvido por Gustavo Stelzer. A versão estável permanece 1.3.0. Não há instalação de Windows homologada. Reserve as exportações para laboratório.

## As oito etapas

1. **Visão geral.** Nexus Gaming sugere Steam, Discord, Visual C++ x64, extensões e Modo de Jogo. Personalizado inicia sem apps, remoções ou otimizações extras. Os dois permitem edição. Projetos antigos compatíveis preservam as seleções e migram os quatro perfis descontinuados para Personalizado. JSON não guarda o caminho da ISO nem permissões de escrita. Se um item não estiver no catálogo permitido, a importação é recusada.
2. **Imagem.** Use mídia oficial confiável, WIM, ESD, SWM ou pasta. O DISM pode exigir privilégios. Confira build, revisão, arquitetura, edição, índice e idiomas. Um arquivo SWM isolado pode ser insuficiente. A análise de um índice não homologa o boot.
3. **Instalação.** Confira identificação do PC, organização, região, teclado, fuso, opções do Explorer, visual e Game Boost. Disco, licença, contas e rede continuam interativos. O primeiro login pode alterar HKCU. A preferência de caminhos longos usa HKLM em specialize. Não se prometem ganhos de FPS.
4. **Aplicativos.** Escolha lojas, runtimes, catálogo do Software Center e pacotes opcionais. A fila é opcional e começa desligada. O plano de energia pode elevar consumo e temperatura. O fabricante da GPU é conferido no destino, sem instalar driver.
5. **Editor XML.** Confira as escolhas e leia a fila antes de gerar. Há numeração, prévia de sintaxe, pesquisa, formatação e comparação. CMD, REG e PS1 importados são temporários e só para revisão. Não use credenciais. Importar XML não reconstrói o formulário.
6. **Validação.** O XML precisa corresponder ao projeto. DTD, resolução externa e instruções de processamento são bloqueadas. A verificação inclui o XSD da referência e os passes dos componentes. Ainda é necessário usar Windows SIM com a imagem exata.
7. **Revisão e exportação.** Escolha uma pasta vazia, sem redirecionamentos. Confira a estrutura inteira. Se falhar, descarte a saída parcial após inspeção. A presença de autounattend.xml na raiz pode automatizar o Setup. Os relatórios também contêm dados do projeto. Listas JSON continuam importáveis separadamente pelo Nexus.
8. **[Boot Creator](BOOT_CREATOR.md).** Reutiliza a ISO e o XML do projeto ou copia mídia padrão. Não inicia formatação.

## Primeiro login no destino

Com autorização expressa, o gerador produz `sources\$OEM$\$$\Setup\Scripts\Nexus-FirstLogin.ps1`. A resposta verifica a soma do script sob Windows/Setup/Scripts. A [execução de primeiro login](https://learn.microsoft.com/windows-hardware/customize/desktop/unattend/microsoft-windows-shell-setup-firstlogoncommands) pode exigir uma conta administrativa. O Windows pode iniciar comandos em paralelo. As tarefas internas da fila são sequenciais. Não desative políticas para executá-la.

- Antes de mudar energia, a fila registra o GUID ativo. Só tenta ativar um plano existente e confere o resultado. Restaure a seleção anterior pelas opções de energia. Não cria duplicatas.
- Compara o fornecedor PCI com o escolhido. O aplicativo gráfico e a instalação de drivers exigem revisão manual do modelo.
- Restringe o Debloat ao Appx Store removível do usuário atual, com checagem de dependentes. Pode apagar dados. Não remove provisionamento de outros usuários.
- Confere WinGet, lista pacotes e tenta instalar os ausentes por ID exato. Pode aceitar contratos quando autorizado. Registra falhas e reconsulta o inventário. Um instalador demorado pode continuar. Não reinicie a fila até ele encerrar.
- A opção Nexus consulta a release pública e verifica o EXE quando possível. Sem assinatura e editor homologado, a instalação automática permanece bloqueada. O atualizador existente não foi trocado.

Confira `Nexus-Deployment-*.log` em Windows/Logs ou no LocalAppData do usuário de destino. Em caso de falha, confirme integridade, políticas, conta, internet e dependências antes de revisar as operações pendentes. Retomada manual em laboratório. A fila não é uma transação nem garante reversão integral.

## Integração Schneegans

[Referência MIT](https://github.com/cschneegans/unattend-generator/tree/cd033fc466bf3ba68c0799eda70796cbb4b7114d). O projeto de origem oferece alvo .NET 10, Newtonsoft.Json 13.0.4, modelos, validação e modificadores XML em GenerateXml. A ativação integral exigiria auditar rotas de bypass, scripts livres e rotinas de disco. O Nexus reutiliza diretamente esquema e catálogos, com adaptador local e geração restrita por System.Xml.Linq. [Recursos e licença](THIRD_PARTY_NOTICES.md) · [Paridade](UNATTEND_PARITY.md) · [Compatibilidade](WINDOWS_COMPATIBILITY.md) · [Evidências](TEST_MATRIX.md).
