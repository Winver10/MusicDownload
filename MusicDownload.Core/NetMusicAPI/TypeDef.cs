using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace MusicDownload.Core.NetMusicAPI;

public enum QualityLevel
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
    Dolby
}



struct Config
{
    public string OS = "pc";
    public string Appver = string.Empty;
    public string Osver = string.Empty;
    public string DeviceID = "pyncm!";

    public Config() { }
    public readonly Dictionary<string, string> ToDict()
    {
        return new Dictionary<string, string>()
        {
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
    public const string SONG_DETAIL_V3 = "https://interface3.music.163.com/api/v3/song/detail";
    public const string LYRIC_API = "https://interface3.music.163.com/api/song/lyric";
    public const string SEARCH_API = "https://music.163.com/api/cloudsearch/pc";
    public const string PLAYLIST_DETAIL_API = "https://music.163.com/api/v6/playlist/detail";
    public const string ALBUM_DETAIL_API = "https://music.163.com/api/v1/album";
}

public class WebException : Exception
{
    public HttpStatusCode StatusCode { get; }
    public WebException(string message, HttpStatusCode status) : base(message)
    {
        this.StatusCode = status;
    }
}
public struct SongInfo
{
    public long ID { get; set; }
    public string Name { get; set; }
    public string CoverImgUrl { get; set; }
    public string Artists { get; set; }
    public string Album { get; set; }
    public SongInfo() { }
}

public class PlaylistInfo
{
    public long ID { get; set; }
    public string Name { get; set; }
    public string CoverImgUrl { get; set; }
    public string Creator { get; set; }
    public int TrackCout { get; set; }
    public string Description { get; set; }
    public List<SongInfo> Tracks { get; set; }
    public PlaylistInfo() { }
}

static public class ExternalMethods
{
    [Conditional("DEBUG")]
    static public void LogMessage_Debug(string message, [CallerMemberName] string caller = null)
    {
        Console.WriteLine($"[{caller}]: {message}");
    }
    static public FileFormat GetFileFormat(this JsonElement type)
    {
        switch (type.GetString().ToLower())
        {
            case "mp3":
                {
                    return FileFormat.mp3;
                }
            case "flac":
                {
                    return FileFormat.flac;
                }
            default:
                {
                    throw new Exception("Wrong file format string.");
                }
        }
    }
}

public enum FileFormat
{
    mp3,
    flac
}

public struct DownloadUrl
{
    public string URL { get; set; }
    public bool IsFree { get; set; }
    public uint SizeBytes { get; set; }
    public string MD5 { get; set; }
    public FileFormat Format { get; set; }
}
