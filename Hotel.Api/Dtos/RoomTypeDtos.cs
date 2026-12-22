namespace Hotel.Api.Dtos;

// відповідь клієнту
public record RoomTypeDto(int Id, string Name, string? Description);

// запит на створення або зміну (без Id)
public record SaveRoomTypeDto(string Name, string? Description);