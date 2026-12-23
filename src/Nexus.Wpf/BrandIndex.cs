namespace ResetExplode;

internal static partial class BrandAssets
{
    internal record Asset(string File,string Url,string Hash);
    internal static readonly IReadOnlyDictionary<string,Asset> Index=new Dictionary<string,Asset>
    {
        ["Valve.Steam"]=new("steam.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/steam.svg","1EBCF08F7849366C8B06491FCC27147CA6411619AB238AC5CBD465D178474089"),
        ["Blizzard.BattleNet"]=new("battle-net.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/battle-net.svg","E2177E5906C1A5DE751D1AD2351C8C592E8D1D641D8D7BBF7EC7FA627989E494"),
        ["ItchIo.Itch"]=new("itch-io.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/itch-io.svg","65EDD785DE6A8AB214EC1A2B8223DC274C9D87F9A519DB6C68355B702BB3CD3F"),
        ["GIMP.GIMP.3"]=new("gimp.svg","https://cdn.jsdelivr.net/npm/simple-icons@16.41.0/icons/gimp.svg","8401F27DE7FB789FF458CD92A0C1C2E884CDD281AF8B42508DFC9A19CDC31B9E"),
        ["Inkscape.Inkscape"]=new("inkscape.svg","https://cdn.jsdelivr.net/npm/simple-icons@16.41.0/icons/inkscape.svg","7002E24B302671B469203A707631323A6744899AF138227190DF0BAB72F72C11"),
        ["Discord.Discord"]=new("discord.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/discord.svg","5411E43669F6FD0613413EC9F4E605FDE9331D112D168DA6A228994DF25A066D"),
        ["Telegram.TelegramDesktop"]=new("telegram.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/telegram.svg","0AFF9F342E7451A572FC88CB8716B13E03A2D29E9E97787A1D597F24ACB323F9"),
        ["SlackTechnologies.Slack"]=new("slack.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/slack.svg","10F01B8581B962DE4FB20745D43D305F0F4EB169BD3D0DE88FF353804A77EA99"),
        ["Google.Chrome"]=new("chrome.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/chrome.svg","EF053C1E413B8277EE9D2BE128BDB8D2D859E2177CF4B6C23364C6B91B26967C"),
        ["Mozilla.Firefox"]=new("firefox-browser.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/firefox-browser.svg","71EEAEB9173DC1CFA96994D3AA64F4FD1ACB2F188063C423139A0E05DF3873E1"),
        ["Brave.Brave"]=new("brave.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/brave.svg","EEA5F12B43068CD44AD484BD744C5C6F8F0630C713D7866420895F4F2055F7EC"),
        ["Opera.Opera"]=new("opera.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/opera.svg","8EE877B92853E88CEFFF3EB17680CCA27D4028B65E6ACFB5B5E64705BCE46706"),
        ["Vivaldi.Vivaldi"]=new("vivaldi.svg","https://cdn.jsdelivr.net/npm/simple-icons@16.41.0/icons/vivaldi.svg","2256538E34E60BAE0F24D38028DA62F8187EBA9A1BFBFF810EB6ECBEB0B3DF18"),
        ["Microsoft.Edge"]=new("edge.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/edge.svg","690B7B73528B0BD8CA274176D17023A1FA9092E696437449DE72FE221CEF0F6A"),
        ["Git.Git"]=new("git-alt.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/git-alt.svg","7844B22E39026CC6F9F46F36A454ED12A58A9FA26560104AD70B6F33916D002A"),
        ["GitHub.GitHubDesktop"]=new("github.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/github.svg","84B8A97A7F121ECE38C5F56D91912A003EF96F500B1D44CA5DC77A270B6E4791"),
        ["Python.Python.3.13"]=new("python.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/python.svg","04219D3FCD9DC4A3A317CC56CDAA797998B771C12C3AC624C9BDF3631C7645D5"),
        ["OpenJS.NodeJS.LTS"]=new("node-js.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/node-js.svg","401AE76CFAE0CC2E56EF2A70EA7A35F724261F7CCF2E2438A8DB47801ACFD454"),
        ["Docker.DockerDesktop"]=new("docker.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/docker.svg","3EDFC627234E2F842E4CC6E1D59549084F617F4526FAB16B7DD0ADE154AE6A94"),
        ["Spotify.Spotify"]=new("spotify.svg","https://cdn.jsdelivr.net/npm/@fortawesome/fontawesome-free@6.7.2/svgs/brands/spotify.svg","0C4310DD1D7689CF53D7663CD0359D696D3B87627CA5B1C9EB3CA9C28B36458F"),
        ["Microsoft.DotNet.DesktopRuntime.10"]=new("dotnet.svg","https://cdn.jsdelivr.net/npm/simple-icons@16.41.0/icons/dotnet.svg","3B7E1243FB2389116B0A5237C9F07E82F6D2EB18EE40BD232F28ABCCD7956993"),
    };
}
