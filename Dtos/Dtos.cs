using System.ComponentModel.DataAnnotations;

namespace GameBackEndExam.Dtos;

public class LoginRequest
{
    [Required(ErrorMessage = "Username (MSGV/MSSV) là bắt buộc.")]
    public string Username { get; set; } = null!;

    [Required(ErrorMessage = "Password là bắt buộc.")]
    public string Password { get; set; } = null!;
}

public class LoginResponse
{
    public string Token { get; set; } = null!;
    public string TokenType { get; set; } = "Bearer";
    public DateTime ExpiresAt { get; set; }
    public string Role { get; set; } = null!;
    public int UserId { get; set; }
    public string Code { get; set; } = null!;
    public string FullName { get; set; } = null!;
}

public class ProfileDto
{
    public string Role { get; set; } = null!;
    public int UserId { get; set; }
    public string Code { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public DateOnly? DateOfBirth { get; set; }
    public int? ClassId { get; set; }
    public string? ClassCode { get; set; }
    public string? ClassName { get; set; }
}

public class ChangePasswordRequest
{
    [Required(ErrorMessage = "CurrentPassword là bắt buộc.")]
    public string CurrentPassword { get; set; } = null!;

    [Required(ErrorMessage = "NewPassword là bắt buộc.")]
    [MinLength(6, ErrorMessage = "NewPassword phải có ít nhất 6 ký tự.")]
    public string NewPassword { get; set; } = null!;
}

public class ClassDto
{
    public int ClassId { get; set; }
    public string ClassCode { get; set; } = null!;
    public string ClassName { get; set; } = null!;
    public int StudentCount { get; set; }
}

public class CreateClassRequest
{
    [Required(ErrorMessage = "ClassCode là bắt buộc.")]
    [StringLength(20)]
    public string ClassCode { get; set; } = null!;

    [Required(ErrorMessage = "ClassName là bắt buộc.")]
    [StringLength(100)]
    public string ClassName { get; set; } = null!;
}

public class UpdateClassRequest
{
    [Required(ErrorMessage = "ClassName là bắt buộc.")]
    [StringLength(100)]
    public string ClassName { get; set; } = null!;
}

public class StudentDto
{
    public int StudentId { get; set; }
    public string MSSV { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public DateOnly DateOfBirth { get; set; }
    public string Email { get; set; } = null!;
}

public class CreateStudentRequest
{
    [Required(ErrorMessage = "MSSV là bắt buộc.")]
    [StringLength(10)]
    public string MSSV { get; set; } = null!;

    [Required(ErrorMessage = "FullName là bắt buộc.")]
    [StringLength(100)]
    public string FullName { get; set; } = null!;

    public DateOnly DateOfBirth { get; set; }

    [Required(ErrorMessage = "Email là bắt buộc.")]
    [EmailAddress]
    [StringLength(100)]
    public string Email { get; set; } = null!;
}

public class UpdateStudentRequest
{
    [Required(ErrorMessage = "FullName là bắt buộc.")]
    [StringLength(100)]
    public string FullName { get; set; } = null!;

    public DateOnly DateOfBirth { get; set; }

    [Required(ErrorMessage = "Email là bắt buộc.")]
    [EmailAddress]
    [StringLength(100)]
    public string Email { get; set; } = null!;
}

public class TransferStudentRequest
{
    [Required(ErrorMessage = "TargetClassId là bắt buộc.")]
    public int TargetClassId { get; set; }
}

public class TeacherInfoDto
{
    public string MSGV { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
}

public class MyClassDto
{
    public int ClassId { get; set; }
    public string ClassCode { get; set; } = null!;
    public string ClassName { get; set; } = null!;
    public TeacherInfoDto Teacher { get; set; } = null!;
}

public class ClassmateDto
{
    public string MSSV { get; set; } = null!;
    public string FullName { get; set; } = null!;
}
