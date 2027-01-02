# Nexus 1.4.0 · compilação privada para homologação

Não distribuir o EXE ou o componente separado. A versão estável 1.3.0 permanece Latest. Não há assinatura digital do proprietário. Use uma VM Windows x64 descartável com instantâneo inicial. Não use discos físicos compartilhados, chaves ou senhas reais. O script não instala o Nexus, não altera drivers e não usa DiskPart.

## Preparação

Use PowerShell 7.4 ou posterior x64, Git, Python 3.11 ou posterior disponível como `python`, .NET SDK 10.0.405 x64, Visual Studio Build Tools 2022 com MSVC x64 e Windows SDK com DXC. Reserve espaço para cópias dos fontes, cache NuGet e publicação. O teste usa Inno Setup 6.7.1. Há duas alternativas.

- Aponte `-InnoDirectory` para a pasta confiável com ISCC.exe e license.txt.
- Use `-PortableInno` para baixar a versão oficial verificada pelo SHA-256 e extrair a ferramenta em modo portátil na pasta privada. Esse parâmetro executa o extrator do Inno.

O script usa o commit do produto `e0b2030307de477143ed77e5ecf4434feb127e69`. Ele consulta o histórico das cópias em `C:\Nexus-Upstream\rufus` e `C:\Nexus-Upstream\unattend-generator` e faz checkout em pastas novas. Pode usar os submódulos de um clone do Nexus e as origens oficiais se faltarem objetos. Não troca a branch dos clones originais. A restauração do NuGet e as consultas às fontes podem precisar de internet.

## Compilar

Salve o script e o arquivo .sha256 na mesma pasta. No PowerShell, confira também o hash divulgado pelo proprietário em canal independente. O arquivo de verificação por si só não autentica a origem.

```powershell
$script = (Resolve-Path .\Build-NexusPreview.ps1).Path
$expected = ((Get-Content -Raw "$script.sha256") -split '\s+')[0]
if ((Get-FileHash $script -Algorithm SHA256).Hash -ne $expected) { throw 'Script divergente' }
pwsh -NoProfile -File .\Build-NexusPreview.ps1 -PortableInno -OwnerCopy
```

Se já tiver as ferramentas instaladas e o clone, uma alternativa é executar a partir da raiz do Nexus.

```powershell
pwsh -NoProfile -File .\tools\Build-NexusPreview.ps1 -Nexus $PWD.Path -UpstreamRoot C:\Nexus-Upstream -OwnerCopy -InnoDirectory 'C:\Program Files (x86)\Inno Setup 6'
```

Com `-OwnerCopy`, o script cria a pasta `C:\Nexus-Builds` e confere uma cópia do instalador e da soma. Reserve os arquivos de uma compilação anterior em outra pasta antes de repetir. A opção não sobrescreve esses arquivos. O Inno identifica a versão como 1.4.0-preview. O aplicativo continua na versão interna 1.4.0.

~~~text
C:\Nexus-Builds\Nexus-Setup-1.4.0-preview-x64.exe
C:\Nexus-Builds\Nexus-Setup-1.4.0-preview-x64.exe.sha256
~~~

O resultado completo fica em uma pasta nova de `%LOCALAPPDATA%\NexusBuilds\preview-...\private`. Dentro dela ficam o EXE, a soma, o SBOM, o manifesto build.json e o diretório separado Nexus Engines. O ZIP produzido pela verificação interna do projeto fica na árvore de trabalho e não é uma forma de instalação. O horário, os diretórios e os hashes do componente nativo podem mudar o hash final entre compilações. Use a soma do seu próprio EXE.

## Conferir e instalar somente na VM

Para testar apenas o Nexus e o Autounattend, o EXE basta. Para provisionar o Rufus na mesma VM de uso privado, siga a verificação abaixo. Os arquivos nativos dependem desta compilação e não acompanham o EXE. Não use cópias de outra origem.

No PowerShell da VM, entre na pasta `private` que o script informou. Não aceite substituir uma versão existente do componente. A compilação local procura o par exato em LocalAppData do usuário que executará o Nexus.

```powershell
$exe = '.\Nexus-Setup-1.4.0-preview-x64.exe'
$record = Get-Content -Raw .\build.json | ConvertFrom-Json
if ((Get-FileHash $exe).Hash -ne $record.installer -or
    (Get-FileHash $exe).Hash -ne ((Get-Content -Raw "$exe.sha256") -split '\s+')[0]) { throw 'EXE divergente' }
$folder = 'Nexus Engines\Rufus-4.16.2445'
$dest = Join-Path $env:LOCALAPPDATA $folder
if (Test-Path -LiteralPath $dest) { throw 'Use uma VM limpa ou restaure o instantâneo inicial' }
if ((Get-FileHash "$folder\Nexus.Rufus.exe").Hash -ne $record.engine -or
    (Get-FileHash "$folder\embedded.loc").Hash -ne $record.locale) { throw 'Motor divergente' }
New-Item -ItemType Directory -Path (Split-Path $dest) -Force | Out-Null
Copy-Item -LiteralPath $folder -Destination $dest -Recurse
```

Após verificar o conteúdo e a procedência, abra o EXE na VM e confirme a instalação em `C:\Nexus`. Não desative o SmartScreen ou outras proteções. Se uma política impedir a execução, registre o bloqueio. Os atalhos esperados ficam na área de trabalho e no Menu Iniciar. O componente manual fica separado da desinstalação. Para limpar todo o ensaio, restaure o instantâneo da VM.

Os logs do aplicativo ficam em %LOCALAPPDATA%\Nexus\Logs. Para coletar um log do Inno, ao iniciar manualmente a instalação na VM use a opção /LOG com um caminho novo. Revise os registros antes de compartilhar.

## Roteiro de testes

1. Abra o Nexus com a rede desligada. Em Windows Deployment, gere uma prévia do perfil Personalizado sem credenciais. Exporte o XML em arquivo novo e valide o resultado no Windows SIM da edição selecionada, quando disponível.
2. Nas opções pesquisáveis, alterne o modo completo de cores. Confira o script SetColorTheme e as preferências de aplicativos e sistema. A remoção do Game Assist só se aplica à versão exata 10.0.27902.1000 do catálogo, sem homologação de boot.
3. No Boot Creator, use uma ISO original x64 obtida da Microsoft. Obtenha o SHA-256 correspondente ao idioma e à edição de fonte independente. Preencha o campo antes de clicar em inspecionar. Troque um dígito e confirme a recusa. Confira novamente com o digest correto, EFI, BOOTMGR e o contêiner Windows. O digest informado não constitui validação de assinatura. Não execute scripts da ISO em análise.
4. Para cópia DD, selecione somente uma IMG de teste comum em disco virtual e um arquivo IMG novo. Compare ambas com Get-FileHash. Teste cancelamento e recusa de sobrescrita. Não use USB.
5. A compilação local não aceita extração de uma ISO arbitrária. O fluxo de montagem ISO com XML pertence ao CI descartável e usa uma imagem sintética específica. Não configure variáveis do runner manualmente.
6. Para homologar o Setup real, siga o [roteiro de VM](DEPLOYMENT.md) com mídia oficial, VM sem passagem de hardware e disco virtual novo. O teste de Secure Boot precisa da cadeia de inicialização oficial assinada. Registre separadamente boot, Setup, OOBE, primeiro login e efeitos das configurações. Evite publicar XML ou logs com dados sensíveis.
7. Teste a atualização da 1.3.0 em outro instantâneo. Compare configurações, favoritos e histórico antes e depois. A consulta pública deve continuar apontando à versão estável existente. Desinstale e confira a preservação dos dados.
