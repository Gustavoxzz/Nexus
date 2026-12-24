# Nexus 1.2.3 — PC Boost Update

Criado e desenvolvido por Gustavo Stelzer

Abra **Otimização → Nexus Boost** para consultar a RAM, escolher aplicativos em segundo plano e reduzir a memória residente sem encerrá-los. Analise temporários antes de confirmar exclusões. Para jogos, autorize uma sessão por vez e confira as mudanças reversíveis no histórico.

A seleção de GPU por jogo, HAGS, capturas, Modo de Jogo e P2P abrem as telas oficiais do Windows. Sem perfil Unreal validado. DNS apenas para consulta. A redução de RAM é temporária e pode aumentar falhas de página. A exclusão de arquivos é definitiva. Energia e prioridades podem afetar temperatura ou autonomia. Sem garantia de ganho de FPS ou ping.

[Guia, compatibilidade e restauração](https://github.com/Gustavoxzz/Nexus/blob/main/docs/BOOST.md) · [Instalação](https://github.com/Gustavoxzz/Nexus/blob/main/docs/INSTALLATION.md) · [Licenças](https://github.com/Gustavoxzz/Nexus/blob/main/docs/THIRD_PARTY_NOTICES.md)

A revisão `f908668` passou em [231 testes no Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/51603943969). O CI verificou a instalação, 22 páginas, 8 abas da central Windows, 6 seções do Boost, a atualização da 1.2.2 oficial, reabertura, preservação de dados e desinstalação. A limpeza automatizada foi restrita a arquivos temporários de teste. Energia e ajustes administrativos usam simulações ou validações de parâmetros. O runner não alterou a rede nem iniciou carga física.

Ainda requerem validação em Windows cliente autorizado a redução de working set real, a alternância e recuperação de planos, as sessões de jogos, os serviços, o cache de entrega, a energia de adaptadores e a atualização pela interface com credencial pessoal. O problema conhecido de RTX/DXR permanece no planejamento da 1.3.0.

Feche o Nexus e execute **Nexus-Setup-1.2.3-x64.exe** na pasta anterior. Windows x64, .NET 10 incluído. Instalador sem assinatura digital. Mantenha as proteções do Windows ativas.

60663047 bytes · SHA-256

`fd2dd1c3c45c693212af32e1d78e38221980656a512e369a4c79c571c3a42a9e`
