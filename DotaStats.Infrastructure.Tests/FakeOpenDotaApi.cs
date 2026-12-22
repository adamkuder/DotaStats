using System.Net;

namespace DotaStats.Infrastructure.Tests;

internal sealed class FakeOpenDotaApi : HttpMessageHandler
{
    public int Calls;
    public int Revision = 1;
    public bool Empty;
    public bool Anonymous;
    public string? ResponseOverride;
    public HttpStatusCode Status = HttpStatusCode.OK;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Calls++;
        var body = ResponseOverride ?? request.RequestUri!.AbsolutePath switch
        {
            "/api/heroStats" => """[{"id":1,"name":"npc_dota_hero_antimage","localized_name":"Anti-Mage","roles":["Carry"]},{"id":2,"name":"npc_dota_hero_axe","localized_name":"Axe","roles":["Initiator"]}]""",
            "/api/players/899664845" => $$$"""{"profile":{"account_id":899664845,"steamid":"76561198859930573","personaname":"Player {{{Revision}}}"}}""",
            "/api/players/899664845/wl" => $$$"""{"win":{{{Revision}}},"lose":3}""",
            "/api/players/899664845/heroes" => Empty ? "[]" : $$$"""[{"hero_id":2,"games":10,"win":{{{Revision}}},"last_played":1700000000}]""",
            "/api/players/899664845/recentMatches" => Empty ? "[]" : $$$"""[{"match_id":100,"hero_id":2,"start_time":1700000000,"duration":1200,"player_slot":0,"radiant_win":true,"kills":{{{Revision}}},"deaths":1,"assists":2}]""",
            "/api/matches/100" => $$$"""{"match_id":100,"start_time":1700000000,"duration":1200,"radiant_win":true,"radiant_score":20,"dire_score":10,"players":[{"player_slot":0,"account_id":899664845,"hero_id":2,"kills":{{{Revision}}},"hero_damage":1234},{"player_slot":128,"account_id":{{{(Anonymous ? "null" : "123")}}},"hero_id":1,"kills":0}]}""",
            _ => throw new Exception("Unexpected API path: " + request.RequestUri)
        };
        return Task.FromResult(new HttpResponseMessage(Status) { Content = new StringContent(body) });
    }
}
