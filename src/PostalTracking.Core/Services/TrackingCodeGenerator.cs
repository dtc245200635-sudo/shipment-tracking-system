using System.Security.Cryptography;
using PostalTracking.Core.Interfaces;

namespace PostalTracking.Core.Services;

public class TrackingCodeGenerator : ITrackingCodeGenerator
{
    private const string Chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public string GenerateCode()
    {
        var timestamp = DateTime.UtcNow.ToString("yyMMdd");
        var randomPart = new char[5];
        for (int i = 0; i < randomPart.Length; i++)
        {
            randomPart[i] = Chars[RandomNumberGenerator.GetInt32(Chars.Length)];
        }
        return $"VN{timestamp}{new string(randomPart)}";
    }
}
