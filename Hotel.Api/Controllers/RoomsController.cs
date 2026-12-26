using Hotel.Api.Dtos;
using Hotel.Api.Mappings;
using Hotel.DAL.Data;
using Hotel.DAL.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Hotel.Api.Errors;
using Hotel.Api.Extensions;

namespace Hotel.Api.Controllers;

[ApiController]
[Route("api/rooms")]
public class RoomsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<RoomListItemDto>>> GetAll(
        [FromQuery] RoomQuery query, CancellationToken ct)
    {
        IQueryable<Room> rooms = db.Rooms;

        if (query.RoomTypeId is not null)
            rooms = rooms.Where(r => r.RoomTypeId == query.RoomTypeId);

        if (query.MinCapacity is not null)
            rooms = rooms.Where(r => r.Capacity >= query.MinCapacity);

        var sorted = (query.SortBy, query.Desc) switch
        {
            ("pricePerNight", false) => rooms.OrderBy(r => r.PricePerNight),
            ("pricePerNight", true) => rooms.OrderByDescending(r => r.PricePerNight),
            (_, true) => rooms.OrderByDescending(r => r.Floor),
            _ => rooms.OrderBy(r => r.Floor)
        };

        return await sorted
            .ThenBy(r => r.Id)
            .Select(r => new RoomListItemDto(
                r.Id, r.Number, r.RoomType.Name, r.Floor, r.PricePerNight, r.Capacity))
            .ToPagedResultAsync(query, ct);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomDetailsDto>> GetById(int id, CancellationToken ct)
    {
        var room = await db.Rooms
            .Where(r => r.Id == id)
            .Select(r => new RoomDetailsDto(
                r.Id, r.Number, r.Floor, r.PricePerNight, r.Capacity,
                r.RoomTypeId, r.RoomType.Name))
            .FirstOrDefaultAsync(ct);

        return room ?? throw new NotFoundException("Номер", id);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoomDto>> Create(SaveRoomDto dto)
    {
        if (!await db.RoomTypes.AnyAsync(t => t.Id == dto.RoomTypeId))
            throw new NotFoundException("Тип номера", dto.RoomTypeId);

        if (await db.Rooms.AnyAsync(r => r.Number == dto.Number))
            throw new ConflictException($"Номер кімнати {dto.Number} вже зайнятий.");

        var room = new Room();
        room.Apply(dto);
        db.Rooms.Add(room);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = room.Id }, room.ToDto());
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, SaveRoomDto dto)
    {
        var room = await db.Rooms.FindAsync(id)
            ?? throw new NotFoundException("Номер", id);

        if (!await db.RoomTypes.AnyAsync(t => t.Id == dto.RoomTypeId))
            throw new NotFoundException("Тип номера", dto.RoomTypeId);

        if (await db.Rooms.AnyAsync(r => r.Number == dto.Number && r.Id != id))
            throw new ConflictException($"Номер кімнати {dto.Number} вже зайнятий.");

        room.Apply(dto);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var room = await db.Rooms.FindAsync(id)
            ?? throw new NotFoundException("Номер", id);

        if (await db.Rooms.AnyAsync(r => r.Id == id && r.BookingRooms.Any()))
            throw new ConflictException("Не можна видалити номер, який є в бронюваннях.");

        db.Rooms.Remove(room);
        await db.SaveChangesAsync();
        return NoContent();
    }
}