using Hotel.Domain;

namespace Hotel.Application.Abstractions;

public interface IQrCodeGenerator { byte[] GeneratePng(string content); }

public interface IVoucherGenerator { byte[] GeneratePdf(Reservation reservation); }
