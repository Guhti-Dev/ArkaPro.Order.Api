using System.Security.Cryptography;

namespace ArkaPro.Order.Domain.Entity.Budget;

/// <summary>
/// Gera códigos de 7 caracteres alfanuméricos maiúsculos pra aprovação online.
/// Exclui caracteres ambíguos (I, O, 0, 1, L) pra evitar confusão quando o
/// cliente lê o código por telefone ou WhatsApp.
/// </summary>
internal static class SecureCodeGenerator
{
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    private const int Length = 7;

    public static string Generate()
    {
        Span<byte> bytes = stackalloc byte[Length];
        RandomNumberGenerator.Fill(bytes);

        Span<char> chars = stackalloc char[Length];
        for (var i = 0; i < Length; i++)
            chars[i] = Alphabet[bytes[i] % Alphabet.Length];

        return new string(chars);
    }
}
