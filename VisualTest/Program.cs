using MusicDownload.Core.NetMusicAPI;

const long songid = 29812004;/*ECHO - Crusher-P / GUMI*/
const long playlistid = 17504039844;

var method = new Methods(APIConstans.USER_AGENT, APIConstans.REFERER);
Dictionary<string, string> cookies = new()
{
    ["MUSIC_U"] = "1eb9ce22024bb666e99b6743b2222f29ef64a9e88fda0fd5754714b900a5d70d993166e004087dd3b95085f6a85b059f5e9aba41e3f2646e3cebdbec0317df58c119e5",
    ["appver"] = "8.9.75"
};

try
{
    Console.WriteLine("Song Url Request Start");
    string urlresult = await method.GetSongURL(songid, QualityLevel.Standard, APIConstans.SONG_URL_V1, cookies);
    Console.WriteLine(urlresult);

    Console.WriteLine("\n\nSong Detail Request Start");
    string detailresult = await method.GetSongDetail(songid);
    Console.WriteLine(detailresult);

    Console.WriteLine("\n\nSong Lyric Request Start");
    string lyricresult = await method.GetSongLyric(songid, cookies);
    Console.WriteLine(lyricresult);

    Console.WriteLine("\n\nPlaylist Request Start");
    var playlist = await method.GetPlaylist(playlistid, cookies);
    Console.WriteLine($"Name: {playlist.Name}");
    Console.WriteLine($"Creator: {playlist.Creator}");
    foreach (SongInfo song in playlist.Tracks)
    {
        Console.WriteLine();
        Console.WriteLine($"Track name: {song.Name}");
        Console.WriteLine($"Track Artists: {song.Artists}");
    }
}
catch (WebException e)
{
    Console.WriteLine($"Task Faild: {e.Message} with {e.StatusCode}");
}