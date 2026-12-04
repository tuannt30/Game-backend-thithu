using GameBackEndExam.Models;
using Microsoft.EntityFrameworkCore;

namespace GameBackEndExam.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Class> Classes => Set<Class>();
    public DbSet<Student> Students => Set<Student>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Teacher>(e =>
        {
            e.ToTable("Teachers");
            e.HasKey(x => x.TeacherId);
            e.Property(x => x.MSGV).HasColumnType("varchar(10)").IsRequired();
            e.HasIndex(x => x.MSGV).IsUnique();
            e.Property(x => x.FullName).HasColumnType("varchar(100)").IsRequired();
            e.Property(x => x.Email).HasColumnType("varchar(100)").IsRequired();
            e.Property(x => x.PasswordHash).HasColumnType("varchar(255)").IsRequired();
        });

        modelBuilder.Entity<Class>(e =>
        {
            e.ToTable("Classes");
            e.HasKey(x => x.ClassId);
            e.Property(x => x.ClassCode).HasColumnType("varchar(20)").IsRequired();
            e.HasIndex(x => x.ClassCode).IsUnique();
            e.Property(x => x.ClassName).HasColumnType("varchar(100)").IsRequired();
            e.HasOne(x => x.Teacher)
                .WithMany(t => t.Classes)
                .HasForeignKey(x => x.TeacherId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });

        modelBuilder.Entity<Student>(e =>
        {
            e.ToTable("Students");
            e.HasKey(x => x.StudentId);
            e.Property(x => x.MSSV).HasColumnType("varchar(10)").IsRequired();
            e.HasIndex(x => x.MSSV).IsUnique();
            e.Property(x => x.FullName).HasColumnType("varchar(100)").IsRequired();
            // ponytail: MySql.Data trả DateTime cho cột DATE, converter giữ DateOnly ở tầng entity
            e.Property(x => x.DateOfBirth)
                .HasColumnType("date")
                .HasConversion(v => v.ToDateTime(TimeOnly.MinValue), v => DateOnly.FromDateTime(v))
                .IsRequired();
            e.Property(x => x.Email).HasColumnType("varchar(100)").IsRequired();
            e.Property(x => x.PasswordHash).HasColumnType("varchar(255)").IsRequired();
            e.HasOne(x => x.Class)
                .WithMany(c => c.Students)
                .HasForeignKey(x => x.ClassId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });
    }
}

public static class DbSeeder
{
    public const string DefaultPassword = "Abc@123";

    public static async Task MigrateAndSeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync();

        if (await db.Teachers.AnyAsync() || await db.Classes.AnyAsync() || await db.Students.AnyAsync())
            return;

        var hash = BCrypt.Net.BCrypt.HashPassword(DefaultPassword);

        var t1 = new Teacher { MSGV = "GV001", FullName = "Nguyễn Văn An", Email = "gv001@example.edu.vn", PasswordHash = hash };
        var t2 = new Teacher { MSGV = "GV002", FullName = "Trần Thị Bình", Email = "gv002@example.edu.vn", PasswordHash = hash };
        db.Teachers.AddRange(t1, t2);
        await db.SaveChangesAsync();

        var c1 = new Class { ClassCode = "IT01", ClassName = "Lập trình Game - Nhóm 1", TeacherId = t1.TeacherId };
        var c2 = new Class { ClassCode = "IT02", ClassName = "Lập trình Game - Nhóm 2", TeacherId = t1.TeacherId };
        var c3 = new Class { ClassCode = "IT03", ClassName = "Lập trình Game - Nhóm 3", TeacherId = t2.TeacherId };
        db.Classes.AddRange(c1, c2, c3);
        await db.SaveChangesAsync();

        db.Students.AddRange(
            new Student { MSSV = "SV001", FullName = "Lê Minh Châu", DateOfBirth = new DateOnly(2004, 1, 12), Email = "sv001@example.edu.vn", PasswordHash = hash, ClassId = c1.ClassId },
            new Student { MSSV = "SV002", FullName = "Phạm Quốc Dũng", DateOfBirth = new DateOnly(2004, 2, 23), Email = "sv002@example.edu.vn", PasswordHash = hash, ClassId = c1.ClassId },
            new Student { MSSV = "SV003", FullName = "Hoàng Thị Em", DateOfBirth = new DateOnly(2003, 3, 5), Email = "sv003@example.edu.vn", PasswordHash = hash, ClassId = c1.ClassId },
            new Student { MSSV = "SV004", FullName = "Vũ Hải Đăng", DateOfBirth = new DateOnly(2004, 4, 18), Email = "sv004@example.edu.vn", PasswordHash = hash, ClassId = c1.ClassId },
            new Student { MSSV = "SV005", FullName = "Đặng Thu Hà", DateOfBirth = new DateOnly(2003, 5, 30), Email = "sv005@example.edu.vn", PasswordHash = hash, ClassId = c2.ClassId },
            new Student { MSSV = "SV006", FullName = "Bùi Xuân Hiếu", DateOfBirth = new DateOnly(2004, 6, 9), Email = "sv006@example.edu.vn", PasswordHash = hash, ClassId = c2.ClassId },
            new Student { MSSV = "SV007", FullName = "Ngô Thanh Huyền", DateOfBirth = new DateOnly(2004, 7, 21), Email = "sv007@example.edu.vn", PasswordHash = hash, ClassId = c2.ClassId },
            new Student { MSSV = "SV008", FullName = "Trịnh Văn Khoa", DateOfBirth = new DateOnly(2003, 8, 14), Email = "sv008@example.edu.vn", PasswordHash = hash, ClassId = c3.ClassId },
            new Student { MSSV = "SV009", FullName = "Lý Thị Lan", DateOfBirth = new DateOnly(2004, 9, 2), Email = "sv009@example.edu.vn", PasswordHash = hash, ClassId = c3.ClassId },
            new Student { MSSV = "SV010", FullName = "Đỗ Minh Long", DateOfBirth = new DateOnly(2004, 10, 27), Email = "sv010@example.edu.vn", PasswordHash = hash, ClassId = c3.ClassId }
        );
        await db.SaveChangesAsync();
    }
}
