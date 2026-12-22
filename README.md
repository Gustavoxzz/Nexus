# Nexus

Aplicativo desktop de observação e diagnóstico local para Windows e Linux. **Protótipo não lançado; as Fases 0 e 1 estão incompletas e não há instaladores de release.** Consulte [estado e limitações](docs/STATUS.md) antes de usá-lo.

O protótipo apresenta inventário parcial por WMI ou procfs/sysfs, CPU e memória, temperaturas Linux hwmon e telemetria GPU/VRAM em drivers Linux que expõem os arquivos correspondentes. Quando uma leitura não está disponível, isso é mostrado explicitamente. A coleta não instala drivers e a interface não solicita elevação. Perfis selecionam orientações, sem aplicar alterações no sistema.

Preferências e amostras agregadas são armazenadas em SQLite no diretório de dados do usuário, com intervalo e retenção limitados; backup manual seleciona arquivo novo. Exportações JSON/HTML omitem identificadores diretos, restringem o SO à família e incluem amostras sem nomes de dispositivos; contagens, valores e horários ainda podem identificar indiretamente um equipamento. Os nomes locais dos sensores favoritos e alertas são guardados nas preferências e no backup. Revise o relatório antes de compartilhar.

## Desenvolvimento

Com SDK .NET 10: `dotnet restore tests/Nexus.Tests/Nexus.Tests.csproj`, `dotnet test tests/Nexus.Tests/Nexus.Tests.csproj -c Release`, `dotnet test tests/Nexus.UiTests/Nexus.UiTests.csproj -c Release` e `dotnet run --project src/Nexus.App/Nexus.App.csproj`. Em Linux são necessárias bibliotecas gráficas e uma sessão compatível com Avalonia. O CI executa builds em Windows e Ubuntu; compilar não equivale a validar hardware, instalador ou acessibilidade.
