using Hotel.Domain.Models.Clients;
using Hotel.Domain.Models.Inventory;
using Hotel.Domain.Models.Staff;
using Hotel.Domain.Services;
using Hotel.Domain;
using Xunit;

/// <summary>The rules the room types and rooms own, tested without a database or a screen.</summary>
public class InventoryDomainTests
{
    [Fact] public void A_room_type_needs_a_name_a_price_and_a_capacity()
    {
        var type = RoomType.Create(" Suite ", " big ", 200m, 4);
        Assert.Equal("Suite", type.Name);
        Assert.Equal("big", type.Description);
        Assert.Throws<InvalidRequest>(() => RoomType.Create(" ", "", 10m, 2));
        Assert.Throws<InvalidRequest>(() => RoomType.Create("Bad", "", 0m, 2));
        Assert.Throws<InvalidRequest>(() => RoomType.Create("Bad", "", 10m, 0));
    }

    [Fact] public void A_price_changes_but_never_below_zero()
    {
        var type = RoomType.Create("Suite", "", 200m, 4);
        type.ChangePrice(250.50m);
        Assert.Equal(250.50m, type.PricePerNight);
        Assert.Throws<InvalidRequest>(() => type.ChangePrice(-1m));
    }

    [Fact] public void A_room_needs_a_number_and_a_room_type()
    {
        var room = Room.Create(" 201 ", 3);
        Assert.Equal("201", room.Number);
        Assert.True(room.IsActive);
        Assert.Throws<InvalidRequest>(() => Room.Create("", 3));
        Assert.Throws<InvalidRequest>(() => Room.Create("201", 0));
    }

    [Fact] public void A_room_goes_out_of_service_and_back()
    {
        var room = Room.Create("201", 1);
        room.TakeOutOfService();
        Assert.False(room.IsActive);
        room.PutBackInService();
        Assert.True(room.IsActive);
    }
}

/// <summary>The rules the client and staff accounts own.</summary>
public class PeopleDomainTests
{
    [Fact] public void A_client_email_is_normalized_and_the_name_cannot_be_blank()
    {
        var client = Client.Register(" Sam@Test.com ", " Sam ", " 0600 ", "hash");
        Assert.Equal("sam@test.com", client.Email);
        Assert.Equal("Sam", client.FullName);
        Assert.Equal("0600", client.Phone);
        Assert.Throws<InvalidRequest>(() => Client.Register("no-at-sign", "Sam", "", "hash"));
        Assert.Throws<InvalidRequest>(() => Client.Register("a@b.c", "  ", "", "hash"));
    }

    [Fact] public void A_client_contact_can_be_updated_but_not_emptied()
    {
        var client = Client.Register("a@b.c", "Sam", "0600", "hash");
        client.UpdateContact("Sam T", "0611");
        Assert.Equal("Sam T", client.FullName);
        Assert.Throws<InvalidRequest>(() => client.UpdateContact("", "0611"));
    }

    [Fact] public void A_staff_account_keeps_its_role_and_normalizes_its_email()
    {
        var admin = AppUser.Create("Boss@Hotel.io", "Boss", "hash", UserRole.Admin);
        Assert.Equal("boss@hotel.io", admin.Email);
        Assert.True(admin.IsAdmin);
        Assert.False(AppUser.Create("e@hotel.io", "E", "hash", UserRole.Employee).IsAdmin);
        Assert.Throws<InvalidRequest>(() => AppUser.Create("nope", "X", "hash", UserRole.Employee));
    }

    [Fact] public void An_email_needs_an_at_and_the_password_needs_eight_characters()
    {
        Assert.Equal("a@b.c", EmailAddress.Normalize(" A@B.C "));
        Assert.Throws<InvalidRequest>(() => EmailAddress.Normalize("ab.c"));
        PasswordPolicy.EnsureAcceptable("longpassword");
        Assert.Throws<InvalidRequest>(() => PasswordPolicy.EnsureAcceptable("short"));
    }
}
