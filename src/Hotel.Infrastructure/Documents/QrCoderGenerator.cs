using QRCoder;

namespace Hotel.Infrastructure.Documents;

/// <summary>
/// QR encoding with the QRCoder library. A helper for the voucher generator, not a port:
/// nothing outside this project needs to know a QR code is involved.
/// </summary>
public class QrCoderGenerator
{
    public byte[] GeneratePng(string content)
    {
        using var gen = new QRCodeGenerator();
        using var data = gen.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(data).GetGraphic(10);
    }
}
