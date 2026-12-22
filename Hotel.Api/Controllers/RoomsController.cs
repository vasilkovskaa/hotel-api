using Hotel.Api.Dtos;
using Hotel.Api.Mappings;
using Hotel.DAL.Data;
using Hotel.DAL.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Api.Controllers;

[ApiController]
[Route("api/rooms")]
public class RoomsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<RoomDto>>> GetAll()
    {
        var rooms = await db.Rooms.AsNoTracking()
            .OrderBy(r => r.Floor).ThenBy(r => r.Number)
            .ToListAsync();
        return rooms.Select(r => r.ToDto()).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RoomDto>> GetById(int id)
    {
        var room = await db.Rooms.FindAsync(id);
        if (room is null) return NotFound();
        return room.ToDto();
    }

    [HttpPost]
    public async Task<ActionResult<RoomDto>> Create(SaveRoomDto dto)
    {
        if (!await db.RoomTypes.AnyAsync(t => t.Id == dto.RoomTypeId))
            return Problem("Такого типу номера не існує.", statusCode: 404);

        if (await db.Rooms.AnyAsync(r => r.Number == dto.Number))
            return Problem($"Номер кімнати {dto.Number} вже зайнятий.", statusCode: 409);

        var room = new Room();
        room.Apply(dto);
        db.Rooms.Add(room);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = room.Id }, room.ToDto());
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SaveRoomDto dto)
    {
        var room = await db.Rooms.FindAsync(id);
        if (room is null) return NotFound();

        if (!await db.RoomTypes.AnyAsync(t => t.Id == dto.RoomTypeId))
            return Problem("Такого типу номера не існує.", statusCode: 404);

        if (await db.Rooms.AnyAsync(r => r.Number == dto.Number && r.Id != id))
            return Problem($"Номер кімнати {dto.Number} вже зайнятий.", statusCode: 409);

        room.Apply(dto);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var room = await db.Rooms.FindAsync(id);
        if (room is null) return NotFound();

        if (await db.Rooms.AnyAsync(r => r.Id == id && r.BookingRooms.Any()))
            return Problem("Не можна видалити номер, який є в бронюваннях.", statusCode: 409);

        db.Rooms.Remove(room);
        await db.SaveChangesAsync();
        return NoContent();
    }
}