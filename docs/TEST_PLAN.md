# Plano de validação

O CI executa testes de parsing, diagnóstico, retenção e reabertura SQLite, exportação e navegação headless em Windows e Ubuntu; compila os três RIDs e verifica vulnerabilidades NuGet conhecidas. Há um job separado para testar em processo Windows x86, cuja execução precisa ser conferida no commit correspondente.

No commit `71ef506`, o CI Windows/Ubuntu e os três builds passaram. O teste de interface usa Avalonia Headless e não comprova aparência, acessibilidade ou fluxo real do seletor de arquivos. O teste manual da rodada anterior abriu apenas o protótipo antigo em Windows x64; a versão atual não foi instalada nem validada visualmente em hardware. Devem ser testados exportação e backup end-to-end, falhas de permissão, hardware real variado mediante autorização, arquitetura de binários, instalação/desinstalação e os três pacotes.
