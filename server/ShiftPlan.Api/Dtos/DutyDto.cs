using System.ComponentModel.DataAnnotations;

namespace ShiftPlan.Api.Dtos;

public sealed record DutyDto(
    [Required(ErrorMessage = "Görev kodu zorunludur.")]
    [StringLength(10, ErrorMessage = "Görev kodu en fazla 10 karakter olabilir.")]
    string Code,
    [Required(ErrorMessage = "Görev adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Görev adı en fazla 100 karakter olabilir.")]
    string Name);
