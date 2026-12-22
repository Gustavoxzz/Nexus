# Nexus

Aplicativo desktop para observação e diagnóstico local. **Protótipo inicial; não é uma release nem atende ainda à Fase 1 completa.** O app usa .NET 10 e Avalonia; não requer elevação. Implementa leitura inicial de uso total de CPU e memória física, informações básicas do SO, diagnóstico limitado e exportação JSON/HTML. GPU, temperaturas, SMART, inventário completo, persistência, idiomas e instaladores ainda não foram implementados.

## Desenvolvimento

Instale o SDK .NET 10 apropriado. `dotnet restore tests/Nexus.Tests/Nexus.Tests.csproj`, `dotnet test tests/Nexus.Tests/Nexus.Tests.csproj -c Release`, `dotnet run --project src/Nexus.App/Nexus.App.csproj`. Em Linux são necessárias bibliotecas gráficas e uma sessão compatível com Avalonia. Veja [status](docs/STATUS.md) e [arquitetura](docs/ARCHITECTURE.md).

A exportação exclui explicitamente hostname, usuário, caminhos, IP e números de série, mas pode conter descrição do SO e informações de hardware; revise antes de compartilhar. Esta versão não aplica otimizações nem realiza testes de carga.
