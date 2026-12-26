using System.ComponentModel.DataAnnotations;

namespace Hotel.Api.Dtos;

// відповідь клієнту
public record RoomTypeDto(int Id, string Name, string? Description);

// запит на створення або зміну (без Id)
public record SaveRoomTypeDto(
    [StringLength(100, MinimumLength = 2)] string Name,
    [StringLength(500)] string? Description);