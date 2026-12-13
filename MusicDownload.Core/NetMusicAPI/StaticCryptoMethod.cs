using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MusicDownload.Core.NetMusicAPI;

public class StaticCryptoMethod
{
    public static async Task<string> EncryptParams(string url, object payload)
    {
        var urlPath = new Uri(url).AbsolutePath.Replace("/eapi/", "/api/");
        var payloadJson = JsonSerializer.Serialize(payload);
        var digest = Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes($"nobody{urlPath}use{payloadJson}md5forencrypt")));
        var paramStr = $"{urlPath}-36cd479b6b5-{payloadJson}-36cd479b6b5-{digest}";
        return AesEcbEncryptHex(paramStr, APIConstans.AES_KEY);
    }
    private static string AesEcbEncryptHex(string plaintext, byte[] key)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.PKCS7;

        using var encryptor = aes.CreateEncryptor();
        var bytes = Encoding.UTF8.GetBytes(plaintext);
        var enc = encryptor.TransformFinalBlock(bytes, 0, bytes.Length);
        return Convert.ToHexStringLower(enc);
    }
}
