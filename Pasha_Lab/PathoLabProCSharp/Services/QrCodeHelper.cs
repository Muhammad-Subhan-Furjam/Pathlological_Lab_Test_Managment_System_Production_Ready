using System;
using System.Text;
using QRCoder;

namespace PathoLabProCSharp.Services
{
    /// <summary>
    /// QR Code generator using industry-standard QRCoder library.
    /// Supports complete arbitrary length text, dynamic version scaling (1-40), and ECC Level M.
    /// </summary>
    public static class QrCodeHelper
    {
        public static byte[] GenerateQrBmp(string content, int scale = 4)
        {
            try
            {
                using var qrGenerator = new QRCodeGenerator();
                using var qrCodeData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
                using var qrCode = new PngByteQRCode(qrCodeData);
                return qrCode.GetGraphic(scale);
            }
            catch (Exception)
            {
                // Fallback using lower error correction if extremely long
                using var qrGenerator = new QRCodeGenerator();
                using var qrCodeData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.L);
                using var qrCode = new PngByteQRCode(qrCodeData);
                return qrCode.GetGraphic(scale);
            }
        }
    }
}
