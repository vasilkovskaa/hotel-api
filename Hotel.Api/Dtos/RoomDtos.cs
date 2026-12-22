namespace Hotel.Api.Dtos;

public record RoomDto(
    int Id,
    int RoomTypeId,
    string Number,
    int Floor,
    decimal PricePerNight,
    int Capacity);

public record SaveRoomDto(
    int RoomTypeId,
    string Number,
    int Floor,
    decimal PricePerNight,
    int Capacity);