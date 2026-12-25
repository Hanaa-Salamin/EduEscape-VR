using System;
using System.Security.Cryptography;
using UnityEngine.Networking;

namespace EduEscape
{
    /// <summary>
    /// Trusts exactly one self-signed certificate, identified by its SHA-256 fingerprint.
    /// Any other certificate is refused, so HTTPS protection is not switched off for development.
    /// </summary>
    public class PinnedCertificateHandler : CertificateHandler
    {
        private readonly string _fingerprint;

        public PinnedCertificateHandler(string fingerprint) => _fingerprint = Normalize(fingerprint);

        protected override bool ValidateCertificate(byte[] certificateData) => Matches(certificateData, _fingerprint);

        public static bool Matches(byte[] certificateData, string fingerprint)
        {
            if (certificateData == null || string.IsNullOrEmpty(fingerprint)) return false;
            using var sha = SHA256.Create();
            var actual = BitConverter.ToString(sha.ComputeHash(certificateData));
            return Normalize(actual) == Normalize(fingerprint);
        }

        private static string Normalize(string s) => s.Replace(":", "").Replace("-", "").Trim().ToUpperInvariant();
    }
}
