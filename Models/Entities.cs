namespace GameBackEndExam.Models;

public class Teacher
{
    public int TeacherId { get; set; }
    public string MSGV { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;

    public ICollection<Class> Classes { get; set; } = new List<Class>();
}

public class Class
{
    public int ClassId { get; set; }
    public string ClassCode { get; set; } = null!;
    public string ClassName { get; set; } = null!;
    public int TeacherId { get; set; }

    public Teacher Teacher { get; set; } = null!;
    public ICollection<Student> Students { get; set; } = new List<Student>();
}

public class Student
{
    public int StudentId { get; set; }
    public string MSSV { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public DateOnly DateOfBirth { get; set; }
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public int ClassId { get; set; }

    public Class Class { get; set; } = null!;
}
