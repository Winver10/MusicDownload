namespace MusicDownload.Core.NetMusicAPI;

public enum QuqlityLevel
{
    Standard,
    Exhigh,

    //Maybe the following choices need vip
    Lossless,
    HiRes,
    Sky,
    JyEffect,
    JyMaster,
    ViVid,
    Dolby,
}

struct Config
{
    public string OS = "pc";
    public string Appver = string.Empty;
    public string Osver = string.Empty;
    public string DeviceID = "puncm!";

    public Config() { }
    public readonly Dictionary<string, string> ToDict()
    {
        return new Dictionary<string, string>() {
            ["os"] = OS,
            ["appver"] = Appver,
            ["osver"] = Osver,
            ["deviceId"] = DeviceID
        };
    }
}

public static class APIConstans
{
    public static readonly byte[] AES_KEY = System.Text.Encoding.ASCII.GetBytes("e82ckenh8dichen8");
    public const string USER_AGENT =
        "Mozilla/5.0 (Windows NT 10.0; WOW64) AppleWebKit/537.36 (KHTML, like Gecko) Safari/537.36 Chrome/91.0.4472.164 NeteaseMusicDesktop/2.10.2.200154";
    public const string REFERER = "https://music.163.com";
    public const string SONG_URL_V1 =
        "https://interface3.music.163.com/eapi/song/enhance/player/url/v1";
    public const string LYRIC_API = "https://interface3.music.163.com/api/song/lyric";
    public const string SEARCH_API = "https://music.163.com/api/cloudsearch/pc";
    public const string PLAYLIST_DETAIL_API = "https://music.163.com/api/v6/playlist/detail";
    public const string ALBUM_DETAIL_API = "https://music.163.com/api/v1/album";
}
