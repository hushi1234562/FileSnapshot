using System.Security.Cryptography;

namespace FileSnapshot.Core;

public static class HashService
{
    public static string ComputeSHA256(
        string filePath)
    {
        using var stream =
            File.OpenRead(filePath);

        using var sha =
            SHA256.Create();

        byte[] hash =
            sha.ComputeHash(stream);

        return Convert.ToHexString(hash);
    }
}
