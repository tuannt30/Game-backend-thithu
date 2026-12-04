using System.Security.Claims;
using GameBackEndExam.Data;
using GameBackEndExam.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameBackEndExam.Controllers;

[ApiController]
[Route("api/student")]
[Authorize(Roles = "Student")]
public class StudentController : ControllerBase
{
    private readonly AppDbContext _db;

    public StudentController(AppDbContext db) => _db = db;

    private int StudentId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Lớp hiện tại của sinh viên và thông tin giảng viên phụ trách.</summary>
    [HttpGet("my-class")]
    public async Task<ActionResult<MyClassDto>> GetMyClass()
    {
        var myClass = await _db.Students
            .Where(s => s.StudentId == StudentId)
            .Select(s => new MyClassDto
            {
                ClassId = s.Class.ClassId,
                ClassCode = s.Class.ClassCode,
                ClassName = s.Class.ClassName,
                Teacher = new TeacherInfoDto
                {
                    MSGV = s.Class.Teacher.MSGV,
                    FullName = s.Class.Teacher.FullName,
                    Email = s.Class.Teacher.Email
                }
            })
            .FirstOrDefaultAsync();

        if (myClass is null) return NotFound(new { message = "Không tìm thấy lớp học của sinh viên." });
        return Ok(myClass);
    }

    /// <summary>Bạn cùng lớp: chỉ trả về MSSV và FullName.</summary>
    [HttpGet("classmates")]
    public async Task<ActionResult<List<ClassmateDto>>> GetClassmates()
    {
        var classId = await _db.Students
            .Where(s => s.StudentId == StudentId)
            .Select(s => (int?)s.ClassId)
            .FirstOrDefaultAsync();

        if (classId is null) return NotFound(new { message = "Không tìm thấy lớp học của sinh viên." });

        var classmates = await _db.Students
            .Where(s => s.ClassId == classId)
            .OrderBy(s => s.MSSV)
            .Select(s => new ClassmateDto { MSSV = s.MSSV, FullName = s.FullName })
            .ToListAsync();

        return Ok(classmates);
    }
}
