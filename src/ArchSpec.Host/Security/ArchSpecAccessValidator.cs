using System.Security.Cryptography;
using System.Text;
using ArchSpec.Host.Configuration;

namespace ArchSpec.Host.Security;

public sealed class ArchSpecAccessValidator(ArchSpecAccessOptions options)
{
    public bool IsRequired => options.IsRequired;

    public bool Validate(string? provided)
    {
        if (!options.IsRequired)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(provided))
        {
            return false;
        }

        var expected = Encoding.UTF8.GetBytes(options.ApiKey);
        var actual = Encoding.UTF8.GetBytes(provided);
        return expected.Length == actual.Length &&
               CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}
