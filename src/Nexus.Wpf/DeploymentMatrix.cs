namespace ResetExplode;

// Offline, versioned data only. Unknown revisions are not promoted to tested status.
internal sealed record DeploymentRule(string Label,string Stage,string Source,string Evidence);
internal static class DeploymentMatrix
{
    internal const string Revision="2026-12-28";
    internal static readonly DeploymentRule[] Options=[
        new("Imagem por nome ou índice","windowsPE","Microsoft-Windows-Setup / InstallFrom","Documentado"),
        new("Região, idiomas e teclado","windowsPE + oobeSystem","International-Core-WinPE / International-Core","Parcial · conferir boot.wim"),
        new("Nome, organização e fuso","specialize","Microsoft-Windows-Shell-Setup","Documentado"),
        new("Configurações expressas","oobeSystem","Shell-Setup / OOBE / ProtectYourPC","Parcial · depende da edição"),
        new("Caminhos longos","specialize","Deployment / RunSynchronous","Parcial · exige aplicativo compatível"),
        new("Extensões e ocultos","Primeiro login","Shell-Setup / FirstLogonCommands","Não testado · exige administrador"),
        new("Explorer, cores e fontes","Primeiro login","Preferências HKCU","Parcial · só usuário atual"),
        new("Alinhamento e Finalizar tarefa","Primeiro login","Explorer / Advanced","Restrito a builds 22631+ reconhecidas"),
        new("Modo de Jogo e captura","Primeiro login","Preferências do Nexus Boost","Parcial · sem garantia de desempenho"),
        new("Software Center e runtimes","Fila opcional","App Installer e WinGet","Exige internet, assinatura e pacote compatível"),
        new("Debloat","Fila opcional","Appx","Só pacotes opcionais removíveis do usuário"),
        new("Energia","Fila opcional","Win32_PowerPlan e powercfg","Somente plano existente, sujeito a políticas"),
        new("GPU e Nexus","Fila opcional","Identificação PCI e release oficial","Instalação manual, sem homologação")
    ];
    internal static string Describe(SetupImage? image)
    {
        string status=image switch {
            null=>"Seleção manual · edição, arquitetura e idioma não conferidos",
            {Architecture:not ("9" or "amd64" or "x64")}=>"Incompatível · apenas x64",
            {Release:"desconhecido"}=>"Build desconhecida · exportação por imagem bloqueada",
            _=>$"Windows {image.Release} · {image.Edition} · {image.Version} · ADK de referência "+
                (image.Build==28000?"10.1.28000.3481":"10.1.26100.9457")+
                (image.Build is 19045 or 22631?" · fim do suporte regular":" · confira o ciclo da edição")
        };
        return status+"\nMatriz "+Revision+" · Nenhuma edição ou revisão validada em VM.\n\n"+
            string.Join("\n\n",Options.Select(x=>$"{x.Label}   ·   {x.Evidence}\n{x.Stage}   /   {x.Source}"));
    }
}
