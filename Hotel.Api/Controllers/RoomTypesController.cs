using Hotel.Api.Dtos;
using Hotel.Api.Mappings;
using Hotel.DAL.Data;
using Hotel.DAL.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Api.Controllers;

[ApiController]
[Route("api/room-types")]
public class RoomTypesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<RoomTypeDto>>> GetAll()
    {
        var types = await db.RoomTypes.AsNoTracking().OrderBy(t => t.Name).ToListAsync();
        return types.Select(t => t.ToDto()).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RoomTypeDto>> GetById(int id)
    {
        var type = await db.RoomTypes.FindAsync(id);
        if (type is null) return NotFound();
        return type.ToDto();
    }

    [HttpGet("{id:int}/rooms")]
    public async Task<ActionResult<List<RoomDto>>> GetRooms(int id)
    {
        if (!await db.RoomTypes.AnyAsync(t => t.Id == id)) return NotFound();

        var rooms = await db.Rooms.AsNoTracking()
            .Where(r => r.RoomTypeId == id)
            .OrderBy(r => r.Floor).ThenBy(r => r.Number)
            .ToListAsync();
        return rooms.Select(r => r.ToDto()).ToList();
    }

    [HttpPost]
    public async Task<ActionResult<RoomTypeDto>> Create(SaveRoomTypeDto dto)
    {
        if (await db.RoomTypes.AnyAsync(t => t.Name == dto.Name))
            return Problem("Тип номера з такою назвою вже існує.", statusCode: 409);

        var type = new RoomType();
        type.Apply(dto);
        db.RoomTypes.Add(type);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = type.Id }, type.ToDto());
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SaveRoomTypeDto dto)
    {
        var type = await db.RoomTypes.FindAsync(id);
        if (type is null) return NotFound();

        if (await db.RoomTypes.AnyAsync(t => t.Name == dto.Name && t.Id != id))
            return Problem("Тип номера з такою назвою вже існує.", statusCode: 409);

        type.Apply(dto);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var type = await db.RoomTypes.FindAsync(id);
        if (type is null) return NotFound();

        if (await db.Rooms.AnyAsync(r => r.RoomTypeId == id))
            return Problem("Не можна видалити тип, поки в ньому є номери.", statusCode: 409);

        db.RoomTypes.Remove(type);
        await db.SaveChangesAsync();
        return NoContent();
    }
}