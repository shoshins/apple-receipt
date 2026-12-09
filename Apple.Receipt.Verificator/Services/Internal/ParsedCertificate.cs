#nullable enable

using System;
using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Apple.Receipt.Verificator.Services.Internal
{
    /// <summary>
    /// An X.509 certificate decoded with strict DER rules, keeping the signed TBSCertificate bytes so the issuer's signature can be checked directly.
    /// </summary>
    internal sealed class ParsedCertificate : IDisposable
    {
        internal const int MaxCertificateSize = 8 * 1024;

        private const string EcdsaWithSha256 = "1.2.840.10045.4.3.2";
        private const string EcdsaWithSha384 = "1.2.840.10045.4.3.3";
        private const string EcdsaWithSha512 = "1.2.840.10045.4.3.4";
        private const string UnsupportedAlgorithm = "";

        private readonly byte[] _tbsCertificate;
        private readonly byte[] _signature;
        private readonly string _signatureAlgorithm;

        private ParsedCertificate(byte[] der, byte[] tbsCertificate, string signatureAlgorithm, byte[] signature, X509Certificate2 certificate)
        {
            RawData = der;
            _tbsCertificate = tbsCertificate;
            _signatureAlgorithm = signatureAlgorithm;
            _signature = signature;
            Certificate = certificate;
        }

        public byte[] RawData { get; }

        public X509Certificate2 Certificate { get; }

        /// <summary>
        /// Parses a DER certificate. Returns null for anything that is not exactly one well-formed X.509 certificate.
        /// </summary>
        public static ParsedCertificate? TryParse(byte[] der)
        {
            if (der.Length == 0 || der.Length > MaxCertificateSize)
            {
                return null;
            }

            try
            {
                var outer = new AsnReader(der, AsnEncodingRules.DER);
                var certificate = outer.ReadSequence();
                outer.ThrowIfNotEmpty();

                var tbs = certificate.ReadEncodedValue().ToArray();
                var algorithm = certificate.ReadSequence();
                var signatureAlgorithm = algorithm.ReadObjectIdentifier();
                if (algorithm.HasData)
                {
                    // ECDSA algorithm identifiers carry no parameters (RFC 5758). Certificates signed with other
                    // algorithms still parse (a trusted root may be RSA-signed), but IsSignedBy never accepts them.
                    algorithm.ReadEncodedValue();
                    algorithm.ThrowIfNotEmpty();
                    signatureAlgorithm = UnsupportedAlgorithm;
                }

                var signature = certificate.ReadBitString(out var unusedBits);
                certificate.ThrowIfNotEmpty();
                if (unusedBits != 0)
                {
                    return null;
                }

                var tbsReader = new AsnReader(tbs, AsnEncodingRules.DER).ReadSequence();
                if (tbsReader.PeekTag().HasSameClassAndValue(new Asn1Tag(TagClass.ContextSpecific, 0)))
                {
                    tbsReader.ReadEncodedValue();
                }

                tbsReader.ReadEncodedValue();
                var innerAlgorithm = tbsReader.ReadSequence();
                if (signatureAlgorithm != UnsupportedAlgorithm && innerAlgorithm.ReadObjectIdentifier() != signatureAlgorithm)
                {
                    return null;
                }

                if (X509Certificate2.GetCertContentType(der) != X509ContentType.Cert)
                {
                    return null;
                }

#if NET9_0_OR_GREATER
                var x509 = X509CertificateLoader.LoadCertificate(der);
#else
                var x509 = new X509Certificate2(der);
#endif
                return new ParsedCertificate(der, tbs, signatureAlgorithm, signature, x509);
            }
            catch (AsnContentException)
            {
                return null;
            }
            catch (CryptographicException)
            {
                return null;
            }
        }

        /// <summary>
        /// Checks that this certificate's signature was made by the given issuer's EC key. Only ECDSA signatures are supported.
        /// </summary>
        public bool IsSignedBy(ParsedCertificate issuer)
        {
            HashAlgorithmName hash;
            switch (_signatureAlgorithm)
            {
                case EcdsaWithSha256:
                    hash = HashAlgorithmName.SHA256;
                    break;
                case EcdsaWithSha384:
                    hash = HashAlgorithmName.SHA384;
                    break;
                case EcdsaWithSha512:
                    hash = HashAlgorithmName.SHA512;
                    break;
                default:
                    return false;
            }

            try
            {
                using var key = issuer.Certificate.GetECDsaPublicKey();
                return key is not null && key.VerifyData(_tbsCertificate, _signature, hash, DSASignatureFormat.Rfc3279DerSequence);
            }
            catch (CryptographicException)
            {
                return false;
            }
        }

        public void Dispose()
        {
            Certificate.Dispose();
        }
    }
}
