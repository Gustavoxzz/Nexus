# Desenvolvimento do Nexus

- Leia [estado e retomada](docs/PROJECT_STATUS.md), [prioridades](docs/ROADMAP.md) e o histórico da branch antes de editar. Confira também arquivos locais, branches remotas e logs do Actions do SHA em questão.
- Continue em `feat/wpf-reset-v017`. A base é ResetExplode v0.17, em C#, WPF e .NET 10 LTS para Windows x64. Preserve o namespace histórico para a ligação com o XAML. A branch de segurança é `backup/avalonia-v0.2.0-alpha.1`. Não desenvolva a implementação Avalonia nem refaça a importação.
- Estabilize a Alpha antes de expandir o produto. Fase 2, Windows x86 e Linux estão adiados. Evite mudanças de interface sem justificativa funcional.
- Trate falta de evidência, leituras inválidas ou incompletas e associações ambíguas como indisponíveis ou inconclusivas. Separe estimativas, catálogos, dados externos e medições locais.
- Inicie com privilégios do usuário. Exija prévia, consentimento específico, proteção contra sobrescrita e recuperação antes de operações sensíveis. Preserve backups pendentes em caso de erro. Não desative proteções do Windows, não versione segredos e não acesse dados de instalações ResetExplode.
- No desenvolvimento e no CI não execute cargas intensas, testes destrutivos, instalações de drivers ou alterações privilegiadas. Use testes de lógica, arquivos temporários e navegação sem acionar operações. Registre o que exige hardware físico.
- O fluxo de entrega é [wpf-ci.yml](.github/workflows/wpf-ci.yml). Restaure, compile Release, teste `tests/Nexus.Wpf.Tests`, publique `src/Nexus.Wpf` self-contained para win-x64 e valide o ZIP extraído no runner Windows. Confira logs, soma SHA-256 e artefato da mesma revisão. Não aprove pela prévia ou por um workflow legado.
- Preserve as licenças, créditos e fontes. Não inclua drivers, SDKs ou bibliotecas sem permissão de redistribuição confirmada. Não altere o repositório original.
- Faça commits incrementais, atualize o estado e o changelog, publique a branch sem force push. O artefato de teste é privado. Qualquer release, declaração de estabilidade ou mudança da branch principal requer autorização do proprietário.
