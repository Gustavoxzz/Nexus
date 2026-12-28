# Instalar, atualizar e remover o Nexus

Acesse [Releases](https://github.com/Gustavoxzz/Nexus/releases). Verifique o nome, a versão e o SHA-256 publicado antes de executar. O instalador e o aplicativo não são assinados digitalmente. Não desative o Defender ou o SmartScreen.

## Foundation & Quality Update

Nexus-Setup-1.3.0-x64.exe é o instalador para Windows x64 com .NET 10 incluído. O ensaio usa a 1.2.4 oficial, destino padrão C:\Nexus, atalhos, preservação de dados, reabertura e desinstalação. Encerre as sessões e restaure ajustes pendentes antes de remover o aplicativo. O desinstalador não desfaz mudanças externas. Não distribua artefatos de desenvolvimento.

## Instalação da 1.3.0

Para atualizar de uma versão instalada das séries 1.1.x ou 1.2.x, feche o Nexus e mantenha o destino atual.

1. Baixe Nexus-Setup-1.3.0-x64.exe e sua soma. Compare com `Get-FileHash .\Nexus-Setup-1.3.0-x64.exe -Algorithm SHA256`.
2. Encerre o Nexus após concluir as operações. Execute o instalador, revise a elevação e use C:\Nexus ou a pasta Nexus de Arquivos de Programas. Outras localizações são bloqueadas para evitar binários elevados em caminhos graváveis. Uma pasta ocupada por outra instalação ou com permissões inadequadas será rejeitada.
3. Use o atalho **Nexus** na área de trabalho ou no Menu Iniciar. O .NET 10 para Windows x64 está incluído. O instalador não instala drivers. Execute como usuário comum.

A versão 1.0.0 distribuída em ZIP era portátil. Feche-a e guarde a pasta original separadamente. Se ela ocupa C:\Nexus, mova a pasta portátil fechada ou escolha Arquivos de Programas. Não misture DLLs. Faça cópia de %APPDATA%\Nexus\Wpf antes da atualização. O perfil, os favoritos e o histórico permanecem fora da pasta de instalação. Backups DPAPI exigem o perfil do Windows correspondente.

## Configurações de atualização

Abra **Windows → Atualizações**. A alternativa manual é acessar Releases no GitHub pelo navegador, comparar as versões, conferir a soma e executar o instalador. A versão 1.0 não possui atualizador. Em versões instaladas, escolha o mesmo diretório. Se ocorrer falha, confirme a versão em Sobre e mantenha o instalador anterior e sua cópia de dados para recuperação. Não há garantia de recuperação após queda de energia.

Na versão 1.3.0 use **Windows → Atualizações** sem login. Veja [origem, integridade, exclusão da credencial antiga e recuperação](UPDATER.md).

## Desinstalação

Em Aplicativos instalados escolha Nexus e Desinstalar. O desinstalador remove os arquivos registrados e atalhos. Preserva o perfil do usuário e arquivos de terceiros. Antes de remover o Nexus, revise o histórico e restaure ajustes que desejar desfazer. Desinstalar não desfaz alterações anteriores no Windows.
