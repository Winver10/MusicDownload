using MusicDownload.Core.NetMusicAPI;

const long playlistid = 17504039844;
long[] songGroup = { 29812004L, 3404138525L, 1825071525L };
/*ECHO - Crusher-P/GUMI , 緑青と漣 - なそに et Golden Number*/

var method = new Methods(APIConstans.USER_AGENT, APIConstans.REFERER);
Dictionary<string, string> cookies = new()
{
    ["MUSIC_U"] = "1eb9ce22024bb666e99b6743b2222f29ef64a9e88fda0fd5754714b900a5d70d993166e004087dd3b95085f6a85b059f5e9aba41e3f2646e3cebdbec0317df58c119e5",
    ["appver"] = "8.9.75"
};

try
{
    Console.WriteLine("Song Url Request Start");
    List<DownloadUrl> urlresult = await method.GetSongURL(songGroup, QualityLevel.Standard, APIConstans.SONG_URL_V1, cookies);
    foreach (DownloadUrl url in urlresult)
    {
        Console.WriteLine();
        Console.WriteLine($"Url: {url.URL}");
        Console.WriteLine($"NeedVip: {(!url.IsFree).ToString()}");
        Console.WriteLine($"Size: {url.SizeBytes} bytes");
        Console.WriteLine($"MD5: {url.MD5}");
        Console.WriteLine($"Format: {url.Format}");
    }

    Console.WriteLine("\n\nSong Detail Request Start");
    List<SongInfo> detailresult = await method.GetSongDetail(songGroup);
    foreach (SongInfo song in detailresult)
    {
        Console.WriteLine();
        Console.WriteLine($"ID: {song.ID}");
        Console.WriteLine($"Name: {song.Name}");
        Console.WriteLine($"Artists: {song.Artists}");
    }

    Console.WriteLine("\n\nSong Lyric Request Start");
    string lyricresult = await method.GetSongLyric(songGroup[0], cookies);
    Console.WriteLine(lyricresult);

    Console.WriteLine("\n\nPlaylist Request Start");
    var playlist = await method.GetPlaylist(playlistid, cookies);
    Console.WriteLine($"Name: {playlist.Name}");
    Console.WriteLine($"Creator: {playlist.Creator}");
    foreach (SongInfo song in playlist.Tracks)
    {
        Console.WriteLine();
        Console.WriteLine($"Track name: {song.Name}");
        Console.WriteLine($"Track ID: {song.ID}");
        Console.WriteLine($"Track Artists: {song.Artists}");
    }

    /* if (File.Exists("GoldenNumber.mp3"))
    {
        File.Delete("GoldenNumber.mp3");
    }
    FileStream download = new FileStream("GoldenNumber.mp3", FileMode.CreateNew);
    await method.Download(urlresult[^1].URL, download);
    if (download.Length > 0) Console.WriteLine("Success");
    else Console.WriteLine("Failed."); */
}
catch (WebException e)
{
    Console.WriteLine($"Task Faild: {e.Message} with {e.StatusCode}");
}