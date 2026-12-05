using System.Security.Claims;
using Hotel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

[Authorize]
public class BookingController(BookingService booking) : Controller
{
    private int ClientId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int roomId, DateOnly checkIn, DateOnly checkOut)
    {
        try
        {
            var r = await booking.BookAsync(ClientId, roomId, checkIn, checkOut);
            return RedirectToAction(nameof(Confirmation), new { id = r.Id });
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            TempData["Error"] = e.Message;
            return RedirectToAction("Index", "Rooms", new { checkIn, checkOut });
        }
    }

    public async Task<IActionResult> Confirmation(int id)
    {
        var r = await booking.GetForClientAsync(id, ClientId);
        return r == null ? NotFound() : View(r);
    }

    public async Task<IActionResult> Mine() => View(await booking.ListForClientAsync(ClientId));
}
