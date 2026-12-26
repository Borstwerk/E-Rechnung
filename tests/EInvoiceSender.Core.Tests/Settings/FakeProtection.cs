using System.Security.Cryptography;
using EInvoiceSender.Core.Settings;

namespace EInvoiceSender.Core.Tests.Settings;

/// <summary>Ersetzt DPAPI: Jedes Byte wird umgedreht, der Klartext steht nirgends.</summary>
internal sealed class FakeProtection : IValueProtection
{
    public bool IsAvailable { get; set; } = true;

    /// <summary>Wie nach einem Wechsel des Windows-Kontos.</summary>
    public bool IsForeign { get; set; }

    public byte[] Protect(byte[] value) => [.. value.Select(item => (byte)~item)];

    public byte[] Unprotect(byte[] value)
        => IsForeign ? throw new CryptographicException("fremdes Konto") : Protect(value);
}
