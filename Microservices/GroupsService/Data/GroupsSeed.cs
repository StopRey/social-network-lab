using GroupsService.Models;

namespace GroupsService.Data;

/// <summary>Creates the database and the same demo groups (ids 1–4) as the main project.</summary>
public static class GroupsSeed
{
    public static void Initialize(GroupsDbContext db)
    {
        db.Database.EnsureCreated();
        if (db.Groups.Any())
        {
            return;
        }

        db.Groups.AddRange(
            new Group { Id = 1, Name = ".NET Developers", Description = "We talk about C#, ASP.NET Core and study projects.", Category = "IT", City = "Lviv", CreatedAt = new DateTime(2025, 9, 2, 11, 0, 0) },
            new Group { Id = 2, Name = "Book Club", Description = "We discuss one book every two weeks.", Category = "Education", City = "Kyiv", CreatedAt = new DateTime(2025, 9, 6, 12, 30, 0) },
            new Group { Id = 3, Name = "Evening Football", Description = "A private group for Wednesday games.", Category = "Sport", City = "Lviv", IsPrivate = true, CreatedAt = new DateTime(2025, 9, 10, 19, 0, 0) },
            new Group { Id = 4, Name = "Carpathian Trips", Description = "Routes, stays and group trips.", Category = "Travel", City = "Ivano-Frankivsk", CreatedAt = new DateTime(2025, 10, 3, 8, 45, 0) });
        db.SaveChanges();
    }
}
