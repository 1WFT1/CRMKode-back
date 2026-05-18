using Microsoft.AspNetCore.DataProtection;

namespace CRMKode.Services
{
    public interface IEncryptionService
    {
        string Encrypt(string plainText);
        string Decrypt(string cipherText);
        bool IsEncrypted(string text);
    }

    public class EncryptionService : IEncryptionService
    {
        private readonly IDataProtector _protector;

        public EncryptionService(IDataProtectionProvider provider)
        {
            _protector = provider.CreateProtector("CRM-Kode.EmailSettings.v1");
        }

        public string Encrypt(string plainText)
        {
            if (string.IsNullOrEmpty(plainText))
                return string.Empty;

            return _protector.Protect(plainText);
        }

        public string Decrypt(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText))
                return string.Empty;

            try
            {
                return _protector.Unprotect(cipherText);
            }
            catch
            {
                // Если не удалось расшифровать, возвращаем как есть (возможно, пароль не зашифрован)
                return cipherText;
            }
        }

        public bool IsEncrypted(string text)
        {
            // Зашифрованный текст обычно длиннее и содержит специальные символы
            return !string.IsNullOrEmpty(text) && text.Length > 20 && text.Contains("CfDJ8");
        }
    }
}