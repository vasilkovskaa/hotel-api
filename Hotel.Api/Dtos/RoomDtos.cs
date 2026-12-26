using System.ComponentModel.DataAnnotations;

namespace Hotel.Api.Dtos;

public record RoomDto(
    int Id,
    int RoomTypeId,
    string Number,
    int Floor,
    decimal PricePerNight,
    int Capacity);

public record SaveRoomDto(
    [Range(1, int.MaxValue)] int RoomTypeId,
    [RegularExpression(@"^\d{3,4}$", ErrorMessage = "Номер кімнати має містити 3 або 4 цифри")] string Number,
    [Range(0, 50)] int Floor,
    [Range(0.01, 1_000_000)] decimal PricePerNight,
    [Range(1, 6)] int Capacity);

public record RoomListItemDto(
    int Id, string Number, string RoomTypeName, int Floor, decimal PricePerNight, int Capacity);

public record RoomDetailsDto(
    int Id, string Number, int Floor, decimal PricePerNight, int Capacity,
    int RoomTypeId, string RoomTypeName);

public class RoomQuery : PageQuery
{
    public int? RoomTypeId { get; set; }

    [Range(1, 6)]
    public int? MinCapacity { get; set; }

    [RegularExpression("^(pricePerNight|floor)$", ErrorMessage = "sortBy: pricePerNight або floor")]
    public string? SortBy { get; set; }
}