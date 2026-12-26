using Hotel.Api.Dtos;
using Hotel.Api.Errors;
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
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RoomTypeDto>>> GetAll()
    {
        var types = await db.RoomTypes.AsNoTracking().OrderBy(t => t.Name).ToListAsync();
        return types.Select(t => t.ToDto()).ToList();
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomTypeDto>> GetById(int id)
    {
        var type = await db.RoomTypes.FindAsync(id)
            ?? throw new NotFoundException("Тип номера", id);
        return type.ToDto();
    }

    [HttpGet("{id:int}/rooms")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<RoomDto>>> GetRooms(int id)
    {
        if (!await db.RoomTypes.AnyAsync(t => t.Id == id))
            throw new NotFoundException("Тип номера", id);

        var rooms = await db.Rooms.AsNoTracking()
            .Where(r => r.RoomTypeId == id)
            .OrderBy(r => r.Floor).ThenBy(r => r.Number)
            .ToListAsync();
        return rooms.Select(r => r.ToDto()).ToList();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoomTypeDto>> Create(SaveRoomTypeDto dto)
    {
        if (await db.RoomTypes.AnyAsync(t => t.Name == dto.Name))
            throw new ConflictException("Тип номера з такою назвою вже існує.");

        var type = new RoomType();
        type.Apply(dto);
        db.RoomTypes.Add(type);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = type.Id }, type.ToDto());
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, SaveRoomTypeDto dto)
    {
        var type = await db.RoomTypes.FindAsync(id)
            ?? throw new NotFoundException("Тип номера", id);

        if (await db.RoomTypes.AnyAsync(t => t.Name == dto.Name && t.Id != id))
            throw new ConflictException("Тип номера з такою назвою вже існує.");

        type.Apply(dto);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var type = await db.RoomTypes.FindAsync(id)
            ?? throw new NotFoundException("Тип номера", id);

        if (await db.Rooms.AnyAsync(r => r.RoomTypeId == id))
            throw new ConflictException("Не можна видалити тип, поки в ньому є номери.");

        db.RoomTypes.Remove(type);
        await db.SaveChangesAsync();
        return NoContent();
    }
}