using System.Security.Claims;
using Hotel.Application.UseCases.Reservations;
using Hotel.Domain.Models.Reservations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

[Authorize]
public class BookingController(BookRoom book, GetReservationForClient owned, GetReservationVoucher voucher,
    ListReservationsForClient mine, ILogger<BookingController> log) : Controller
{
    private int ClientId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int roomId, DateOnly checkIn, DateOnly checkOut)
    {
        try
        {
            var r = await book.CallAsync(ClientId, roomId, StayPeriod.Create(checkIn, checkOut));
            log.LogInformation("Reservation {Code} created for client {ClientId}", r.Code, ClientId);
            return RedirectToAction(nameof(Confirmation), new { id = r.Id });
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            log.LogWarning("Booking rejected for client {ClientId}: {Reason}", ClientId, e.Message);
            TempData["Error"] = e.Message;
            return RedirectToAction("Index", "Rooms", new { checkIn, checkOut });
        }
    }

    public async Task<IActionResult> Confirmation(int id)
    {
        var r = await owned.CallAsync(id, ClientId);
        return r == null ? NotFound() : View(r);
    }

    public async Task<IActionResult> Voucher(int id)
    {
        var pdf = await voucher.CallAsync(id, ClientId);
        return pdf == null ? NotFound() : File(pdf, "application/pdf", $"voucher-{id}.pdf");
    }

    public async Task<IActionResult> Mine() => View(await mine.CallAsync(ClientId));
}
