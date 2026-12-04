using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using GameBackEndExam.Data;
using GameBackEndExam.Dtos;
using GameBackEndExam.Models;
using GameBackEndExam.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameBackEndExam.Controllers;

[ApiController]
[Route("api/auth")]
[Authorize]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly JwtTokenService _jwt;
    private readonly TokenBlacklistService _blacklist;

    public AuthController(AppDbContext db, JwtTokenService jwt, TokenBlacklistService blacklist)
    {
        _db = db;
        _jwt = jwt;
        _blacklist = blacklist;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Đăng nhập bằng MSGV (Giảng viên) hoặc MSSV (Sinh viên).</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var username = request.Username.Trim();

        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.MSGV == username);
        if (teacher is not null)
        {
            if (!BCrypt.Net.BCrypt.Verify(request.Password, teacher.PasswordHash))
                return Unauthorized(new { message = "Sai tài khoản hoặc mật khẩu." });

            return Ok(BuildResponse(teacher.TeacherId, teacher.MSGV, "Teacher", teacher.FullName));
        }

        var student = await _db.Students.FirstOrDefaultAsync(s => s.MSSV == username);
        if (student is not null && BCrypt.Net.BCrypt.Verify(request.Password, student.PasswordHash))
            return Ok(BuildResponse(student.StudentId, student.MSSV, "Student", student.FullName));

        return Unauthorized(new { message = "Sai tài khoản hoặc mật khẩu." });
    }

    /// <summary>Thông tin cá nhân của tài khoản đang đăng nhập (không có PasswordHash).</summary>
    [HttpGet("profile")]
    [HttpGet("/api/users/me")]
    public async Task<ActionResult<ProfileDto>> GetProfile()
    {
        if (User.IsInRole("Teacher"))
        {
            var teacher = await _db.Teachers.FindAsync(CurrentUserId);
            if (teacher is null) return NotFound(new { message = "Không tìm thấy giảng viên." });

            return Ok(new ProfileDto
            {
                Role = "Teacher",
                UserId = teacher.TeacherId,
                Code = teacher.MSGV,
                FullName = teacher.FullName,
                Email = teacher.Email
            });
        }

        var student = await _db.Students.Include(s => s.Class).FirstOrDefaultAsync(s => s.StudentId == CurrentUserId);
        if (student is null) return NotFound(new { message = "Không tìm thấy sinh viên." });

        return Ok(new ProfileDto
        {
            Role = "Student",
            UserId = student.StudentId,
            Code = student.MSSV,
            FullName = student.FullName,
            Email = student.Email,
            DateOfBirth = student.DateOfBirth,
            ClassId = student.ClassId,
            ClassCode = student.Class.ClassCode,
            ClassName = student.Class.ClassName
        });
    }

    /// <summary>Đổi mật khẩu của tài khoản đang đăng nhập.</summary>
    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        if (User.IsInRole("Teacher"))
        {
            var teacher = await _db.Teachers.FindAsync(CurrentUserId);
            if (teacher is null) return NotFound(new { message = "Không tìm thấy giảng viên." });
            if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, teacher.PasswordHash))
                return BadRequest(new { message = "Mật khẩu hiện tại không đúng." });

            teacher.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        }
        else
        {
            var student = await _db.Students.FindAsync(CurrentUserId);
            if (student is null) return NotFound(new { message = "Không tìm thấy sinh viên." });
            if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, student.PasswordHash))
                return BadRequest(new { message = "Mật khẩu hiện tại không đúng." });

            student.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        }

        await _db.SaveChangesAsync();
        return Ok(new { message = "Đổi mật khẩu thành công." });
    }

    /// <summary>Đăng xuất: thu hồi token hiện tại (token cũ không dùng lại được).</summary>
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        var jti = User.FindFirstValue(JwtRegisteredClaimNames.Jti);
        if (string.IsNullOrEmpty(jti))
            return BadRequest(new { message = "Token không hợp lệ." });

        var exp = User.FindFirstValue(JwtRegisteredClaimNames.Exp);
        var expiresAt = long.TryParse(exp, out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime
            : DateTime.UtcNow.AddHours(2);

        _blacklist.Revoke(jti, expiresAt);
        return Ok(new { message = "Đăng xuất thành công. Token đã bị thu hồi." });
    }

    private LoginResponse BuildResponse(int id, string code, string role, string fullName)
    {
        var (token, expiresAt) = _jwt.CreateToken(id, code, role, fullName);
        return new LoginResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            Role = role,
            UserId = id,
            Code = code,
            FullName = fullName
        };
    }
}
