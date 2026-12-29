# Nexus 1.4.0 · motores originais em laboratório

[Estado e retomada](PROJECT_STATUS.md) · [Rufus](RUFUS_PARITY_MATRIX.md) · [Schneegans](UNATTEND_PARITY_MATRIX.md) · [licenças](UPSTREAM_LICENSES.md)

## Decisão

A versão estável continua [v1.3.0](https://github.com/Gustavoxzz/Nexus/releases/tag/v1.3.0). A branch `feat/full-upstream-140` permite compilar e executar independentemente dois componentes completos fora da WPF. Não há instalação, publicação, comunicação automática, alteração de interface ou permissão de gravação concedida pelo Nexus. O pacote experimental anterior não representa este trabalho.

A sessão em nuvem não expõe os clones em C:\Nexus-Upstream. Usamos os dois repositórios oficiais. Os diretórios do proprietário não foram acessados. O GitHub informa repositório público, sem mudança de visibilidade nesta execução. Só foram enviados referências Git, testes, documentação e infraestrutura de build.

| Projeto | Fonte e versão | Estrutura preservada |
|---|---|---|
| Rufus | [v4.16 · bed2c33669048a432c7135441d8cbcae72fd315f](https://github.com/pbatard/rufus/tree/bed2c33669048a432c7135441d8cbcae72fd315f) | vendor/Rufus · 840 arquivos, 503 em src e 268 em res. A tag estável tem 840 arquivos, o relato de 841 corresponde a outro checkout. Versão de recurso 4.16.2445 |
| UnattendGenerator | [cd033fc466bf3ba68c0799eda70796cbb4b7114d](https://github.com/cschneegans/unattend-generator/tree/cd033fc466bf3ba68c0799eda70796cbb4b7114d) | vendor/Schneegans · 78 arquivos. Sem release ou tag identificada nessa revisão. A versão de assembly não define uma versão comercial |

Sem submódulos aninhados nessas duas revisões. O [manifesto](../engines/upstream/lock.json) registra os hashes das árvores, URLs e contagens. O [verificador](../engines/upstream/verify.py) exige os gitlinks, revisões, arquivos presentes e árvores de trabalho limpas. A reprodutibilidade é de fontes. Atualizações do SDK, Windows e ferramentas e timestamps do PE podem alterar hashes de saída.

## Construção e operação interna

Em um checkout limpo na raiz, use um ambiente Windows x64 descartável com PowerShell 7, Git, Python 3, Visual Studio com MSVC x64, MSBuild e Windows SDK, SDK .NET 10 conforme global.json e acesso inicial a Git e NuGet. Não use os scripts de laboratório na máquina do proprietário.

```powershell
git submodule sync --recursive
git submodule update --init --recursive
python engines/upstream/verify.py
./engines/upstream/build.ps1 -Engine Both
dotnet run --project engines/upstream/Managed -c Release --no-launch-profile
python engines/upstream/verify.py
```

Também são aceitos `-Engine Rufus` e `-Engine Schneegans`. Os caminhos de saída ficam em artifacts/engines, ignorados pelo Git. Não há download de executável pronto nem instalação como serviço. A geração XML opera offline após a restauração.

### Rufus

- O [build](../engines/upstream/build.ps1) clona localmente a árvore fixada para um diretório temporário exclusivo. Executa rufus.sln em Release x64 com a toolset instalada e copia o PE íntegro para `artifacts/engines/Rufus/rufus.exe`. O gerador de localização original produz embedded.loc. Os projetos de terceiros são compilados pela solução. Recursos pré-construídos de res permanecem originais.
- **Entrada operacional** — WinMain em src/rufus.c. Em laboratório isolado sem dispositivos físicos expostos, iniciar `./artifacts/engines/Rufus/rufus.exe -g`. O fluxo continua na interface própria do Rufus. A opção documentada -g evita o auxiliar de console. Argumentos documentados incluem -i para imagem, -l para localidade e -f para preferência de sistema de arquivos. Ver o texto de ajuda e getopt_long na fonte. Não há API de gravação em lote usada pelo Nexus. Não enviar cliques ou teclas.
- **Permissões e resultados** — o Rufus tem requisitos administrativos próprios e capacidade destrutiva. Não lançá-lo automaticamente. A saída do processo indica término, sem provar gravação ou boot. Usar log da própria aplicação, mensagens e estado do dispositivo. A automação de teste observa somente o processo que ela criou em Windows hospedado. A INI portátil com consultas desativadas fica no laboratório. Nenhuma elevação, seleção ou escrita foi adicionada ao aplicativo Nexus.
- **Ensaios** — o binário íntegro é verificado antes de compilar um segundo executável no clone descartável. Somente a cópia de teste troca a entrada para chamar TestHashes e funções de arquivo. As palavras vectors, images, records e wim pertencem exclusivamente ao teste. A integridade do PE de produção é conferida novamente. [Código dos testes](../engines/upstream/rufus-vectors.ps1).
- **Dependências dinâmicas** — o Windows fornece APIs de disco, instalação e segurança. A rede pode ser necessária para Fido, ferramentas de captura, imagens e módulos de boot de determinada versão. A existência de um arquivo dentro do PE não prova o boot ou a validade atual de uma assinatura.

### Schneegans

- A referência de projeto da WPF continua intacta. O alvo externo em vendor/Directory.Build.props e targets seleciona o net10.0 que o projeto já declara entre net8.0 e net11.0. Não houve edição do csproj original. O build independente gera `artifacts/engines/Schneegans/UnattendGenerator.dll`, arquivo deps.json e Newtonsoft.Json 13.0.4.
- O [consumidor](../engines/upstream/Managed/Program.cs) usa diretamente essas DLLs. A API pública é `new UnattendGenerator()`, seus catálogos, `Lookup<T>`, `Configuration`, `GenerateXml` e `UnattendGenerator.Serialize`. A entrada é um conjunto de modelos .NET tipados. A saída é XmlDocument ou bytes. Exemplo independente de WPF que só gera em memória no processo de teste, sem aplicar configurações no Windows.

```csharp
using Schneegans.Unattend;
var engine = new UnattendGenerator();
var settings = Configuration.Default with {
    PESettings = new DefaultPESettings(new InteractiveEditionSettings(), false, false),
    ExpressSettings = ExpressSettingsMode.Interactive,
    KeepSensitiveFiles = false
};
byte[] result = UnattendGenerator.Serialize(engine.GenerateXml(settings));
```

- **Segurança** — a configuração original contém padrões próprios, inclusive opções que alteram requisitos. Nunca aplicar Configuration.Default automaticamente em uma instalação. O teste do Example.Main oficial isola TEMP e apaga o único XML do exemplo. Os demais documentos ficam em memória. Não registrar conteúdo, segredos, chaves, senha obscurecida ou mensagens de exceção que revelem entradas. Capturar ConfigurationException e falhas de serialização, esquema e E/S. Nenhum privilégio administrativo é necessário para gerar. Executar scripts do XML é uma operação diferente e foi excluída.
- A presença de um XML bem formado com XSD interno não garante semântica de instalação, correção de scripts, segurança de parâmetros livres ou compatibilidade com uma edição. O caso de JSON truncado deve ser barrado antes de futura importação livre.

## Reaproveitamento e próxima integração

A WPF mantida em src/Nexus.Wpf usa UnattendEngine e Deployment para perfis, validações, edição e pós-processamento local. Essas escolhas diferem do exemplo upstream. A via independente não aplica esse filtro. BootEngine, BootStorage, BootSafety e MediaFiles preservam contratos e testes úteis de identidade, proteção e planejamento. O fluxo legado de criação em VHDX permanece restrito a ensaios. Nenhum desses serviços substitui o Rufus no novo componente. O leitor de engines/rufus-lab continua como laboratório histórico de outra revisão, sem participação no build v4.16. Manter o ponto de recuperação até existir um consumidor substituto validado.

Em eventual integração, escolher um único produtor do XML para cada operação. Fazer a revisão de privilégios, confirmação individual, identidade do destino, expiração, concorrência e recuperação antes de permitir escrita. Ver [proteções existentes](DISK_SAFETY.md). O aplicativo atual não dispõe de um canal de comandos privilegiados com o Rufus. Qualquer alteração futura no modelo de comunicação requer nova revisão de segurança e de licença. A etapa atual não ligou os motores entre si.

## Atualização de origem

Criar checkpoint do Nexus. Revisar o diff entre a revisão fixada e a próxima versão oficial, inclusive avisos, submódulos, documentação, recursos pré-compilados e dependências. No checkout do Nexus, fixar o submódulo no SHA escolhido em detached HEAD. Registrar a árvore com `git -C vendor/Rufus rev-parse HEAD^{tree}` e a contagem por `git ls-files` no submódulo. Repetir para o gerador. Atualizar gitlinks, lock.json, versão de assembly em vendor, asserções específicas de versão e recursos, testes e matrizes. Nunca usar atualização de branch flutuante no build. Comparar o exemplo original e revalidar todos os ensaios antes de promover. A CI usa tokens efêmeros com leitura, sem credenciais persistidas no checkout.

## Evidência de execução em 29/12/2026

[Windows CI 52553360807](https://github.com/Gustavoxzz/Nexus/actions/runs/52553360807) aprovado nos três jobs em [5b380cf](https://github.com/Gustavoxzz/Nexus/commit/5b380cfeaef876102184e6829ccb7f0389820bd9). As mudanças seguintes nesta entrega são documentais.

| Etapa | Resultado conferido |
|---|---|
| [Rufus](https://github.com/Gustavoxzz/Nexus/actions/runs/52553360807/job/162601223880) | 12 projetos em x64, 16 bibliotecas Windows verificadas, 68 RCDATA com conteúdo idêntico por SHA-256 e 3 DBX de origem vazios. Duas inicializações do PE com quatro modos básicos e saída normal. Zero dispositivos e depois um VHDX vazio, Start desabilitado nos dois casos. Nenhuma escrita no VHDX pelo Rufus |
| Laboratório nativo | Quatro grupos aprovados. 16 vetores TestHashes, 5 checagens ISO incluindo duas negativas, 7 verificações de imagem bruta ou compactada, 11 registros de boot escritos e reconhecidos em arquivo, escrita e releitura de arquivo, cancelamento e handle inválido. WIM de dados dividido em uma parte SWM legível pelo DISM. O ensaio não cobre múltiplas partes nem uma instalação |
| [Schneegans](https://github.com/Gustavoxzz/Nexus/actions/runs/52553360807/job/162601223399) | 260 verificações diretas aprovadas, zero falhas. Exemplo upstream idêntico em bytes. Testes da saída em sete passes, 73 entradas principais, todas as 60 remoções e 13 edições, modos de conta, fases de script e variantes de WinPE. Uma limitação observada com StartPins, anotada separadamente |
| [Regressão Nexus](https://github.com/Gustavoxzz/Nexus/actions/runs/52553360807/job/162601223761) | Release win-x64 com avisos tratados como erros. 342 WPF, 1 atualizador online, 45 núcleo e 4 UI legada. **392 aprovados, 0 falhas, 0 ignorados**. Os 65 casos de Engine140Tests repetidos no job da DLL já integram os 342 |
| Outros ensaios Nexus | VHDX descartáveis GPT e MBR com FAT32, WIM sintético acima de 4 GiB, fila simulada sem instalação, análise de dependências NuGet e download verificado da v1.3.0. Esses testes do código anterior não contam como gravação do Rufus nem como instalação do Windows |

### Identificação das saídas efêmeras

SHA-256 do PE original do Rufus e da DLL no run citado, preservados para rastreio. As saídas não foram oferecidas para download.

| Arquivo | SHA-256 |
|---|---|
| rufus.exe | `E708816AB47739E2FF337AB174DDD031B365F624E0EDF260EC6EBAEB248D760C` |
| UnattendGenerator.dll | `4688C2859AEC42C59FA0887CD466A1BFAC02D728100554EA7DA047A218D4AE8C` |
| Newtonsoft.Json.dll | `A28C251DFE36D881E9E2462E171441B8B0EC156FE3F452602C9149B1B9EFE05B` |

### Divergências resolvidas no laboratório

- Os [primeiros ensaios](https://github.com/Gustavoxzz/Nexus/actions/runs/52549734131) tratavam toda entrada RCDATA do script como recurso não vazio. O compilador omite arquivos vazios. A verificação passou a exigir exatamente os três DBX vazios conhecidos e os 68 conteúdos restantes.
- A [segunda execução](https://github.com/Gustavoxzz/Nexus/actions/runs/52550837574) revelou a diferença entre 36 arquivos de recurso e 35 declarações no csproj, além da necessidade de respeitar maiúsculas e minúsculas de caminhos Joliet e Rock Ridge.
- Na [terceira execução](https://github.com/Gustavoxzz/Nexus/actions/runs/52551676515), o teste online informou GitHub indisponível. O cliente foi mantido intacto e voltou a passar. O teste de JSON revelou a aceitação do documento truncado. Há teste negativo de token inválido e observação explícita do caso truncado, sem ocultar essa limitação.
- O [teste nativo expandido](https://github.com/Gustavoxzz/Nexus/actions/runs/52552309742) falhou por violação de acesso na variante de teste. Dividimos os casos por processo e inicializamos localização e progresso para a rotina WIM. Os quatro grupos passaram. Não houve rastreador de pilha que permita atribuir a causa exata ao código original. O PE íntegro teve inicialização independente.
