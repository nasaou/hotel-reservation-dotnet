using Hotel.Application.UseCases.Reservations;
using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Models.Reservations;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

public class RoomsController(FindAvailableRooms find) : Controller
{
    public async Task<IActionResult> Index(DateOnly? checkIn, DateOnly? checkOut, int guests = 1)
    {
        var inD = checkIn ?? DateOnly.FromDateTime(DateTime.Today).AddDays(1);
        var outD = checkOut ?? inD.AddDays(2);
        ViewBag.CheckIn = inD; ViewBag.CheckOut = outD; ViewBag.Guests = guests;
        if (outD <= inD) { ViewBag.Error = "Check-out must be after check-in."; return View(new List<Room>()); }
        return View(await find.CallAsync(StayPeriod.Create(inD, outD), guests: guests));
    }
}
