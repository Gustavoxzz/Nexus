# Instalar, atualizar e remover o Nexus

Use uma conta autorizada em [Releases](https://github.com/Gustavoxzz/Nexus/releases). Verifique o nome, a versão e o SHA-256 publicado antes de executar. O instalador e o aplicativo não são assinados digitalmente. Não desative o Defender ou o SmartScreen.

## Candidata 1.2.3

Nexus-Setup-1.2.3-x64.exe é a saída de CI para Windows x64 com .NET 10 incluído. O ensaio usa a 1.2.2 oficial, destino padrão C:\Nexus, atalhos, preservação de dados, reabertura e desinstalação. Encerre as sessões e restaure ajustes pendentes antes de remover o aplicativo. O desinstalador não desfaz mudanças externas. Não distribua artefatos de desenvolvimento.

## Instalação da 1.2.2

Para atualizar de uma versão instalada das séries 1.1.x ou 1.2.x, feche o Nexus e mantenha o destino atual.

1. Baixe Nexus-Setup-1.2.2-x64.exe e sua soma. Compare com `Get-FileHash .\Nexus-Setup-1.2.2-x64.exe -Algorithm SHA256`.
2. Encerre o Nexus após concluir as operações. Execute o instalador, revise a elevação e use C:\Nexus ou a pasta Nexus de Arquivos de Programas. Outras localizações são bloqueadas para evitar binários elevados em caminhos graváveis. Uma pasta ocupada por outra instalação ou com permissões inadequadas será rejeitada.
3. Use o atalho **Nexus** na área de trabalho ou no Menu Iniciar. O .NET 10 para Windows x64 está incluído. O instalador não instala drivers. Execute como usuário comum.

A versão 1.0.0 distribuída em ZIP era portátil. Feche-a e guarde a pasta original separadamente. Se ela ocupa C:\Nexus, mova a pasta portátil fechada ou escolha Arquivos de Programas. Não misture DLLs. Faça cópia de %APPDATA%\Nexus\Wpf antes da atualização. O perfil, os favoritos e o histórico permanecem fora da pasta de instalação. Backups DPAPI exigem o perfil do Windows correspondente.

## Configurações de atualização

Abra **Windows → Atualizações**. A alternativa manual é acessar Releases no GitHub pelo navegador, comparar as versões, conferir a soma e executar o instalador. A versão 1.0 não possui atualizador. Em versões instaladas, escolha o mesmo diretório. Se ocorrer falha, confirme a versão em Sobre e mantenha o instalador anterior e sua cópia de dados para recuperação. Não há garantia de recuperação após queda de energia.

Para a consulta integrada opcional, crie no GitHub um token de acesso refinado com validade curta para **somente Gustavoxzz/Nexus**, permissão **Contents — Read-only** e metadados mínimos. No Gerenciador de Credenciais do Windows, adicione uma credencial genérica com endereço **Nexus/Gustavoxzz/Nexus**, usuário do GitHub e o token no campo de senha. Não envie o token a ninguém. Remova a credencial e revogue o token ao deixar de usar. Outros programas executados com sua identidade também podem acessar o cofre. A consulta ao iniciar é opcional e vem desligada.

O Nexus consulta o endpoint oficial latest, aceita somente tags estáveis vX.Y.Z e exige um único EXE x64 esperado na release mais nova. Revalida versão, identidade e digest antes do download. O redirecionamento para armazenamento autorizado não recebe a credencial. O download e a instalação têm confirmações distintas. O usuário pode cancelar o download. O Nexus valida tamanho, SHA-256 e estado de assinatura antes de abrir o instalador. Um instalador sem assinatura exige ciência explícita. O Windows pode impedir a execução. O resultado é conferido na próxima abertura. O ensaio 1.2.1 → 1.2.2 instala o EXE anterior após conferir a soma e aplica o novo instalador. O teste de ponta a ponta pelo cliente com Credential Manager depende de uma sessão comum autorizada. Se a transferência for interrompida, faça novo download completo. Não são reutilizados fragmentos.

## Desinstalação

Em Aplicativos instalados escolha Nexus e Desinstalar. O desinstalador remove os arquivos registrados e atalhos. Preserva o perfil do usuário e arquivos de terceiros. Antes de remover o Nexus, revise o histórico e restaure ajustes que desejar desfazer. Desinstalar não desfaz alterações anteriores no Windows.
