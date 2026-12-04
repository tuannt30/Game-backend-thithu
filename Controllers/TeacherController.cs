using System.Security.Claims;
using GameBackEndExam.Data;
using GameBackEndExam.Dtos;
using GameBackEndExam.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameBackEndExam.Controllers;

[ApiController]
[Route("api/teacher")]
[Authorize(Roles = "Teacher")]
public class TeacherController : ControllerBase
{
    private readonly AppDbContext _db;

    public TeacherController(AppDbContext db) => _db = db;

    private int TeacherId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Danh sách lớp do giảng viên đang đăng nhập phụ trách.</summary>
    [HttpGet("classes")]
    public async Task<ActionResult<List<ClassDto>>> GetClasses()
    {
        var classes = await _db.Classes
            .Where(c => c.TeacherId == TeacherId)
            .OrderBy(c => c.ClassCode)
            .Select(c => new ClassDto
            {
                ClassId = c.ClassId,
                ClassCode = c.ClassCode,
                ClassName = c.ClassName,
                StudentCount = c.Students.Count
            })
            .ToListAsync();

        return Ok(classes);
    }

    /// <summary>Tạo lớp mới, tự động gán cho giảng viên đang đăng nhập.</summary>
    [HttpPost("classes")]
    public async Task<ActionResult<ClassDto>> CreateClass(CreateClassRequest request)
    {
        var code = request.ClassCode.Trim();
        if (await _db.Classes.AnyAsync(c => c.ClassCode == code))
            return Conflict(new { message = $"ClassCode '{code}' đã tồn tại." });

        var cls = new Class { ClassCode = code, ClassName = request.ClassName.Trim(), TeacherId = TeacherId };
        _db.Classes.Add(cls);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetClasses), new ClassDto
        {
            ClassId = cls.ClassId,
            ClassCode = cls.ClassCode,
            ClassName = cls.ClassName,
            StudentCount = 0
        });
    }

    /// <summary>Cập nhật ClassName của lớp mình phụ trách.</summary>
    [HttpPut("classes/{classId:int}")]
    public async Task<IActionResult> UpdateClass(int classId, UpdateClassRequest request)
    {
        var (cls, error) = await FindOwnedClassAsync(classId);
        if (error is not null) return error;

        cls!.ClassName = request.ClassName.Trim();
        await _db.SaveChangesAsync();
        return Ok(new { message = "Cập nhật lớp học thành công." });
    }

    /// <summary>Xóa lớp (chỉ khi lớp không còn sinh viên).</summary>
    [HttpDelete("classes/{classId:int}")]
    public async Task<IActionResult> DeleteClass(int classId)
    {
        var (cls, error) = await FindOwnedClassAsync(classId);
        if (error is not null) return error;

        var studentCount = await _db.Students.CountAsync(s => s.ClassId == classId);
        if (studentCount > 0)
            return BadRequest(new { message = $"Không thể xóa: lớp còn {studentCount} sinh viên." });

        _db.Classes.Remove(cls!);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Xóa lớp học thành công." });
    }

    /// <summary>Danh sách sinh viên của lớp, tìm gần đúng theo MSSV hoặc FullName.</summary>
    [HttpGet("classes/{classId:int}/students")]
    public async Task<ActionResult<List<StudentDto>>> GetStudents(int classId, [FromQuery] string? search)
    {
        var cls = await _db.Classes.FirstOrDefaultAsync(c => c.ClassId == classId);
        if (cls is null) return NotFound(new { message = "Không tìm thấy lớp học." });
        if (cls.TeacherId != TeacherId) return Forbid();

        var query = _db.Students.Where(s => s.ClassId == classId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();
            query = query.Where(s => s.MSSV.Contains(keyword) || s.FullName.Contains(keyword));
        }

        var students = await query
            .OrderBy(s => s.MSSV)
            .Select(s => new StudentDto
            {
                StudentId = s.StudentId,
                MSSV = s.MSSV,
                FullName = s.FullName,
                DateOfBirth = s.DateOfBirth,
                Email = s.Email
            })
            .ToListAsync();

        return Ok(students);
    }

    /// <summary>Thêm sinh viên vào lớp; mật khẩu mặc định Abc@123.</summary>
    [HttpPost("classes/{classId:int}/students")]
    public async Task<ActionResult<StudentDto>> AddStudent(int classId, CreateStudentRequest request)
    {
        var cls = await _db.Classes.FirstOrDefaultAsync(c => c.ClassId == classId);
        if (cls is null) return NotFound(new { message = "Không tìm thấy lớp học." });
        if (cls.TeacherId != TeacherId) return Forbid();

        var code = request.MSSV.Trim();
        if (await _db.Students.AnyAsync(s => s.MSSV == code))
            return Conflict(new { message = $"MSSV '{code}' đã tồn tại." });
        if (request.DateOfBirth == default)
            return BadRequest(new { message = "DateOfBirth là bắt buộc." });

        var student = new Student
        {
            MSSV = code,
            FullName = request.FullName.Trim(),
            DateOfBirth = request.DateOfBirth,
            Email = request.Email.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(DbSeeder.DefaultPassword),
            ClassId = classId
        };

        _db.Students.Add(student);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetStudents), new { classId }, new StudentDto
        {
            StudentId = student.StudentId,
            MSSV = student.MSSV,
            FullName = student.FullName,
            DateOfBirth = student.DateOfBirth,
            Email = student.Email
        });
    }

    /// <summary>Cập nhật FullName, DateOfBirth, Email (không cho sửa MSSV).</summary>
    [HttpPut("students/{studentId:int}")]
    public async Task<IActionResult> UpdateStudent(int studentId, UpdateStudentRequest request)
    {
        var (student, error) = await FindOwnedStudentAsync(studentId);
        if (error is not null) return error;
        if (request.DateOfBirth == default)
            return BadRequest(new { message = "DateOfBirth là bắt buộc." });

        student!.FullName = request.FullName.Trim();
        student.DateOfBirth = request.DateOfBirth;
        student.Email = request.Email.Trim();
        await _db.SaveChangesAsync();
        return Ok(new { message = "Cập nhật sinh viên thành công." });
    }

    /// <summary>Chuyển sinh viên sang lớp khác cũng do giảng viên này phụ trách.</summary>
    [HttpPut("students/{studentId:int}/transfer")]
    public async Task<IActionResult> TransferStudent(int studentId, TransferStudentRequest request)
    {
        var (student, error) = await FindOwnedStudentAsync(studentId);
        if (error is not null) return error;

        var target = await _db.Classes.FirstOrDefaultAsync(c => c.ClassId == request.TargetClassId);
        if (target is null) return NotFound(new { message = "Không tìm thấy lớp đích." });
        if (target.TeacherId != TeacherId) return Forbid();
        if (target.ClassId == student!.ClassId)
            return BadRequest(new { message = "Sinh viên đã ở trong lớp này." });

        student.ClassId = target.ClassId;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Chuyển lớp thành công." });
    }

    /// <summary>Xóa sinh viên khỏi hệ thống (chỉ sinh viên thuộc lớp mình phụ trách).</summary>
    [HttpDelete("students/{studentId:int}")]
    public async Task<IActionResult> DeleteStudent(int studentId)
    {
        var (student, error) = await FindOwnedStudentAsync(studentId);
        if (error is not null) return error;

        _db.Students.Remove(student!);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Xóa sinh viên thành công." });
    }

    /// <summary>Đặt lại mật khẩu sinh viên về Abc@123.</summary>
    [HttpPut("students/{studentId:int}/reset-password")]
    public async Task<IActionResult> ResetStudentPassword(int studentId)
    {
        var (student, error) = await FindOwnedStudentAsync(studentId);
        if (error is not null) return error;

        student!.PasswordHash = BCrypt.Net.BCrypt.HashPassword(DbSeeder.DefaultPassword);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Đặt lại mật khẩu về Abc@123 thành công." });
    }

    private async Task<(Class? cls, IActionResult? error)> FindOwnedClassAsync(int classId)
    {
        var cls = await _db.Classes.FirstOrDefaultAsync(c => c.ClassId == classId);
        if (cls is null) return (null, NotFound(new { message = "Không tìm thấy lớp học." }));
        if (cls.TeacherId != TeacherId) return (null, Forbid());
        return (cls, null);
    }

    private async Task<(Student? student, IActionResult? error)> FindOwnedStudentAsync(int studentId)
    {
        var student = await _db.Students.Include(s => s.Class).FirstOrDefaultAsync(s => s.StudentId == studentId);
        if (student is null) return (null, NotFound(new { message = "Không tìm thấy sinh viên." }));
        if (student.Class.TeacherId != TeacherId) return (null, Forbid());
        return (student, null);
    }
}
