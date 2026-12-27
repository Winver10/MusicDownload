using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Security;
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
        using var request = new HttpRequestMessage(HttpMethod.Post, URL)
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

    public async Task Download(string url, FileStream destFile)
    {
        using var audioresponse = await client.GetAsync(url);
        audioresponse.EnsureSuccessStatusCode();

        Stream audioStream = await audioresponse.Content.ReadAsStreamAsync();
        await audioStream.CopyToAsync(destFile);
    }

    public async Task<List<DownloadUrl>> GetSongURL(
        long[] songId,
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
            ["ids"] = songId,
            ["level"] = quality.ToString().ToLower(),
            ["encodeType"] = (quality == QualityLevel.Dolby) ? "mp4" : "flac",
            ["header"] = JsonSerializer.Serialize(config)
        };

        if (quality == QualityLevel.Sky) { payload["immersType"] = "c51"; }

        string param = await StaticCryptoMethod.EncryptParams(songUrl, payload);
        using var response = await PostRequest(songUrl, param, cookies);
        response.EnsureSuccessStatusCode();
        if (response.StatusCode != HttpStatusCode.OK) throw new WebException("Failed to fetch song url", response.StatusCode);

        var jsonText = await response.Content.ReadAsStreamAsync();
        using JsonDocument json = await JsonDocument.ParseAsync(jsonText);

        List<DownloadUrl> result = new();
        JsonElement trackRoot = json.RootElement.GetProperty("data");
        foreach (JsonElement node in trackRoot.EnumerateArray())
        {
            result.Add(new DownloadUrl()
            {
                URL = node.GetProperty("url").GetString(),
                IsFree = (node.GetProperty("fee").GetInt16() == 0) ? true : false,
                SizeBytes = node.GetProperty("size").GetUInt32(),
                MD5 = node.GetProperty("md5").GetString(),
                Format = node.GetProperty("type").GetFileFormat()
            });
        }
        return result;
    }
    public async Task<List<SongInfo>> GetSongDetail(long[] songId)
    {
        /* Dictionary<string, long> kvs = new()
        {
            ["id"] = songId,
            ["v"] = 0
        };
        Dictionary<string, long>[] kvArr = { kvs }; */
        var kvArr = songId.Select(id => new Dictionary<string, long>()
        {
            ["id"] = id,
            ["v"] = 0
        })
        .ToArray();
        string jsonContent = JsonSerializer.Serialize(kvArr);
        Dictionary<string, string> data = new()
        {
            ["c"] = jsonContent
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, APIConstans.SONG_DETAIL_V3)
        {
            Content = new FormUrlEncodedContent(data)
        };
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        if (response.StatusCode != HttpStatusCode.OK) throw new WebException("Failed to get song detail", response.StatusCode);

        Stream jsonText = await response.Content.ReadAsStreamAsync();
        using JsonDocument document = await JsonDocument.ParseAsync(jsonText);

        List<SongInfo> songs = new();
        foreach (JsonElement node in document.RootElement.GetProperty("songs").EnumerateArray())
        {
            songs.Add(new SongInfo()
            {
                ID = node.GetProperty("id").GetInt64(),
                Name = node.GetProperty("name").GetString(),
                CoverImgUrl = node.GetProperty("al").GetProperty("picUrl").GetString(),
                Artists = string.Join('/', node.GetProperty("ar").EnumerateArray().Select(al => al.GetProperty("name").GetString())),
                Album = node.GetProperty("al").GetProperty("name").GetString()
            });
        }
        return songs;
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
        using var request = new HttpRequestMessage(HttpMethod.Post, APIConstans.LYRIC_API)
        {
            Content = new FormUrlEncodedContent(dataDict)
        };
        var cookiesHeader = string.Join(';', cookies.Select(kv => $"{kv.Key}={kv.Value}"));
        request.Headers.TryAddWithoutValidation("Cookie", cookiesHeader);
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
        using var request = new HttpRequestMessage(HttpMethod.Post, APIConstans.PLAYLIST_DETAIL_API)
        {
            Content = new FormUrlEncodedContent(dataDict)
        };
        var cookiesHeader = string.Join(';', cookies.Select(kv => $"{kv.Key}={kv.Value}"));
        request.Headers.TryAddWithoutValidation("Cookie", cookiesHeader);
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
            Description = playlistContent.TryGetProperty("description", out JsonElement des) && des.ValueKind != JsonValueKind.Null ? des.GetString() : string.Empty
        };

        List<SongInfo> songs = new();
        long[] songIds = playlistContent.GetProperty("trackIds").EnumerateArray().Select(id => id.GetProperty("id").GetInt64()).ToArray();

        for (int i = 0, gap = 100; songIds.Length > i; i += gap)
        {
            Range range = i..Math.Min(i + gap, songIds.Length);
            var slice = await this.GetSongDetail(songIds[range]);
            songs.AddRange(slice);
        }

        result.Tracks = songs;

        return result;
    }
    /* public async Task<string> Baka(long i, Dictionary<string, string> d)
    {
        using var r = await GetPlaylistOriginal(i, d);
        return await r.Content.ReadAsStringAsync();
    } */
    public async Task<List<SongInfo>> SearchMusic(string keyword, Dictionary<string, string> cookies, int limit = 10)
    {
        Dictionary<string, string> dataDic = new()
        {
            ["s"] = keyword,
            ["type"] = "1",
            ["limit"] = limit.ToString()
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, APIConstans.SEARCH_API)
        {
            Content = new FormUrlEncodedContent(dataDic)
        };
        string cookiesHeader = string.Join(';', cookies.Select(kv =>
        $"{kv.Key}={kv.Value}"));
        request.Headers.TryAddWithoutValidation("Cookie", cookiesHeader);
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();

        List<SongInfo> result = new();
        using JsonDocument document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        foreach (JsonElement node in
        document.RootElement.GetProperty("result").GetProperty("songs").EnumerateArray())
        {
            result.Add(new SongInfo()
            {
                ID = node.GetProperty("id").GetInt64(),
                Name = node.GetProperty("name").GetString(),
                Artists = string.Join('/', node.GetProperty("ar").EnumerateArray().Select(ar => ar.GetProperty("name").GetString()).ToArray()),
                Album = node.GetProperty("al").GetProperty("name").GetString(),
                CoverImgUrl = node.GetProperty("al").GetProperty("picUrl").GetString()
            });
        }
        return result;
    }
}
