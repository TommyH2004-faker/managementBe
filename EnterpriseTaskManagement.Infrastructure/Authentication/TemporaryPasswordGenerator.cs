using System.Security.Cryptography;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;

namespace EnterpriseTaskManagement.Infrastructure.Authentication;

public sealed class TemporaryPasswordGenerator
    : ITemporaryPasswordGenerator
{
    private const string Uppercase =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    private const string Lowercase =
        "abcdefghijklmnopqrstuvwxyz";

    private const string Numbers =
        "0123456789";

    private const string SpecialCharacters =
        "!@#$%";

    public string Generate()
    {
        const int passwordLength = 12;

        var characters =
            Uppercase +
            Lowercase +
            Numbers +
            SpecialCharacters;

        var password = new char[passwordLength];

        // Đảm bảo có đủ loại ký tự
        password[0] =
            Uppercase[
                RandomNumberGenerator.GetInt32(
                    Uppercase.Length)];

        password[1] =
            Lowercase[
                RandomNumberGenerator.GetInt32(
                    Lowercase.Length)];

        password[2] =
            Numbers[
                RandomNumberGenerator.GetInt32(
                    Numbers.Length)];

        password[3] =
            SpecialCharacters[
                RandomNumberGenerator.GetInt32(
                    SpecialCharacters.Length)];

        for (var i = 4; i < passwordLength; i++)
        {
            password[i] =
                characters[
                    RandomNumberGenerator.GetInt32(
                        characters.Length)];
        }

        Shuffle(password);

        return new string(password);
    }

    private static void Shuffle(char[] array)
    {
        for (var i = array.Length - 1; i > 0; i--)
        {
            var j =
                RandomNumberGenerator.GetInt32(i + 1);

            (array[i], array[j]) =
                (array[j], array[i]);
        }
    }
}