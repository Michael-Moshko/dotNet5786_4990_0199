using System;
using System.Security.Cryptography;
using System.Text;

namespace Helpers;

/// <summary>
/// RSA helper for encrypting/decrypting small secrets (e.g., passwords) for storage.
/// 
/// NOTE:
/// - RSA is not meant for large payloads. It is used here only for short strings.
/// - This is reversible encryption (not hashing). For real password storage, prefer salted hashing.
/// </summary>
internal static class CryptoService
{
 private const string PemPrivateKeyConfigKey = "RsaPrivateKeyPem";
 private const string PemPublicKeyConfigKey = "RsaPublicKeyPem";

 internal static void EnsureKeysExist()
 {
 // If keys already exist in config, do nothing.
 if (!string.IsNullOrWhiteSpace(GetConfigValue(PemPrivateKeyConfigKey)) &&
 !string.IsNullOrWhiteSpace(GetConfigValue(PemPublicKeyConfigKey)))
 return;

 using var rsa = RSA.Create(2048);
 var privatePem = rsa.ExportRSAPrivateKeyPem();
 var publicPem = rsa.ExportRSAPublicKeyPem();

 SetConfigValue(PemPrivateKeyConfigKey, privatePem);
 SetConfigValue(PemPublicKeyConfigKey, publicPem);
 }

 internal static string EncryptToBase64(string plaintext)
 {
 if (string.IsNullOrEmpty(plaintext))
 throw new BO.BlInvalidValueException("Value cannot be null or empty");

 EnsureKeysExist();

 using var rsa = RSA.Create();
 rsa.ImportFromPem(GetConfigValue(PemPublicKeyConfigKey));

 var bytes = Encoding.UTF8.GetBytes(plaintext);
 var cipher = rsa.Encrypt(bytes, RSAEncryptionPadding.OaepSHA256);
 return Convert.ToBase64String(cipher);
 }

 internal static string DecryptFromBase64(string encryptedBase64)
 {
 if (string.IsNullOrEmpty(encryptedBase64))
 throw new BO.BlInvalidValueException("Encoded value cannot be null or empty");

 EnsureKeysExist();

 // If it's not valid Base64, treat it as plain text (backward compatible with existing XML data)
 if (!IsBase64(encryptedBase64))
 return encryptedBase64;

 try
 {
 using var rsa = RSA.Create();
 rsa.ImportFromPem(GetConfigValue(PemPrivateKeyConfigKey));

 var cipher = Convert.FromBase64String(encryptedBase64);
 var plain = rsa.Decrypt(cipher, RSAEncryptionPadding.OaepSHA256);
 return Encoding.UTF8.GetString(plain);
 }
 catch
 {
 // Old Base64-from-plaintext values will fail RSA decrypt.
 // Keep backward compatibility by returning the stored value (caller will compare accordingly).
 return encryptedBase64;
 }
 }

 private static bool IsBase64(string value)
 {
 if (string.IsNullOrWhiteSpace(value) || value.Length %4 !=0)
 return false;

 foreach (char c in value)
 {
 bool ok =
 (c >= 'A' && c <= 'Z') ||
 (c >= 'a' && c <= 'z') ||
 (c >= '0' && c <= '9') ||
 c == '+' || c == '/' || c == '=';
 if (!ok) return false;
 }

 return true;
 }

 private static string? GetConfigValue(string key)
 {
 // Config is stored in the DAL layer.
 // We access it via the BL's DAL facade.
 var dal = DalApi.Factory.Get;
 return key switch
 {
 PemPrivateKeyConfigKey => dal.Config.RsaPrivateKeyPem,
 PemPublicKeyConfigKey => dal.Config.RsaPublicKeyPem,
 _ => null
 };
 }

 private static void SetConfigValue(string key, string value)
 {
 var dal = DalApi.Factory.Get;
 switch (key)
 {
 case PemPrivateKeyConfigKey:
 dal.Config.RsaPrivateKeyPem = value;
 break;
 case PemPublicKeyConfigKey:
 dal.Config.RsaPublicKeyPem = value;
 break;
 }
 }
}
