# Atualizações privadas do Nexus

## Primeiro acesso

1. Se a versão anterior não consegue atualizar, use o [EXE oficial da 1.2.4](https://github.com/Gustavoxzz/Nexus/releases/download/v1.2.4/Nexus-Setup-1.2.4-x64.exe) com uma conta autorizada. Confira a soma usando o [guia de instalação](INSTALLATION.md). Feche o Nexus e mantenha a pasta da versão anterior.
2. Abra o Nexus normalmente. Em **Windows → Atualizações**, selecione **Configurar autenticação**. O acesso do navegador é independente da credencial usada pelo aplicativo.
3. Use um token refinado de uma conta autorizada, com validade curta, acesso apenas a **Gustavoxzz/Nexus** e **Contents → Read-only**. A criação inicial ou renovação do token é feita pelo titular no GitHub. Não conceda escrita. Se já há credencial compatível, tente **Verificar atualizações** primeiro.
4. Cole o token no campo mascarado e selecione **Validar e salvar**. A consulta deve confirmar a release antes de substituir o registro genérico `Nexus/Gustavoxzz/Nexus` no Gerenciador de Credenciais do Windows. A credencial pertence ao perfil atual. Outros programas com a mesma identidade também podem acessar o cofre.
5. A consulta ao iniciar é opcional. O download e a instalação sempre exigem confirmação. Para retirar o acesso, remova a credencial no Nexus e revogue o token na conta GitHub.

## Instalar uma atualização

Use **Verificar atualizações**. Compare versão, data, tamanho e notas. **Baixar e instalar** é habilitado para uma versão estável superior. Use uma sessão comum, encerre sessões Boost, cargas, integrações de iluminação e overlay. Salve o trabalho. O Nexus não encerra outros processos para atualizar.

O programa repete a consulta a `releases/latest`, valida o nome e a origem do único instalador x64, baixa pelo ID do ativo e não envia o token ao armazenamento redirecionado. A barra acompanha os bytes recebidos. O cliente confere tamanho e SHA-256 informado pela API, relê o arquivo sob bloqueio de escrita e verifica Authenticode. A soma confirma a integridade do ativo e não substitui uma assinatura. O instalador 1.2.4 não possui assinatura digital. Não desative proteções do Windows.

Cancele durante a transferência ou recuse a segunda confirmação. O download descartado não é retomado. Ao confirmar, o Nexus registra a versão esperada, fecha a janela e libera o bloqueio de instância antes da elevação do instalador. Confirme a versão ao reabrir. Se cancelar o UAC ou o instalador, a nova versão não será confirmada.

## Diagnóstico

| Sintoma | Ação |
| --- | --- |
| Credencial ausente ou incompatível | Confira a conta Windows e use Configurar autenticação. |
| 401 | Renove um token inválido, expirado ou revogado. |
| 403 ou 429 | Verifique permissões, SSO e limites antes de repetir. |
| 404 | Confira leitura do repositório privado, release estável e ativo. O GitHub pode ocultar recursos privados. |
| Erro de rede | Verifique rede, proxy e acesso autorizado a api.github.com e ao armazenamento de releases. |
| SHA divergente ou arquivo incompleto | Não execute o arquivo. Faça uma nova consulta. |
| Navegador não abre ou pede acesso | Confira o navegador padrão e entre com a conta GitHub autorizada. Use https://github.com/Gustavoxzz/Nexus/releases/latest. |

**Copiar diagnóstico** inclui as versões, elevação, status e progresso. Não cole tokens, endereços temporários assinados ou dados do cofre em chamados.

## Testes

O CI usa o cliente HTTP do Nexus com uma credencial temporária do Actions limitada à leitura. O teste online fica separado dos testes locais, que podem ser executados com `dotnet test tests/Nexus.Wpf.Tests/Nexus.Wpf.Tests.csproj -c Release --filter "FullyQualifiedName!~PrivateReleaseOnline"`. O teste de cofre cria e remove um registro descartável separado. O ensaio de instalação usa o instalador oficial anterior, com SHA fixado, em Windows descartável. Esses testes não validam a conta pessoal, o navegador padrão ou o aceite interativo do UAC do proprietário.

O [CI da 1.2.4](https://github.com/Gustavoxzz/Nexus/actions/runs/51606320663) confirmou a consulta privada pelo Nexus e o download do EXE 1.2.3 com SHA-256 `fd2dd1c3c45c693212af32e1d78e38221980656a512e369a4c79c571c3a42a9e`. Esse arquivo foi usado na atualização para 1.2.4.
