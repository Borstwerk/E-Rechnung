using System.Security.Cryptography;
using System.Text;

namespace EInvoiceSender.Core.Settings;

/// <summary>Verschlüsselt Werte so, dass nur dasselbe Benutzerkonto sie lesen kann.</summary>
internal interface IValueProtection
{
    bool IsAvailable { get; }

    /// <exception cref="CryptographicException">Der Schutz ist fehlgeschlagen.</exception>
    byte[] Protect(byte[] value);

    /// <exception cref="CryptographicException">Etwa nach einem Wechsel des Benutzerkontos.</exception>
    byte[] Unprotect(byte[] value);
}

/// <summary>Der Windows-Datenschutz (DPAPI) im Geltungsbereich des angemeldeten Benutzers.</summary>
internal sealed class WindowsValueProtection : IValueProtection
{
    public bool IsAvailable => OperatingSystem.IsWindows();

    public byte[] Protect(byte[] value)
        => OperatingSystem.IsWindows()
            ? ProtectedData.Protect(value, optionalEntropy: null, DataProtectionScope.CurrentUser)
            : throw new CryptographicException("DPAPI gibt es nur unter Windows.");

    public byte[] Unprotect(byte[] value)
        => OperatingSystem.IsWindows()
            ? ProtectedData.Unprotect(value, optionalEntropy: null, DataProtectionScope.CurrentUser)
            : throw new CryptographicException("DPAPI gibt es nur unter Windows.");
}
