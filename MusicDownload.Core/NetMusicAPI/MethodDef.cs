using System.Net;
using System.Net.Http;

namespace MusicDownload.Core.NetMusicAPI;

public class Methods
{
    private readonly HttpClient client = null;

    private readonly Dictionary<string, string> DefaultCookies = new Config().ToDict();

    public Methods(string userAgent, string referrer)
    {
        var handler = new HttpClientHandler { UseCookies = true };
        var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", userAgent);
        client.DefaultRequestHeaders.Referrer = new Uri(referrer);
    }

    private async Task<HttpResponseMessage> PostRequest(
        string URL,
        string args,
        Dictionary<string, string> cookies
    )
    {
        var reqCookies = new Dictionary<string, string>(DefaultCookies);
        var cookiesHeader = string.Join("; ", reqCookies.Select(kv => $"{kv.Key}={kv.Value}"));
        foreach (var kv in cookies)
        {
            reqCookies[kv.Key] = kv.Value;
        }
        var request = new HttpRequestMessage(HttpMethod.Post, URL)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>()
            {
                ["params"] = args
            })
        };
        request.Headers.TryAddWithoutValidation("Cookie", cookiesHeader);
        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return response;
    }

    private async Task<string> PostRequestString(
        string URL,
        string args,
        Dictionary<string, string> cookies
    )
    {
        using var response = await PostRequest(URL, args, cookies);
        return await response.Content.ReadAsStringAsync();
    }
}
