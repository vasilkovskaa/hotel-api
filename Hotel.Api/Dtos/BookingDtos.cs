using System.ComponentModel.DataAnnotations;
using Hotel.DAL.Entities;

namespace Hotel.Api.Dtos;

// рядок списку
public record BookingListItemDto(
    int Id, string GuestName, DateOnly CheckIn, DateOnly CheckOut,
    int Nights, int RoomsCount, decimal Total, BookingStatus Status);

// номер у бронюванні
public record BookingRoomDto(
    int Id, int RoomId, string RoomNumber, string RoomTypeName,
    int GuestsCount, decimal PricePerNight);

// деталі бронювання
public record BookingDetailsDto(
    int Id, int GuestId, string GuestName, DateOnly CheckIn, DateOnly CheckOut,
    int Nights, DateTime CreatedAt, BookingStatus Status,
    List<BookingRoomDto> Rooms, decimal Total);

public class BookingQuery : PageQuery
{
    public BookingStatus? Status { get; set; }
    public int? GuestId { get; set; }
}

public record CreateBookingDto(
    [Range(1, int.MaxValue)] int GuestId,
    DateOnly CheckIn,
    DateOnly CheckOut) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CheckOut <= CheckIn)
        {
            yield return new ValidationResult(
                "Дата виїзду має бути пізніше за дату заїзду", [nameof(CheckOut)]);
        }
    }
}

public record AddBookingRoomDto(
    [Range(1, int.MaxValue)] int RoomId,
    [Range(1, 10)] int GuestsCount);

public record UpdateBookingRoomDto(
    [Range(1, 10)] int GuestsCount);