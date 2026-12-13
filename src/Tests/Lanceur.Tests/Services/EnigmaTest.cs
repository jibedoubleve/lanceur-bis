using System.Security.Cryptography;
using Lanceur.Ui.Core.Utils;
using Shouldly;
using Xunit;

namespace Lanceur.Tests.Services;

public sealed class EnigmaTest
{
    #region Methods

    [Fact]
    public void When_text_is_encrypted_Then_it_is_decrypted_back()
    {
        var sut = new Enigma();

        var encrypted = sut.Encrypt("secret");

        encrypted.ShouldNotBe("secret");
        sut.Decrypt(encrypted).ShouldBe("secret");
    }

    [Fact]
    public void When_text_was_encrypted_with_another_key_Then_decryption_throws()
    {
        // Tampering with the encrypted bytes has the same effect as decrypting a value encrypted
        // on another machine or by another Windows user: DPAPI cannot unprotect it.
        var sut = new Enigma();
        var bytes = Convert.FromBase64String(sut.Encrypt("secret"));
        bytes[^1] ^= 0xFF;
        var foreign = Convert.ToBase64String(bytes);

        Should.Throw<CryptographicException>(() => sut.Decrypt(foreign));
    }

    #endregion
}
