# Nexus 1.4.0 · checkpoint de integração

## Componente separado para a instalação interna

O fluxo [WPF x64](../.github/workflows/wpf-ci.yml) executa [wpf-engine.ps1](../packaging/wpf-engine.ps1) no ambiente descartável. A [variante privada](PREVIEW_140.md) usa LocalAppData em vez de ProgramFiles, sem imagem de teste autorizada. Requer checkout com os submódulos fixados, MSVC x64, SDK Windows, Python e PowerShell 7. A receita verifica a árvore de bed2c336, faz um clone descartável, executa a adaptação de leitura e aplica [a extensão de arquivo](../packaging/wpf-rufus.py). A compilação mantém o código original de análise e WriteDrive. O processo não recebe um número de dispositivo e não inclui as entradas de gravação de fixtures.

O diretório separado `%ProgramFiles%\Nexus Engines\Rufus-4.16.2445` recebe o EXE, embedded.loc, licença e diff binário reversível. A publicação interna grava os SHA-256 dos dois primeiros na DLL via RufusSHA e RufusLoc. A descoberta exige o par correspondente, sem procurar no PATH. Uma compilação sem esses valores recusa a operação nativa. O instalador não instala nem remove essa pasta, que é destruída com o runner. Não há download ou pacote nativo autorizado ao usuário. Publicar exigirá fechar os bloqueios, providenciar a entrega das fontes exatas e validar a instalação conjunta e a atualização dos dois hashes.

No Boot Creator, a inspeção consulta o processo por pipes. A cópia DD trabalha com IMG bruto e destino novo. O pai abre um arquivo temporário exclusivo e duplica o handle no filho após o sinal de prontidão. A barra acompanha o tamanho gravado e só conclui após releitura. O pai compara tamanho e SHA-256 antes de mover sem substituir. O cancelamento interrompe o processo e tenta limpar o parcial. O arquivo não recebe XML. O fluxo ISO continua em pré-análise, com recusa de conflitos inclusive Panther. A extração com inclusão e releitura de XML em mídia inicializável ainda pertence ao ensaio isolado.

[Verificação da instalação](../packaging/wpf-installed-engine.cs) carrega a DLL do destino após instalação e atualização, gera XML, solicita a análise, compara uma imagem antes/depois e exige rejeição de sobreposição e recurso alterado ou ausente. Na extração ISO, o teste cancela depois do primeiro bloco gravado, exige limpeza e repete a operação até a releitura. Ainda falta validar falha física de armazenamento. A cobertura de cancelamento não se transfere automaticamente ao DD.

[VirtualMedia.cs](../src/Nexus.Wpf/VirtualMedia.cs) mantém a ISO aberta, confere os hashes fixados e pede ao processo separado a análise e extração por ExtractISO. A extensão K é específica do adaptador. O pai confirma cada bloco pela entrada padrão. A verificação do destino exige volume de teste identificado, inventário exato e SHA-256 dos arquivos EFI, GRUB, WIM e XML. Não há autorização para extrair imagens arbitrárias. O caminho independente de inspeção de ISO oficial aceita o digest da Microsoft informado pelo operador e não promove a ISO a imagem extraível.

## Histórico anterior

## Ciclo iniciado em 17521b7

A árvore do Schneegans é uma biblioteca .NET, sem o formulário do site. O WPF consulta os catálogos locais, cria tipos originais de configuração, executa os modificadores, preserva o aceite manual do contrato e valida o resultado após os ajustes do Nexus. A sessão avançada fica fora do JSON de projeto. Ver [opções e riscos](DEPLOYMENT.md) e [matriz por campo](UNATTEND_PARITY.md).

### Builds internos independentes

Com os [pré-requisitos do Windows x64](BUILD.md) e submódulos fixados, o comando abaixo gera uma pasta temporária para revisão. Ele não instala nem publica. Use apenas um runner isolado.

```powershell
./engines/rufus-lab/assemble.ps1
```

O script clona localmente o gitlink em um diretório temporário, aplica `adapt.py --reader`, verifica a reversibilidade do patch, compila para x64 e reúne WPF, biblioteca, leitor e avisos. O arquivo BUILD-HOLD.json liga a compilação às revisões e hashes. O leitor derivado do Rufus executa sem elevação pedida pelo manifesto. As entradas são recebidas por pipe, com caminhos locais e formatos restritos. O leitor expõe inspeção, famílias e geometria. Os comandos de criação e montagem de arquivos de teste ficam ausentes. O instalador interno normal não inclui esse leitor.

O segundo build é exclusivo do [workflow nativo](../.github/workflows/native-engines.yml). Somente esta compilação contém comandos de teste. A adaptação fixa o SHA-256 da ISO e da resposta sintética antes de compilar. A rotina C usa a varredura original do Rufus, recusa colisões na raiz, em sources ou no Panther, extrai para diretório novo e usa cópia sem substituição com releitura do XML. Os scripts do runner preparam os volumes virtuais GPT e MBR, colocam a árvore no volume, conferem hashes e desmontam. O cenário separado de BIOS emprega WriteMBR e WriteDrive sobre arquivos regulares exclusivos e compara os bytes. Não chama FormatThread em hardware.

### Como interpretar o teste do firmware

O QEMU usa TCG, um processador virtual, 256 MiB, rede desabilitada e snapshots sobre arquivos locais. Não há USB físico conectado. A saída 85 indica transferência de controle pelo MBR até o setor de teste. Para UEFI, o aplicativo EFI lê `autounattend.xml` no sistema de arquivos do dispositivo que o carregou. Só retorna 87 quando o comprimento e cada byte são os da resposta original. O cenário NTFS usa a partição auxiliar da revisão fixada. Não há chave, senha, instalador do Windows nem execução do XML nesse teste. Consulte o [checkpoint](PROJECT_STATUS.md) para resultados e falhas.

### Homologação que ainda falta

1. Em um ambiente descartável, disponibilizar a ISO oficial com hash conferido e direito de uso em teste. Validar o XML no SIM da imagem exata. Sem discos compartilhados, pass-through, dados do anfitrião ou credenciais pessoais.
2. Com snapshot inicial e um único disco virtual vazio, testar Windows 11 x64 em UEFI/GPT e, separadamente, Windows 10 x64 em BIOS/MBR. Testar primeiro sem resposta, depois com resposta gerada. Conferir índice, edição, pt-BR, ABNT2, fuso e contas temporárias.
3. Checar logs do Setup e do primeiro acesso no convidado, resultado da fila, limpeza do Panther e segundo login sem acesso automático. Registrar apenas resultados sem credenciais. Repetir com Secure Boot e combinações de sistemas de arquivos e WIM previstas. Descartar os volumes.
4. Só após aprovação da cadeia privilegiada e autorização específica, testar em bancada isolada com um USB descartável conhecido. Conferir série, modelo, capacidade e disco de sistema. Cancelar se houver discrepância. Validar recusa por troca, expiração e repetição antes de qualquer gravação. Exigir confirmação individual. Ver [segurança](DISK_SAFETY.md).

## Histórico anterior

Criado e desenvolvido por Gustavo Stelzer. Revisão de 29/12/2026. **Experimental, incompleta e sem autorização de gravação física.** A [release estável v1.3.0](https://github.com/Gustavoxzz/Nexus/releases/tag/v1.3.0) continua Latest. Não há nova release.

## Entrega

[Nexus-Setup-1.4.0-x64.exe](https://github.com/Gustavoxzz/Nexus/actions/runs/52501855829/artifacts/18137265997) · [SHA-256](https://github.com/Gustavoxzz/Nexus/actions/runs/52501855829/artifacts/18137017031) · [Capturas WPF](https://github.com/Gustavoxzz/Nexus/actions/runs/52501855829/artifacts/18137745130) · [Actions Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/52501855829)

Revisão do instalador [e75f0a2](https://github.com/Gustavoxzz/Nexus/commit/e75f0a2), 61049880 bytes. SHA-256 do EXE conferido no log de preparação, no arquivo de soma e no digest do artefato.

`371d2ae97c60b9b4c844fe8fa5f2894ffc6d56b768755658146f64e4533be7d6`

O EXE é Inno Setup, Windows x64, WPF e .NET 10 self-contained, sem assinatura digital. Instalação padrão em `C:\Nexus`, com atalhos e atualizador existentes. Os artefatos exigem acesso ao GitHub Actions e expiram. Confira o nome e o SHA-256 do arquivo baixado com `Get-FileHash .\Nexus-Setup-1.4.0-x64.exe -Algorithm SHA256`. Teste somente em ambiente descartável autorizado.

**O que o instalador inclui** · projeto Schneegans e dependências, fluxos WPF de geração e planejamento do Nexus. **O que permanece no laboratório** · worker derivado do Rufus e loader UEFI:NTFS. Não há processo privilegiado novo, escrita pelo Rufus, instalador do Rufus, binário EFI, driver ou automação da janela original na distribuição.

## Base e auditoria

- Branch [feat/full-integration-140](https://github.com/Gustavoxzz/Nexus/tree/feat/full-integration-140). Base de feat/windows-deployment-140 preservada em [checkpoint/pre-full-integration-140](https://github.com/Gustavoxzz/Nexus/tree/checkpoint/pre-full-integration-140) em d399385. Mantidos checkpoint/pre-functional-140, branches anteriores, main e todas as releases. Visibilidade encontrada no GitHub, pública. Não houve mudança de visibilidade.
- A [execução anterior](https://github.com/Gustavoxzz/Nexus/actions/runs/52369975493) registrou 327 casos. O segundo instalador usava recursos selecionados e comandos próprios. O projeto não referenciava o gerador integral. A cópia FAT32 anterior usava MediaFiles e DISM, independentemente do Rufus. As opções de script externo eram apenas para leitura. Os ensaios de disco usavam VHDX descartáveis e dados sintéticos. Não havia prova de boot por esses ensaios.
- A auditoria cobre código de integração, workflows, comparativo de campos, arquitetura, dependências principais, artefatos e regressões. Permanecem pendentes verificação completa da cadeia de licenças nativas, inventário de combinações e cobertura de cada recurso dos motores. Não há certificação geral de segurança.

## Arquitetura, origem e manutenção

| Componente | Revisão | Uso real |
|---|---|---|
| [Schneegans](https://github.com/cschneegans/unattend-generator/tree/cd033fc466bf3ba68c0799eda70796cbb4b7114d) | cd033fc466bf3ba68c0799eda70796cbb4b7114d, sem presumir versão de distribuição | ProjectReference ao submódulo MIT original para net10.0. Newtonsoft.Json 13.0.4. |
| [Rufus](https://github.com/pbatard/rufus/tree/2d3f2ddb06b140c6002cd899bbd63ebe9a1c4cfe) | 2d3f2ddb06b140c6002cd899bbd63ebe9a1c4cfe, FILEVERSION 4.17.2460.0 de desenvolvimento | Compilação original e adaptação em cópia efêmera. Protocolo local e somente leitura. |
| [UEFI:NTFS](https://github.com/pbatard/uefi-ntfs/tree/3d4316490dda4f5900415c1f1b3ad732ed0dba16) | 3d4316490dda4f5900415c1f1b3ad732ed0dba16, [DEV], gnu-efi 184646aa2e51b87d62dcfcae5b147f64fc9295e0 | Loader x64 compilado e comparado como arquivo dentro de imagem de dados. Sem execução em firmware. |

SHA-256 do ZIP fornecido para auditoria do Rufus · `60d9fd7df0d9f9ed44895b211368888d5c0d173af83758e37cc9649911286b22`. As compilações usam os repositórios oficiais fixados. [Primeiro build dos originais](https://github.com/Gustavoxzz/Nexus/actions/runs/52497719873).

### XML

1. DeploymentPanel e SetupPlan compõem um projeto local. Em [UnattendEngine](../src/Nexus.Wpf/UnattendEngine.cs), a seleção vira Configuration tipada. Só recursos de confiança da biblioteca alimentam a desserialização polimórfica do catálogo. Não se usa o formulário web em execução.
2. O projeto original gera o documento usando GenerateXml, modelos, validações, scripts e modificadores originais. A opção padrão de ignorar requisitos fica desligada. O perfil não admite senhas, chave real, autologon, limpeza de disco ou scripts externos. A opção de retenção de arquivos evita inserir uma limpeza automática no destino. XML e relatórios podem conter nomes e dados pessoais.
3. O adaptador mantém aceite de licença interativo, retira chave fictícia e opções de mudança de política dos comandos gerados, inclusive as aspas aninhadas de UserOnce. Se a política efetiva impedir PowerShell, os ajustes podem falhar. Não a relaxe. Organização, metadados DISM, fila opcional e ajustes de compatibilidade são compostos no mesmo documento. O XML resultante usa o XSD original, o catálogo de componentes, validação amd64, rejeição de duplicações e Serialize original. Os testes comparam campos, comandos e equivalência após persistência. Não se exige identidade byte a byte com opções inseguras do modelo original.
4. Vinte e nove remoções do catálogo exigem imagem analisada e confirmação na exportação. Elas usam Remove-AppxProvisionedPackage com AllUsers durante specialize. A fila Debloat continua separada. A biblioteca pode registrar ações no Windows de destino. Não trate a geração de um script como comprovação de que ele executou.

### Leitura nativa

O Rufus original depende de estado global, controles Win32 e elevação. Um processo por requisição evita hospedar esse estado dentro da WPF e permite cancelar uma leitura sem encerrar o Nexus. Não é um sandbox de segurança. Para esta revisão, use somente arquivos de teste confiáveis e runner descartável.

- [adapt.py](../engines/rufus-lab/adapt.py) confere o commit, substitui o ponto de entrada em cópia temporária, usa asInvoker e compila as regras originais de família extraídas de SetAllowedFileSystems e SetPartitionSchemeAndTargetSystem. A consulta exclui BT_IMAGE, que exige relatório de imagem completo. Não autoriza um destino. A disponibilidade final depende também de disco, tamanho de cluster, sistema e imagem.
- [inspect.inc](../engines/rufus-lab/inspect.inc) liga HashFile, HashBuffer, ReadISOFileToBuffer, AnalyzeMBR e a detecção de imagem compactada através do próprio vhd.c e bled. A extensão não libera os caminhos de montagem VHD/FFU. MD5 e SHA-1 são para compatibilidade. Verifique a procedência por canal confiável.
- [RufusProbe](../src/Nexus.Wpf/RufusProbe.cs) restringe executável e diretório, caminho local, tipo, resposta, tamanho e tempo. A operação é um byte em pipe herdado. O processo filho recebe o caminho como dado, sem shell. I consulta ISO, D verifica IMG, C inspeciona o marcador em contêiner e R consulta regras. A análise da ISO no laboratório compara SHA-256 e exige EFI x64. Uma resposta encontrada na origem bloqueia a composição. MediaFiles também rejeita nomes conflitantes. Só o Schneegans produz a resposta nova.
- O código de consentimento rejeita repetição, divergência e expiração em dois minutos. A trava anterior à escrita não permite consumir autorizações reais. Faltam provas de identidade contínua, isolamento de privilégios, exclusividade no dispositivo, tratamento de retirada e recuperação em gravação bruta. Nunca trate o protocolo de leitura como um canal privilegiado.

## Evidências, falhas e limites

- [Suíte Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/52501855829) no commit e75f0a2 aprovada. **392 testes, 0 falhas, 0 ignorados**. Foram 342 WPF e serviços, 1 consulta e download online da release pública, 45 Core e 4 UI legada. Aumento de 65 em relação aos 327 anteriores. A consulta online da 1.3.0 não comprova uma atualização automática para 1.4.0.
- Release self-contained win-x64, análise do build, checagem de padrões de segredos, auditoria NuGet sem vulnerabilidades reportadas, inventário de licenças, Inno Setup, ACL, atalhos, navegação, instalação limpa, atualização sobre 1.3.0, reabertura, preservação de dados de teste e desinstalação. As capturas mostram o aplicativo a 96 DPI. Confirmar demais escalas e dependências em sistemas reais autorizados. Uma checagem de padrões não é auditoria completa de segredos.
- MBR e GPT em volumes FAT32 descartáveis. O ensaio VHDX exerceu o módulo de cópia e a leitura do XML. DISM dividiu um WIM de dados acima de 4 GiB e a releitura dos SWM conferiu cinco SHA-256. Testes estruturais de windowsPE, offlineServicing, specialize, auditSystem, auditUser e oobeSystem. Nem todo perfil emite os seis passes.
- [Motores originais e contratos](https://github.com/Gustavoxzz/Nexus/actions/runs/52502509907) em 837ed52 aprovados. Nenhuma mudança nos projetos distribuídos após e75f0a2. O teste AnswerForNativeMedia repetido no laboratório já está incluído nos 392. O executável de contrato separado conferiu os quatro hashes em ISO e IMG concorrentes, presença e ausência de marcador, GZip, rejeição de VHDX, cancelamento prévio, respostas malformadas e nove regras por família. Em uma ISO UDF com XML e outra ISO9660/Joliet sem XML, os conteúdos do EFI e do arquivo GRUB de teste coincidiram com a origem. A resposta offline produzida pela WPF foi relida com o mesmo SHA-256. IMAPI montou a estrutura lógica dos arquivos de teste. Rufus inspecionou os bytes. Não houve criação de mídia inicializável por esse teste.

- [Falha inicial de leitura EFI](https://github.com/Gustavoxzz/Nexus/actions/runs/52498611073) e [UDF aprovado](https://github.com/Gustavoxzz/Nexus/actions/runs/52499201666). [Falha de integração de XML](https://github.com/Gustavoxzz/Nexus/actions/runs/52499416052) em 41 casos por política aninhada, corrigida em 484e1af. [Primeiro teste integrado](https://github.com/Gustavoxzz/Nexus/actions/runs/52500619391) com resposta lida de volta, SHA-256 64391a612db9a34137bddfabc3567998a11d7b808c9baa20b03f76c35302c5e9. O SHA é do XML sintético desse ensaio, não do instalador. [Teste da tabela de famílias](https://github.com/Gustavoxzz/Nexus/actions/runs/52501855817) detectou reutilização do índice do laço original. Correção em 837ed52. Execuções canceladas por atualização de branch não contam como aprovações.
- O instalador anterior deste ciclo, aa38a3e, passou [391 verificações](https://github.com/Gustavoxzz/Nexus/actions/runs/52500619396). Não some execuções repetidas. XML, montagem da ISO de dados pelo runner e testes de arquivos em VHDX não equivalem a instalação de Windows.
- [Schneegans](UNATTEND_PARITY.md) · 123/470 campos na geração (26,17%), 24 parciais, 279 pendentes, 44 bloqueados. [Rufus](RUFUS_PARITY.md) · 5/161 operações completas no recorte de laboratório (3,11%), 83 parciais, 22 pendentes e 51 bloqueadas. Nenhum descarte por conveniência. Validação final em instalação e boot, paridade final total e aplicável comprovadas em 0%. Não há métrica honesta de cobertura completa dos motores além dos inventários delimitados.

## Reprodução e troca das revisões

- Inicializar `git submodule update --init vendor/Schneegans`. [wpf-ci.yml](../.github/workflows/wpf-ci.yml) seleciona o SDK 10, compila a variante de laboratório para conferir a interface, recompila a distribuição e testa o produto. [native-engines.yml](../.github/workflows/native-engines.yml) busca os dois projetos C fixados e compila os originais antes de adaptar Rufus com MSBuild Release x64. O teste de contrato compila o mesmo cliente da WPF. Não acione instalação, montagem ou testes de disco fora do runner autorizado.
- Ao mudar Schneegans, atualizar gitlink, metadados em vendor/Directory.Build.props, UnattendEngine.Revision e os dois workflows. Conferir versão de Newtonsoft, licença, scripts, padrões, catálogos e compatibilidade. Para Rufus, revisar o pin e cada pré-condição do patch e o contrato. Para EFI, verificar também o submódulo, assinaturas e licenças. Rodar ambas as suítes, inclusive se o filtro de caminhos não disparar automaticamente.
- [Avisos legais](THIRD_PARTY_NOTICES.md). Não foi alterada a licença principal do Nexus. Antes de distribuir o worker, o proprietário deve definir a estratégia compatível com GPL, incluindo a disponibilização de fontes correspondentes, avisos e dependências. Revisar separadamente drivers, recursos de boot e firmware. A separação de processos não resolve automaticamente o licenciamento.

## Retomada

1. Retomar do checkpoint `checkpoint/engines-readonly-140` na branch de integração. Conferir os dois runs acima e executar `git submodule update --init vendor/Schneegans`. Não repetir a importação. Manter o bloqueio físico em ambas as camadas.
2. Antes de ampliar operações privilegiadas, fechar a revisão de licenças e definir com o proprietário as condições de distribuição GPL e oferta de fonte. Revisar também a origem do binário em tempo de execução, isolamento do leitor, limites de recursos, fuzz de imagens sintéticas e cancelamento no meio de uma leitura. A prova atual inicia o cliente compartilhado por um programa de contrato. Ainda falta testar a WPF com o worker instalado em laboratório.
3. Continuar pelo relatório de imagem completo do Rufus em modo de leitura e a decisão de layout por capacidade, tipo, arquivos grandes e alvo. A consulta atual só cobre famílias. Em seguida, projetar o canal privilegiado com autorização vinculada ao dispositivo, testar o gravador original exclusivamente em ambiente isolado autorizado e verificar falhas de energia, reconexão, retirada e retomada. Não liberar escrita em dispositivos reais.
4. Na matriz XML, priorizar importação fiel, edição, contas com gestão segura de segredos, rede, scripts, componentes e conflitos. Preservar validações e revisar possíveis efeitos de política no destino. Os campos bloqueados precisam de decisão técnica individual. Não habilitar alterações que reduzam a segurança por padrão.
5. Sem Windows SIM, catálogo da imagem, ISO oficial 25H2 pt-BR autorizada e VM de instalação fornecidos, não houve validação de Setup até o primeiro login. Seguir [Deployment](DEPLOYMENT.md) e [matriz de ensaios](TEST_MATRIX.md) em laboratório com snapshots. Ainda faltam UEFI+FAT32 e NTFS, UEFI:NTFS, BIOS/MBR, Secure Boot, Windows e Linux reais, DD, Windows To Go, persistência, rede online/offline e mídias com e sem resposta. Teste em dispositivo físico depende de autorização específica posterior.

[Alterações desde o checkpoint](https://github.com/Gustavoxzz/Nexus/compare/d399385...feat/full-integration-140). Histórico de commits funcionais até esta revisão.

- `9baf92d` ci: compilar os três projetos oficiais fixados, sem redistribuir motores nativos
- `eca32e9` feat: ligar a leitura ISO e hashes originais do Rufus ao cliente isolado e fixar Schneegans
- `d318b75` safety: bloquear gravação física, expirar consentimento e isolar a leitura nativa WPF da distribuição
- `c006ba1` test: cobrir caminhos em caixa alta e contêiner UDF no leitor nativo
- `afb3100` feat: gerar XML offline no Schneegans original e conectar perfis, OOBE, teclado, Shell e políticas pela WPF
- `a3eb8c9` test: comparar saída com a biblioteca original, parâmetros, seis passes e expiração do consentimento
- `484e1af` fix: preservar política do destino também nas aspas aninhadas de UserOnce
- `21dd3ed` feat: verificar respostas existentes, marcador de IMG e integridade do XML integrado na ISO de laboratório
- `f0c6139` feat: integrar cores e 29 remoções de pacotes do catálogo original com escopo e confirmação separados
- `aa38a3e` fix: unificar catálogos incorporados, explicitar o alcance AllUsers e confirmar exportação
- `af58541` feat: consultar regras originais de sistemas de arquivos e firmware por modalidade Rufus na WPF de laboratório
- `d8caff1` feat: ligar a análise de setor compactado do Rufus sem expor rotas de montagem
- `465f429` feat: validar validade e bloqueio de contas locais sem coletar senhas ou permitir desativação
- `e75f0a2` test: exigir leitura equivalente de ISO9660/Joliet sem resposta e UDF com autounattend
- `a80c2e7` docs: reavaliar 470 campos, mapear 161 operações e registrar licenças e travas da 1.4.0
- `837ed52` fix: separar índice das modalidades do laço FAT e consultar ISO sem extensões quando necessário
