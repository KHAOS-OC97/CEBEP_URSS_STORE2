using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.OpenSsl;
using Org.BouncyCastle.Security;

namespace CEBEP.URSS.Store.Core.Security;

public interface IUpdateSecurityService
{
    Task<bool> VerifyUpdateAsync(byte[] manifest, byte[] signature, byte[] code, string publicKeyXml);
    Task<int?> GetUpdateBuildAsync(byte[] manifest);
    string GetPublicKeyPem();
}

public sealed class UpdateSecurityService : IUpdateSecurityService
{
    private readonly ILogger<UpdateSecurityService> _logger;
    private readonly string _publicKeyPem;

    public UpdateSecurityService(ILogger<UpdateSecurityService> logger)
    {
        _logger = logger;
        // Chave pública RSA do projeto (mesma do PowerShell original)
        _publicKeyPem = @"-----BEGIN PUBLIC KEY-----
MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAoSSaLlKO1wew4ttR3hEi
cqGneuFgaUJPHAB0DbzOgrndCZx9i98fDR/oKItwWTr3huvGOeY/H8qe9adk2m/EmK
38JXr4JPShyXRtsjH4DgF7M4r/f+G5UBVCpIi1ho2my6G3adk3CPHWSmQdRzxENqGd
+2xcZ3ImMDlXaJktNiEB4TpSRg9Okry7RtLQmwazjQDi5T35+wO+sq0DpkLv8lJei0
Og/zWLHnq69IyjLj/XJCLTFQI3mJWJ1pGWV187JBbV251ovcsm6NhFrShN+QsRWK/+
+Hz14VLDRJZd7dviJtpc4RhRUelI1W1OWNSYt44I08tfMwbMPzZ992eNOEAINwpO4a
ceNW8xTGbgSNF3/6fN0/dEX8RSAiWoLr2pb8PJRMkbg8GOpiZAzgOwoPgSqFnq/LRp3
NxyfkBCda7+EcQjB0qfFp9XDhxFhqKYq27ZCteDFvlHTOZAgOFoI3NTAov3m4cj+0Q
ZkbZ6pXnfCzN3ra/xnClRJUlT1a8hQIDAQAB
-----END PUBLIC KEY-----";
    }

    public async Task<bool> VerifyUpdateAsync(byte[] manifest, byte[] signature, byte[] code, string publicKeyXml)
    {
        try
        {
            // Verificar assinatura do manifest
            if (!VerifySignature(manifest, signature, publicKeyXml))
            {
                _logger.LogWarning("Assinatura do manifest inválida");
                return false;
            }

            // Verificar SHA-512 do código
            using var sha512 = SHA512.Create();
            var codeHash = sha512.ComputeHash(code);
            var codeHashHex = Convert.ToHexString(codeHash).ToUpperInvariant();

            // Parse manifest para obter hash esperado
            var manifestJson = Encoding.UTF8.GetString(manifest);
            using var doc = System.Text.Json.JsonDocument.Parse(manifestJson);
            var expectedHash = doc.RootElement.GetProperty("sha512").GetString()?.ToUpperInvariant();

            if (string.IsNullOrEmpty(expectedHash) || !codeHashHex.Equals(expectedHash, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("SHA-512 do código não confere. Esperado: {Expected}, Obtido: {Actual}", expectedHash, codeHashHex);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro na verificação de atualização");
            return false;
        }
    }

    public async Task<int?> GetUpdateBuildAsync(byte[] manifest)
    {
        try
        {
            var manifestJson = Encoding.UTF8.GetString(manifest);
            using var doc = System.Text.Json.JsonDocument.Parse(manifestJson);
            return doc.RootElement.GetProperty("build").GetInt32();
        }
        catch
        {
            return null;
        }
    }

    public string GetPublicKeyPem() => _publicKeyPem;

    private bool VerifySignature(byte[] data, byte[] signature, string publicKeyXml)
    {
        try
        {
            using var rsa = RSA.Create();
            rsa.FromXmlString(publicKeyXml);
            return rsa.VerifyData(data, signature, HashAlgorithmName.SHA512, RSASignaturePadding.Pkcs1);
        }
        catch
        {
            return false;
        }
    }
}