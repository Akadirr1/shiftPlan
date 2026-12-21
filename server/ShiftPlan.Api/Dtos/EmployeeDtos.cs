using System.ComponentModel.DataAnnotations;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Dtos;

public sealed record EmployeeDto(
    int Id,
    string Code,
    string FullName,
    UserRole Role,
    bool IsActive,
    IReadOnlyList<string> Duties,
    DateOnly? CycleStart);

public sealed record CreateEmployeeRequest(
    [Required(ErrorMessage = "Çalışan kodu zorunludur.")]
    [StringLength(20, ErrorMessage = "Çalışan kodu en fazla 20 karakter olabilir.")]
    string Code,
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    string FullName,
    [Required(ErrorMessage = "Parola zorunludur.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Parola 8 ile 128 karakter arasında olmalıdır.")]
    string Password,
    [Required(ErrorMessage = "Rol zorunludur.")]
    [EnumDataType(typeof(UserRole), ErrorMessage = "Rol geçersiz.")]
    UserRole? Role,
    [Required(ErrorMessage = "Görev listesi zorunludur.")]
    IReadOnlyList<string> Duties,
    DateOnly? CycleStart);

public sealed record UpdateEmployeeRequest(
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    string FullName,
    [Required(ErrorMessage = "Aktiflik bilgisi zorunludur.")]
    bool? IsActive,
    [Required(ErrorMessage = "Görev listesi zorunludur.")]
    IReadOnlyList<string> Duties,
    DateOnly? CycleStart);
