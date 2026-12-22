# Origem do Nexus WPF

Base definitiva: ResetExplode v0.17, obtida do ZIP anexado (`SHA-256 514ea201312d6c7412d7281b7159c16b800b8cbbe15a86f11093aaab4c8c68ac`), correspondente ao commit `d5df989fac07141c17aaa3262bddab2ac196cd29` do repositório oficial. A versão v0.16 foi compilada como etapa anterior e suas adaptações compatíveis foram mantidas no merge. Licença MIT e copyright originais: `LICENSE`.

Todos os arquivos C# e XAML de v0.17 foram importados. A marca original não é usada na interface. Pacotes binários de drivers não foram incluídos: a referência afirma que não fazem parte da licença MIT, e a redistribuição e autenticidade exigem verificação separada. O código para diagnóstico e integração foi preservado.

O Nexus WPF usa .NET 10 LTS, conforme escolha do usuário, e armazenamento próprio. A versão Avalonia está na branch `backup/avalonia-v0.2.0-alpha.1`. A comparação da árvore do commit original encontrou os 67 caminhos C# e XAML na base adaptada, além de `MainWindow.About.cs` e `TrustedPublisher.cs`. O hash do ZIP é o registro da importação anterior. Veja [validação e pendências](../../docs/PROJECT_STATUS.md).
