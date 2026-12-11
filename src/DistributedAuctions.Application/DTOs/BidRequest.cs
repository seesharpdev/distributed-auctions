namespace DistributedAuctions.Application.DTOs;

using System.ComponentModel.DataAnnotations;

public record BidRequest(
    [Required(ErrorMessage = "Lot ID is required")]
    Guid LotId,

    [Required]
    [Range(0.01, 1000000000, ErrorMessage = "Amount must be between €0.01 and €1 billion")]
    decimal Amount
);

