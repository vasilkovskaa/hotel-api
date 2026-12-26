using Hotel.Api.Dtos;
using Hotel.Api.Errors;
using Hotel.Api.Extensions;
using Hotel.DAL.Data;
using Hotel.DAL.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Api.Controllers;

[ApiController]
[Route("api/bookings")]
public class BookingsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<BookingListItemDto>>> GetAll(
        [FromQuery] BookingQuery query, CancellationToken ct)
    {
        IQueryable<Booking> bookings = db.Set<Booking>();

        if (query.Status is not null)
            bookings = bookings.Where(b => b.Status == query.Status);

        if (query.GuestId is not null)
            bookings = bookings.Where(b => b.GuestId == query.GuestId);

        var sorted = query.Desc
            ? bookings.OrderByDescending(b => b.CheckIn)
            : bookings.OrderBy(b => b.CheckIn);

        var page = await sorted
            .ThenBy(b => b.Id)
            .Select(b => new
            {
                b.Id,
                GuestName = b.Guest.FullName,
                b.CheckIn,
                b.CheckOut,
                b.Status,
                Prices = b.Rooms.Select(r => r.PricePerNight).ToList()
            })
            .ToPagedResultAsync(query, ct);

        var items = page.Items.Select(b =>
        {
            var nights = b.CheckOut.DayNumber - b.CheckIn.DayNumber;
            return new BookingListItemDto(
                b.Id, b.GuestName, b.CheckIn, b.CheckOut,
                nights, b.Prices.Count, b.Prices.Sum() * nights, b.Status);
        }).ToList();

        return new PagedResult<BookingListItemDto>(items, page.Page, page.PageSize, page.TotalCount);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingDetailsDto>> GetById(int id, CancellationToken ct)
    {
        return await LoadDetailsAsync(id, ct);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingDetailsDto>> Create(CreateBookingDto dto, CancellationToken ct)
    {
        if (!await db.Set<Guest>().AnyAsync(g => g.Id == dto.GuestId, ct))
            throw new NotFoundException("Гість", dto.GuestId);

        var booking = new Booking
        {
            GuestId = dto.GuestId,
            CheckIn = dto.CheckIn,
            CheckOut = dto.CheckOut,
            CreatedAt = DateTime.UtcNow,
            Status = BookingStatus.Booked
        };
        db.Set<Booking>().Add(booking);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = booking.Id },
            await LoadDetailsAsync(booking.Id, ct));
    }

    [HttpPost("{id:int}/rooms")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookingRoomDto>> AddRoom(
        int id, AddBookingRoomDto dto, CancellationToken ct)
    {
        var booking = await FindBookingAsync(id, ct);
        EnsureEditable(booking);

        var room = await db.Rooms.Include(r => r.RoomType)
            .FirstOrDefaultAsync(r => r.Id == dto.RoomId, ct)
            ?? throw new NotFoundException("Номер", dto.RoomId);

        var line = new BookingRoom
        {
            BookingId = booking.Id,
            RoomId = room.Id,
            GuestsCount = dto.GuestsCount,
            PricePerNight = room.PricePerNight
        };
        db.Set<BookingRoom>().Add(line);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = booking.Id },
            new BookingRoomDto(line.Id, room.Id, room.Number, room.RoomType.Name,
                line.GuestsCount, line.PricePerNight));
    }

    [HttpPut("{id:int}/rooms/{lineId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateRoom(
        int id, int lineId, UpdateBookingRoomDto dto, CancellationToken ct)
    {
        var booking = await FindBookingAsync(id, ct);
        EnsureEditable(booking);

        var line = await FindLineAsync(id, lineId, ct);
        line.GuestsCount = dto.GuestsCount;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}/rooms/{lineId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveRoom(int id, int lineId, CancellationToken ct)
    {
        var booking = await FindBookingAsync(id, ct);
        EnsureEditable(booking);

        var line = await FindLineAsync(id, lineId, ct);
        db.Set<BookingRoom>().Remove(line);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{id:int}/check-in")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> CheckIn(int id, CancellationToken ct) =>
        ChangeStatusAsync(id, BookingStatus.Booked, BookingStatus.CheckedIn, ct);

    [HttpPost("{id:int}/check-out")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> CheckOut(int id, CancellationToken ct) =>
        ChangeStatusAsync(id, BookingStatus.CheckedIn, BookingStatus.CheckedOut, ct);

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Cancel(int id, CancellationToken ct) =>
        ChangeStatusAsync(id, BookingStatus.Booked, BookingStatus.Cancelled, ct);

    private async Task<BookingDetailsDto> LoadDetailsAsync(int id, CancellationToken ct)
    {
        var b = await db.Set<Booking>()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id,
                x.GuestId,
                GuestName = x.Guest.FullName,
                x.CheckIn,
                x.CheckOut,
                x.CreatedAt,
                x.Status,
                Rooms = x.Rooms.OrderBy(r => r.Id)
                    .Select(r => new BookingRoomDto(
                        r.Id, r.RoomId, r.Room.Number, r.Room.RoomType.Name,
                        r.GuestsCount, r.PricePerNight))
                    .ToList()
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Бронювання", id);

        var nights = b.CheckOut.DayNumber - b.CheckIn.DayNumber;

        return new BookingDetailsDto(
            b.Id, b.GuestId, b.GuestName, b.CheckIn, b.CheckOut, nights,
            b.CreatedAt, b.Status, b.Rooms, b.Rooms.Sum(r => r.PricePerNight) * nights);
    }

    private async Task<Booking> FindBookingAsync(int id, CancellationToken ct) =>
        await db.Set<Booking>().FindAsync([id], ct)
            ?? throw new NotFoundException("Бронювання", id);

    private async Task<BookingRoom> FindLineAsync(int bookingId, int lineId, CancellationToken ct) =>
        await db.Set<BookingRoom>()
            .FirstOrDefaultAsync(r => r.Id == lineId && r.BookingId == bookingId, ct)
            ?? throw new NotFoundException("Позиція бронювання", lineId);

    private static void EnsureEditable(Booking booking)
    {
        if (booking.Status != BookingStatus.Booked)
            throw new ConflictException(
                $"Номери можна змінювати лише в статусі Booked, поточний статус: {booking.Status}");
    }

    private async Task<IActionResult> ChangeStatusAsync(
        int id, BookingStatus from, BookingStatus to, CancellationToken ct)
    {
        var booking = await FindBookingAsync(id, ct);
        if (booking.Status != from)
            throw new ConflictException($"Перехід {booking.Status} → {to} недопустимий");

        booking.Status = to;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}