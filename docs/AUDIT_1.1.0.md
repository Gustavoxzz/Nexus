# Auditoria de continuidade · 1.1.0

A revisão combinou comparação de commits, inspeção de caminhos sensíveis, testes de regressão, simulações de provedores e automação da distribuição em Windows isolado. Não incluiu um ensaio de longa duração nem uma medição comparativa de CPU, memória ou FPS. O [inventário de controles](CONTROL_AUDIT.md) cobre as páginas da base, sem afirmar que todos os botões foram executados.

## Linha de base

A tag v1.0.0 continua em 6d9ec73. Seu [CI](https://github.com/Gustavoxzz/Nexus/actions/runs/51194783441) aprovou 51 testes WPF, 45 do núcleo e quatro de UI legada. A main avançou com README, roadmap e Sobre até febc59d. A correção de processos e relatórios 6b6510e ficou na branch de desenvolvimento com [102 testes](https://github.com/Gustavoxzz/Nexus/actions/runs/51195556703). A integração preservou a apresentação mais recente da main e trouxe ambas as linhas de trabalho. A implementação Avalonia permanece arquivada.

## Achados e ações

| Prioridade | Achado | Tratamento |
| --- | --- | --- |
| Alta | Fechamento por nome de processo podia atingir outro processo ou sessão | Seleção explícita, conferência de sessão, PID, instante de criação e nome, solicitação sem encerramento forçado |
| Alta | Redução global dos conjuntos de trabalho e purga de memória em espera | Removidas por interferirem em aplicativos alheios à seleção e por falta de benefício medido |
| Alta | WinGet por alias de usuário em uma sessão elevada e instalação pré-selecionada | Catálogo validado, execução sem elevação e nenhuma seleção inicial |
| Alta | Instalação sob a raiz do volume em pasta gravável ou redirecionada | Destinos limitados, proprietário e permissões conferidos, ACL protegida, bloqueio de links e pastas ocupadas |
| Média | A desinstalação podia deixar uma pasta vazia e bloquear reinstalações | Remoção somente se vazia e reutilização sujeita a ACL |
| Média | Relatórios e disco podiam receber leituras posteriores à coleta | Cópias independentes de cada amostra e descarte de leituras atrasadas |
| Média | Listagem de processos bloqueava a interface e mantinha objetos nativos | Consulta fora da UI, descarte de processos e rejeição de resultado obsoleto |
| Média | Múltiplas telas para software, desempenho e jogos | Reuso do catálogo e navegação para as ferramentas anteriores. A central cobre as novas ações, não todas as operações legadas |
| Média | Preferências inválidas e notificações tardias | Preservação dos arquivos danificados, validações da base, parada do temporizador ao fechar |
| Aberta | Compatibilidade de hardware, DPI e múltiplos monitores | Seguir roteiro físico. A captura compacta em uma VM não comprova todos os dispositivos |

O CI confere dependências transitivas NuGet, avisos e lista de binários bloqueados. O resultado corresponde à base de vulnerabilidades disponível na execução. Não houve adição de pacotes de terceiros. Não há redistribuição de drivers, SDK Corsair, NVML nem DXC nativo. O DXR continua indisponível.

## Cobertura e limites

- O laboratório abre o Nexus instalado, alterna temas, confere persistência, testa favoritos e busca, seleciona as páginas e abas, lê o inventário e verifica encerramento. A atualização usa o conteúdo portátil oficial da 1.0, conferido por SHA-256, em um instalador temporário criado só para o teste.
- A lógica de filtragem e mutação AppX é exercitada com objetos de teste e comandos substituídos. Falhas parciais, cancelamento, proteção da Store e componentes não autorizados, DPAPI, confirmação, simulação, backup e reversão são cobertos em isolamento. Não foram removidos aplicativos reais de terceiros.
- O cliente da API usa respostas controladas para testar autenticação, seleção de versões, redirecionamento e integridade. A atualização de uma versão instalada foi separada do teste do cliente da API. A atualização completa pela interface requer versão futura e uma conta autorizada.
- Não há evidência física nesta etapa para cargas térmicas, ajuste de GPU, drivers, recuperação em falhas de energia, integração com jogos, RGB ou periféricos. Não execute essas operações como teste rotineiro.

## Resultado da revisão 04d211e

O [GitHub Actions](https://github.com/Gustavoxzz/Nexus/actions/runs/51302156947) compilou em Release, publicou para win-x64 com o .NET 10 incluído e aprovou 133 testes, sendo 84 WPF, 45 do núcleo e 4 da interface legada. Nenhum falhou ou foi ignorado. A verificação de vulnerabilidades NuGet e a conferência dos arquivos e avisos legais passaram.

O runner Windows Server 2022 verificou os arquivos em `C:\Nexus`, as permissões, os atalhos da área de trabalho e do Menu Iniciar, a abertura e a navegação por 22 páginas e 8 abas da área Windows. O inventário real registrou 1.342 itens, nenhum elegível para remoção. O ensaio de atualização confirmou a substituição da DLL, a reabertura e o encerramento. A desinstalação preservou as preferências e um arquivo alheio ao Nexus. A cópia baixada do instalador confere com o SHA-256 das [notas](RELEASE_1.1.0.md).

O teste não instalou programas de terceiros pelo WinGet nem modificou a preferência real do Explorador. O teste de atualização usou a instalação de ensaio descrita acima. A migração do ZIP portátil pelo usuário exige pastas separadas.

## Checklist físico recomendado

1. Conferir a soma, instalar, verificar os dois atalhos, abrir sem elevação e conferir a versão em Sobre.
2. Comparar sensores, inventário, utilização e ocupação com referências do mesmo instante. Registrar o que estiver indisponível.
3. Alternar temas, redimensionar em 100%, 125% e 150%, mover entre monitores e conferir teclado, Ctrl+K, favoritos e reabertura.
4. Gerar CSV, HTML e JSON em arquivos novos. Conferir lacunas e histórico.
5. No Debloat, selecionar perfis, revisar dependências, simular e cancelar. Nenhum teste destrutivo no PC habitual.
6. Em laboratório, validar aplicativos opcionais, o estado da Store e de jogos, recuperação e políticas corporativas, além do atualizador com versão posterior. Registrar versão do Windows, permissões, ação e resultado sem dados pessoais.
