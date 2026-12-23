# Auditoria de continuidade · 1.2.0

## Base e método

A referência anterior é a [1.1.3](RELEASE_1.1.3.md), revisão be82e11 e documentação 7bc2990, após [142 testes](https://github.com/Gustavoxzz/Nexus/actions/runs/51365297591) e [publicação verificada](https://github.com/Gustavoxzz/Nexus/actions/runs/51366376915). A implementação WPF conserva os componentes, avisos e dependências existentes. Os documentos de arquitetura da implementação Avalonia são históricos. A distribuição usa exclusivamente o projeto Nexus.Wpf. A análise de dependências do workflow cobre NuGet e transitivas na data do build. Não substitui análise de fornecedores externos.

O catálogo inicial de sete programas e três identidades AppX e os atalhos da 1.1.3 foram comparados com o código e com o guia técnico. O catálogo da 1.2.0 foi cruzado com os identificadores do índice oficial WinGet. Foram encontrados 96 de 96. Esse resultado não testa instalações de terceiros nem dá direito de redistribuição.

## Revisão por risco

| Área | Tratamento e limites |
| --- | --- |
| Execução | Argumentos separados, identidade de catálogo e escopo por operação. A lista de essenciais limita Selecionar todos a sete itens. O catálogo maior contém ferramentas de acesso remoto e não tem pré-seleção. |
| Histórico | Registros anteriores continuam visíveis mesmo com alterações na lista de IDs. A execução exige validação atual. Importação de listas sem caminhos ou comandos de execução. |
| Restauração | Último registro compatível por alvo e comparação do estado antes da gravação. A criação de ponto é isolada e exige confirmação de novo registro no provedor. O retorno de sucesso isolado pode significar frequência excedida. |
| Arquivos | Exportação com criação exclusiva. A consulta dos temporários tem limite e não exclui arquivos. A limpeza definitiva fica no Windows. |
| Concorrência | Uma operação por vez na central, cancelamento entre itens, bloqueio da navegação durante a fila e espera ao fechar. Aplicativos externos podem precisar terminar. |
| Atualizações | Canal estável e hash da API privada, validação de nome, host, arquitetura e redirecionamentos. O status pendente é limpo se a abertura do instalador falhar. O cliente não retoma downloads parciais. |
| Desempenho e interface | Consultas em segundo plano sob demanda, grade virtualizada, filtros e navegação. Sem promessa de redução de consumo, avaliação física de DPI ou teste prolongado de vazamentos. |
| Sensores | [Diagnóstico sem carga](SENSORES.md). A temperatura confiável continua obrigatória. O estado do serviço não comprova comunicação MSR. |

## Limites do laboratório

O runner Windows Server não reproduz uma conta corporativa de Windows cliente com Store, WinGet, Restauração do Sistema, sensores e drivers físicos. O teste de upgrade usa o instalador oficial da versão anterior, conferido por hash. O histórico é verificado com arquivo de controle na pasta de operações. O mecanismo DPAPI e a persistência de favoritos têm testes separados. Não houve instalação ou remoção de programas de terceiros, limpeza real de arquivos pessoais, alteração real das preferências do Windows, criação de ponto real ou teste de carga. As regras, os comandos simulados, a fila e a recuperação foram exercitados em isolamento. A assinatura digital permanece pendente de certificado autorizado. O DXR permanece indisponível sem DXC nativo. Não são distribuídos drivers nem SDK Corsair.

## Checklist de continuidade

1. Em Windows cliente, verificar hash, instalação, Sobre, atalhos, favoritos, temas e redimensionamento. Abrir Sensores e comparar capturas em repouso.
2. No Software Center, consultar o catálogo sem elevação. Confirmar busca na fonte winget e importação de ID válido. No Debloat, simular e cancelar. Conferir o motivo da proteção de Edge, Store e WebView2.
3. Em VM descartável autorizada, verificar políticas, instalação e desinstalação de aplicativos opcionais, recuperação de interrupção, reversão de preferências e frequência de pontos. Manter cópia independente de dados.
4. Verificar o atualizador com credencial privada de leitura em instalação anterior. Não compartilhar credenciais ou relatórios sem revisão. Registrar falhas por versão, ambiente e ação.
