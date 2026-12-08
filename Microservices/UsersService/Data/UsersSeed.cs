using UsersService.Models;

namespace UsersService.Data;

/// <summary>Creates the database and the same demo profiles (ids 1–5) as the main project.</summary>
public static class UsersSeed
{
    public static void Initialize(UsersDbContext db)
    {
        db.Database.EnsureCreated();
        if (db.Users.Any())
        {
            return;
        }

        db.Users.AddRange(
            new UserProfile { Id = 1, FirstName = "Vadym", LastName = "Herasymenko", Email = "vadym.herasymenko@email.com", BirthDate = new DateOnly(2002, 5, 12), City = "Lviv", Bio = "Student interested in ASP.NET Core.", RegisteredAt = new DateTime(2025, 9, 2, 10, 15, 0) },
            new UserProfile { Id = 2, FirstName = "Maria", LastName = "Koval", Email = "maria.koval@email.com", BirthDate = new DateOnly(2001, 11, 3), City = "Kyiv", Bio = "Reads technical books and runs a book club.", RegisteredAt = new DateTime(2025, 9, 5, 14, 40, 0) },
            new UserProfile { Id = 3, FirstName = "Ihor", LastName = "Melnyk", Email = "ihor.melnyk@email.com", BirthDate = new DateOnly(2000, 2, 20), City = "Lviv", Bio = "Plays football after classes.", RegisteredAt = new DateTime(2025, 9, 8, 18, 5, 0) },
            new UserProfile { Id = 4, FirstName = "Olena", LastName = "Shevchenko", Email = "olena.shevchenko@email.com", BirthDate = new DateOnly(2003, 7, 28), City = "Dnipro", Bio = "Likes hiking in the Carpathians.", RegisteredAt = new DateTime(2025, 10, 1, 9, 0, 0) },
            new UserProfile { Id = 5, FirstName = "Taras", LastName = "Bondar", Email = "taras.bondar@email.com", BirthDate = new DateOnly(1999, 12, 1), City = "Ivano-Frankivsk", Bio = "Organizes weekend trips.", RegisteredAt = new DateTime(2025, 10, 12, 16, 20, 0) });
        db.SaveChanges();
    }
}
