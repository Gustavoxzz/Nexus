# Nexus 1.3.0 — Foundation & Quality Update

Criado e desenvolvido por Gustavo Stelzer.

- Atualizador público sem token. Quem usa a 1.2.4 e recebe pedido de login pode baixar este EXE uma vez e instalar sobre a versão anterior.
- Game Boost no menu lateral, preferências por jogo, DNS IPv4 restrito e histórico de restauração.
- Planos personalizados por GUID, confirmação do plano ativo, nova tentativa de RAM e reanálise de temporários.
- FPS por cadeia de apresentação e shader DXR pré-compilado. Removidas previsões de FPS e calculadora de gargalo.

## Instalação

Baixe **Nexus-Setup-1.3.0-x64.exe** e a soma. Confira com `Get-FileHash .\Nexus-Setup-1.3.0-x64.exe -Algorithm SHA256`. Feche o Nexus, mantenha a pasta anterior e execute o instalador. Windows x64, .NET 10 incluído, destino padrão `C:\Nexus`. Instalador sem assinatura digital. Mantenha as proteções do Windows ativas.

SHA-256 `fc5e307fc5a4a3677d9693ca0e5c8bf583fd17e02598ee032cf81c806963b2ad`

## Evidências e limites

[CI Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/52288234757) · `34340be` · 246 testes aprovados, zero falhas e zero ignorados. Consulta e transferência anônimas, instalação, atualização da 1.2.4, reabertura automática e desinstalação no runner.

A medição de Present não garante equivalência com FPS exibido. Faltam ensaios físicos em Siege, RTX, Intel UHD 630 e PawnIO, além de ajustes efetivos de energia, rede e jogos. Preferências dependem de suporte do Windows, do driver e do jogo. HAGS usa a tela do Windows. Sem perfil Unreal confirmado.

[Auditoria](https://github.com/Gustavoxzz/Nexus/blob/main/docs/AUDIT_1.3.0.md) · [Atualizador](https://github.com/Gustavoxzz/Nexus/blob/main/docs/UPDATER.md) · [Licenças](https://github.com/Gustavoxzz/Nexus/blob/main/docs/THIRD_PARTY_NOTICES.md)
