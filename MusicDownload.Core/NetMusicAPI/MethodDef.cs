using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using static MusicDownload.Core.NetMusicAPI.ExternalMethods;

namespace MusicDownload.Core.NetMusicAPI;

public class Methods
{
    private static readonly HttpClient client = InitClient();

    private readonly Dictionary<string, string> DefaultCookies = new Config().ToDict();
    private static HttpClient InitClient()
    {
        var handler = new HttpClientHandler { UseCookies = false };
        var tmp_client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
        return tmp_client;
    }

    public Methods(string userAgent, string referrer)
    {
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
        foreach (var kv in cookies)
        {
            reqCookies[kv.Key] = kv.Value;
        }
        var cookiesHeader = string.Join("; ", reqCookies.Select(kv => $"{kv.Key}={kv.Value}"));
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

    public async Task<string> GetSongURL(
        long songId,
        QualityLevel quality,
        string songUrl,
        Dictionary<string, string> cookies
    )
    {
        Dictionary<string, string> config = new()
        {
            ["requestId"] = Random.Shared.Next().ToString()
        };
        Dictionary<string, object> payload = new()
        {
            ["ids"] = new long[1] { songId },
            ["level"] = quality.ToString().ToLower(),
            ["encodeType"] = (quality == QualityLevel.Dolby) ? "mp4" : "flac",
            ["header"] = JsonSerializer.Serialize(config)
        };

        if (quality == QualityLevel.Sky) { payload["immersType"] = "c51"; }

        string param = await StaticCryptoMethod.EncryptParams(songUrl, payload);
        using var response = await PostRequest(songUrl, param, cookies);
        if (response.StatusCode != HttpStatusCode.OK) throw new WebException("Failed to fetch song url", response.StatusCode);

        return await response.Content.ReadAsStringAsync();
    }
    public async Task<string> GetSongDetail(long songId)
    {
        Dictionary<string, long> kvs = new()
        {
            ["id"] = songId,
            ["v"] = 0
        };
        Dictionary<string, long>[] kvArr = { kvs };
        string jsonContent = JsonSerializer.Serialize(kvArr);
        Dictionary<string, string> data = new()
        {
            ["c"] = jsonContent
        };

        var request = new HttpRequestMessage(HttpMethod.Post, APIConstans.SONG_DETAIL_V3)
        {
            Content = new FormUrlEncodedContent(data)
        };
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        if (response.StatusCode != HttpStatusCode.OK) throw new WebException("Failed to get song detail", response.StatusCode);

        return await response.Content.ReadAsStringAsync();
    }
    public async Task<string> GetSongLyric(long songId, Dictionary<string, string> cookies)
    {
        Dictionary<string, string> dataDict = new()
        {
            ["id"] = songId.ToString(),
            ["cp"] = "false",
            ["tv"] = "0",
            ["lv"] = "0",
            ["rv"] = "0",
            ["kv"] = "0",
            ["yv"] = "0",
            ["ytv"] = "0",
            ["yrv"] = "0"
        };
        //string jsonContent = JsonSerializer.Serialize(dataDict);
        // We needn't json content here
        var request = new HttpRequestMessage(HttpMethod.Post, APIConstans.LYRIC_API)
        {
            Content = new FormUrlEncodedContent(dataDict)
        };
        var cookiesHeader = string.Join(';', cookies.Select(kv => $"{kv.Key}={kv.Value}"));
        request.Headers.TryAddWithoutValidation("Cookies", cookiesHeader);
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        if (response.StatusCode != HttpStatusCode.OK) throw new WebException("Faild to get song lyric", response.StatusCode);

        return await response.Content.ReadAsStringAsync();
    }
    private async Task<HttpResponseMessage> GetPlaylistOriginal(long playlistId, Dictionary<string, string> cookies)
    {
        LogMessage_Debug("Started.");
        Dictionary<string, string> dataDict = new()
        {
            ["id"] = playlistId.ToString()
        };
        //string jsonContent = JsonSerializer.Serialize(dataDict);
        // We needn't json content here
        var request = new HttpRequestMessage(HttpMethod.Post, APIConstans.PLAYLIST_DETAIL_API)
        {
            Content = new FormUrlEncodedContent(dataDict)
        };
        var cookiesHeader = string.Join(';', cookies.Select(kv => $"{kv.Key}={kv.Value}"));
        request.Headers.TryAddWithoutValidation("Cookies", cookiesHeader);
        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return response;
    }
    public async Task<PlaylistInfo> GetPlaylist(long playlistId, Dictionary<string, string> cookies)
    {
        LogMessage_Debug("Started.");
        using var response = await GetPlaylistOriginal(playlistId, cookies);
        /* Stream contentStream = await response.Content.ReadAsStreamAsync();
        var result = JsonSerializer.Serialize<PlaylistInfo>(contentStream); */
        var reqResult = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        if (reqResult.RootElement.TryGetProperty("msg", out JsonElement element))
        {
            LogMessage_Debug($"Failed Fetch Info: {element.GetString()}");
            throw new WebException(element.GetString(), HttpStatusCode.BadRequest);
        }
        var playlistContent = reqResult.RootElement.GetProperty("playlist");
        var result = new PlaylistInfo()
        {
            ID = playlistContent.GetProperty("id").GetInt64(),
            Name = playlistContent.GetProperty("name").GetString(),
            CoverImgUrl = playlistContent.GetProperty("coverImgUrl").GetString(),
            Creator = playlistContent.GetProperty("creator").GetProperty("nickname").GetString(),
            TrackCout = playlistContent.GetProperty("trackCount").GetInt32(),
            Description = playlistContent.TryGetProperty("discription", out JsonElement des) && des.ValueKind != JsonValueKind.Null ? des.GetString() : string.Empty
        };

        var tracks = playlistContent.GetProperty("tracks");
        List<SongInfo> songs = new();

        foreach (JsonElement track in tracks.EnumerateArray())
        {
            songs.Add(new SongInfo()
            {
                ID = track.GetProperty("id").GetInt64(),
                Name = track.GetProperty("name").GetString(),
                Artists = string.Join('/', track.GetProperty("ar").EnumerateArray().Select(at => at.GetProperty("name").GetString())),
                Album = track.GetProperty("al").GetProperty("name").GetString(),
                CoverImgUrl = track.GetProperty("al").GetProperty("picUrl").GetString()
            });
        }
        result.Tracks = songs;

        return result;
    }
    /* public async Task<string> Baka(long i, Dictionary<string, string> d)
    {
        using var r = await GetPlaylistOriginal(i, d);
        return await r.Content.ReadAsStringAsync();
    } */
}
