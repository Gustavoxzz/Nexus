# Nexus 1.2.1 — Hardware & Software Center Update

Criado e desenvolvido por Gustavo Stelzer

A **pré-verificação** mostra as exigências da seleção e permite copiar o diagnóstico sem iniciar carga. CPU e RAM usam a proteção da CPU. O teste gráfico exige leitura própria associada ao adaptador selecionado. O teste combinado verifica ambas.

Na 1.2.0, a ausência de sensor gráfico já não bloqueava CPU isolada. Corrigimos a possibilidade de o renderizador usar outro adaptador e a validação de um limite de CPU em testes exclusivamente gráficos. A origem do bloqueio específico do i5-10400T ainda depende do diagnóstico em repouso. Para combinações reconhecidas de Comet Lake e vídeo integrado, CPU Package é apenas contexto térmico. Não há homologação física nem liberação de carga gráfica com base nessa referência.

O **Software Center** abre em cards por categoria e preserva a opção de lista. São 96 aplicativos em 12 categorias. A apresentação usa ícones locais quando disponíveis ou iniciais. Nenhuma marca de terceiros foi empacotada. Use **Verificar** nos itens detectados para consultar atualizações pelo WinGet. Resultados externos ao catálogo continuam restritos à consulta.

No runner, a inspeção dos 96 itens encontrou 6 ícones locais e 90 monogramas. Os testes de navegação verificaram a troca de visualização, a persistência, a seleção de dois cards e a abertura do diagnóstico sem carga. WinGet indisponível no runner. Ações de terceiros e cargas físicas não foram executadas.

Feche o Nexus e execute `Nexus-Setup-1.2.1-x64.exe` no destino anterior ou use **Windows → Atualizações** com acesso ao repositório privado. Runtime .NET 10 incluído. Instalador sem assinatura digital. Mantenha as proteções do Windows ativas.

SHA-256 do EXE

`961a92d668c79536fb3120879865c1d283d739083a12ffdac2ad700ad8488109`

[CI Windows](https://github.com/Gustavoxzz/Nexus/actions/runs/51378753855) · 186 testes aprovados. Instalação limpa, atualização do EXE oficial 1.2.0, atalhos, reabertura e desinstalação verificados no runner. A atualização online pela interface com credencial pessoal continua pendente.

[Instalação](https://github.com/Gustavoxzz/Nexus/blob/main/docs/INSTALLATION.md) · [Avisos legais](https://github.com/Gustavoxzz/Nexus/blob/main/docs/THIRD_PARTY_NOTICES.md)
