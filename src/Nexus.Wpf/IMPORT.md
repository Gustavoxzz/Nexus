# Base WPF em migração

Base definitiva: ResetExplode v0.17, obtida do ZIP anexado (`SHA-256 514ea201312d6c7412d7281b7159c16b800b8cbbE15a86f11093aaab4c8c68ac`), correspondente ao commit `d5df989fac07141c17aaa3262bddab2ac196cd29` do repositório oficial. A versão v0.16 foi compilada como etapa anterior e suas adaptações compatíveis foram mantidas no merge. Licença MIT e copyright originais: `LICENSE`.

Todos os arquivos C# e XAML de v0.17 foram importados. A marca original não é usada na interface. Pacotes binários de drivers não foram incluídos: a referência afirma que não fazem parte da licença MIT, e a redistribuição e autenticidade exigem verificação separada. O código para diagnóstico e integração foi preservado.

O Nexus WPF usa .NET 10 LTS, conforme escolha do usuário, e armazenamento próprio. A versão Avalonia está na branch `backup/avalonia-v0.2.0-alpha.1`. O aplicativo adaptado ainda requer compilação, testes e revisão de segurança antes da distribuição.
