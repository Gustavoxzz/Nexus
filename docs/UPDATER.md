# Atualização pública a partir do Nexus 1.3.0

Em **Windows → Atualizações**, use **Verificar atualizações**. O Nexus consulta a [última versão estável](https://github.com/Gustavoxzz/Nexus/releases/latest) com HTTPS sem autenticação. O botão de release abre esse endereço no navegador padrão. A consulta opcional ao iniciar não autoriza instalação.

1. Confira versão instalada, versão publicada, data, notas e tamanho. Salve seu trabalho. Para instalar, use o Nexus sem elevação, conclua operações e sessões Boost e desligue overlay e iluminação.
2. Escolha **Baixar e instalar** e autorize o download. É possível cancelar. A consulta é repetida para evitar trocar o arquivo entre prévia e transferência. O cliente exige release estável oficial, versão maior, arquivo x64 correspondente, tamanho e SHA-256 da API. Só segue redirecionamentos HTTPS de entrega autorizados.
3. Revise a assinatura e confirme separadamente a saída. O arquivo conferido fica protegido contra escrita até a abertura do instalador. O Inno Setup pede elevação, atualiza a pasta e solicita reabertura. Na inicialização o Nexus compara a versão executada com a pretendida.

A 1.3.0 não tem assinatura digital. A soma detecta corrupção, mas não protege contra comprometimento da própria conta de publicação. Não ignore bloqueios do Windows. Em caso de cancelamento do UAC, reabra manualmente. Download interrompido exige nova transferência. Para 403 ou 429 aguarde a renovação do limite de consultas. Em caso de erro, copie o diagnóstico e revise dados pessoais antes de compartilhar. Uma falha de rede deixa a consulta inconclusiva.

## Migração

A 1.2.4 foi distribuída com o fluxo privado. Se ela pedir token, [instale o EXE oficial uma vez](INSTALLATION.md) sobre a pasta anterior. A 1.3.0 não lê a credencial antiga. A opção de exclusão pede confirmação e só remove a entrada local do perfil atual. Revogue também o token antigo no GitHub se não houver outro uso.

O teste online usa o cliente de produção e o arquivo real disponível antes da publicação. A navegação no aplicativo instalado e o ensaio de upgrade por instalador são verificações separadas. Ainda é necessário testar o aceite interativo de uma versão pública posterior em Windows cliente.
