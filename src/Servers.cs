using System;
using System.Linq;
using System.Net.Http;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

public class Server {
    public double? ping {get;set;}
    public double Delay {get{return ping.HasValue && ping.Value>0 ? ping.Value : double.PositiveInfinity;}}
    public string id {get;set;}
    public int? playing {get;set;}
    public int? maxPlayers {get;set;}
}
public class Page {
    public Server[] data {get;set;}
    public string nextPageCursor {get;set;}
}
public static class Servers {
    static readonly HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
    public static string DirectJoin(string place,string instance){
        Guid id;
        if(!State.Valid(place) || !Guid.TryParseExact(instance,"D",out id))throw new ArgumentException();
        return "roblox://placeId="+place+"&gameInstanceId="+id.ToString("D");
    }
    public static Server Pick(IEnumerable<Server> rows, HashSet<string> excluded, int limit) {
        return Rank(rows,excluded,limit,0);
    }
    public static Server Rank(IEnumerable<Server> rows, HashSet<string> excluded, int limit,int mode) {
        Guid id;
        var valid=rows.Where(s => s != null && Guid.TryParseExact(s.id,"D",out id) &&
            s.playing >= 0 && s.playing < s.maxPlayers && s.playing <= limit &&
            !excluded.Contains(s.id));
        return valid.OrderBy(s=>s.playing).ThenBy(s=>s.Delay).ThenBy(s=>s.id).FirstOrDefault();
    }
    public static async Task<Server> Observe(string place,string id,int pages,CancellationToken token){
        return await new Tracker(place,id).Read(pages,token);
    }
    public sealed class Tracker {
        readonly string place,id;
        bool includeFull;
        string cursor;
        public Tracker(string place,string id){this.place=place;this.id=id;}
        public async Task<Server> Read(int pages,CancellationToken token){
            for(int i=0;i<pages;i++){
                if(i>0)await Task.Delay(700,token);
                string url="https://games.roblox.com/v1/games/"+place+"/servers/Public?sortOrder=Asc"+(includeFull?"":"&excludeFullGames=true")+"&limit=100";
                if(cursor!=null)url+="&cursor="+Uri.EscapeDataString(cursor);
                using(var response=await Request(url,false,token)){
                    if(response.StatusCode==System.Net.HttpStatusCode.BadRequest && cursor!=null){cursor=null;continue;}
                    if((int)response.StatusCode==429)throw new RateLimit(response.Headers.RetryAfter);
                    response.EnsureSuccessStatusCode();
                    var page=new JavaScriptSerializer().Deserialize<Page>(await response.Content.ReadAsStringAsync());
                    if(page==null || page.data==null)throw new FormatException();
                    var match=page.data.FirstOrDefault(row=>row!=null && string.Equals(id,row.id,StringComparison.OrdinalIgnoreCase) && row.playing>=0 && row.playing<=row.maxPlayers && row.maxPlayers>0);
                    if(match!=null)return match;
                    cursor=page.nextPageCursor;
                    if(string.IsNullOrEmpty(cursor)){cursor=null;includeFull=!includeFull;break;}
                }
            }
            return null;
        }
    }
    public sealed class RateLimit : HttpRequestException {
        public readonly TimeSpan Wait;
        public RateLimit(System.Net.Http.Headers.RetryConditionHeaderValue header):base("Roblox 429"){
            Wait=header==null?TimeSpan.FromSeconds(30):header.Delta??((header.Date??DateTimeOffset.UtcNow)-DateTimeOffset.UtcNow);
        }
    }
    static async Task<HttpResponseMessage> Request(string url,bool retry,CancellationToken token){
        var response=await client.GetAsync(url,token);
        if((int)response.StatusCode!=429 || !retry)return response;
        var header=response.Headers.RetryAfter;
        var wait=header==null?TimeSpan.FromSeconds(2):header.Delta??((header.Date??DateTimeOffset.UtcNow)-DateTimeOffset.UtcNow);
        if(wait>TimeSpan.FromSeconds(6))return response;
        response.Dispose();
        await Task.Delay(wait>TimeSpan.Zero?wait:TimeSpan.FromSeconds(1),token);
        return await client.GetAsync(url,token);
    }
    public static async Task<Server> Find(string place, int mode, int limit, int pages, HashSet<string> excluded, CancellationToken token, Action<int,Server> progress) {
        string cursor = null;
        var seen = new HashSet<string>();
        var rows=new Dictionary<string,Server>(StringComparer.OrdinalIgnoreCase);
        Server best=null;
        for(int i=0;i<pages;i++) {
            string url="https://games.roblox.com/v1/games/"+place+"/servers/Public?sortOrder=Asc&excludeFullGames=true&limit="+"100";
            if(cursor!=null) url+="&cursor="+Uri.EscapeDataString(cursor);
            Page page;
            {
                if(i>0)await Task.Delay(650,token);
                using(var r=await Request(url,best==null,token)){
                    if(!r.IsSuccessStatusCode && best!=null)break;
                    if((int)r.StatusCode==429)throw new InvalidOperationException("rate");
                    r.EnsureSuccessStatusCode();
                    page=new JavaScriptSerializer().Deserialize<Page>(await r.Content.ReadAsStringAsync());

                }
            }
                if(page==null || page.data==null) throw new FormatException();
                foreach(var row in page.data){
                    Guid id;
                    if(row!=null && Guid.TryParseExact(row.id,"D",out id)) rows[row.id]=row;
                }
                best=Rank(rows.Values,excluded,mode==2?limit:int.MaxValue,mode);
                token.ThrowIfCancellationRequested();
                if(progress!=null)progress(rows.Count,best);
                cursor=page.nextPageCursor;
                if(string.IsNullOrEmpty(cursor)||!seen.Add(cursor)) break;
        }
        return best;
    }
}
