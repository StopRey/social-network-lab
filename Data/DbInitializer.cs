using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.Infrastructure;
using SocialNetwork.Models;

namespace SocialNetwork.Data;

public static class DbInitializer
{
    // Demo accounts created on first start (shown on the login page).
    public const string AdminEmail = "admin@social.local";
    public const string AdminPassword = "Admin123!";
    public const string DemoUserEmail = "user@social.local";
    public const string DemoUserPassword = "User123!";
    public const string DemoPeoplePassword = "Demo123!"; // Ihor, Olena and Taras

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<AppDbContext>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbInitializer));

        await RecreateLegacyDatabaseAsync(context, logger);
        await context.Database.MigrateAsync();

        SeedSocialData(context);
        await SeedRolesAsync(services.GetRequiredService<RoleManager<IdentityRole>>());
        await EnsureDemoPeopleAsync(context, services.GetRequiredService<UserManager<ApplicationUser>>());
    }

    /// <summary>
    /// Labs 1-2 created the database with EnsureCreated (no migrations, no Identity tables).
    /// Such a file cannot be migrated, so it is recreated; it only holds the demo data.
    /// </summary>
    private static async Task RecreateLegacyDatabaseAsync(AppDbContext context, ILogger logger)
    {
        if (!await context.Database.CanConnectAsync())
        {
            return;
        }

        var tables = await context.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM sqlite_master WHERE type = 'table'")
            .ToListAsync();

        if (tables.Contains("Users") && !tables.Contains("__EFMigrationsHistory"))
        {
            logger.LogWarning("Database was created without migrations (labs 1-2). Recreating it with Identity tables.");
            await context.Database.EnsureDeletedAsync();
        }
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    /// <summary>
    /// One person = one account + one profile. Every demo profile gets its account: Vadym signs in
    /// as the administrator, Maria as the demo user, the others with <see cref="DemoPeoplePassword"/>.
    /// The profile email is the email the person signs in with. Safe to run on every start.
    /// </summary>
    private static async Task EnsureDemoPeopleAsync(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        var people = new (string ProfileEmail, string LoginEmail, string Password, string[] Roles)[]
        {
            ("vadym.herasymenko@email.com", AdminEmail, AdminPassword, [Roles.Admin, Roles.User]),
            ("maria.koval@email.com", DemoUserEmail, DemoUserPassword, [Roles.User]),
            ("ihor.melnyk@email.com", "ihor.melnyk@email.com", DemoPeoplePassword, [Roles.User]),
            ("olena.shevchenko@email.com", "olena.shevchenko@email.com", DemoPeoplePassword, [Roles.User]),
            ("taras.bondar@email.com", "taras.bondar@email.com", DemoPeoplePassword, [Roles.User])
        };

        foreach (var person in people)
        {
            var profile = await context.UserProfiles.FirstOrDefaultAsync(p =>
                p.Email == person.ProfileEmail || p.Email == person.LoginEmail);
            if (profile == null)
            {
                continue; // deleted on purpose
            }

            var account = await userManager.FindByEmailAsync(person.LoginEmail);
            var linkedElsewhere = await context.Users.AnyAsync(a => a.ProfileId == profile.Id && a.Email != person.LoginEmail);
            if (linkedElsewhere || (account != null && account.ProfileId != null && account.ProfileId != profile.Id))
            {
                continue; // changed by hand: leave it alone
            }

            if (account == null)
            {
                account = new ApplicationUser
                {
                    UserName = person.LoginEmail,
                    Email = person.LoginEmail,
                    EmailConfirmed = true,
                    RegisteredAt = profile.RegisteredAt
                };
                var result = await userManager.CreateAsync(account, person.Password);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
                }

                await userManager.AddToRolesAsync(account, person.Roles);
            }

            profile.Email = person.LoginEmail;
            await context.SaveChangesAsync();

            account.ProfileId = profile.Id;
            account.DisplayName = profile.FullName;
            await userManager.UpdateAsync(account);
        }
    }

    private static void SeedSocialData(AppDbContext context)
    {
        if (context.UserProfiles.Any())
        {
            return;
        }

        var users = new List<User>
        {
            new()
            {
                FirstName = "Vadym",
                LastName = "Herasymenko",
                Email = "vadym.herasymenko@email.com",
                BirthDate = new DateTime(2002, 5, 12),
                City = "Lviv",
                Bio = "Student interested in ASP.NET Core.",
                RegisteredAt = new DateTime(2025, 9, 2, 10, 15, 0)
            },
            new()
            {
                FirstName = "Maria",
                LastName = "Koval",
                Email = "maria.koval@email.com",
                BirthDate = new DateTime(2001, 11, 3),
                City = "Kyiv",
                Bio = "Reads technical books and runs a book club.",
                RegisteredAt = new DateTime(2025, 9, 5, 14, 40, 0)
            },
            new()
            {
                FirstName = "Ihor",
                LastName = "Melnyk",
                Email = "ihor.melnyk@email.com",
                BirthDate = new DateTime(2000, 2, 20),
                City = "Lviv",
                Bio = "Plays football after classes.",
                RegisteredAt = new DateTime(2025, 9, 8, 18, 5, 0)
            },
            new()
            {
                FirstName = "Olena",
                LastName = "Shevchenko",
                Email = "olena.shevchenko@email.com",
                BirthDate = new DateTime(2003, 7, 28),
                City = "Dnipro",
                Bio = "Likes hiking in the Carpathians.",
                RegisteredAt = new DateTime(2025, 10, 1, 9, 0, 0)
            },
            new()
            {
                FirstName = "Taras",
                LastName = "Bondar",
                Email = "taras.bondar@email.com",
                BirthDate = new DateTime(1999, 12, 1),
                City = "Ivano-Frankivsk",
                Bio = "Organizes weekend trips.",
                RegisteredAt = new DateTime(2025, 10, 12, 16, 20, 0)
            }
        };

        var groups = new List<Group>
        {
            new()
            {
                Name = ".NET Developers",
                Description = "We talk about C#, ASP.NET Core and study projects.",
                Category = "IT",
                City = "Lviv",
                IsPrivate = false,
                CreatedAt = new DateTime(2025, 9, 2, 11, 0, 0)
            },
            new()
            {
                Name = "Book Club",
                Description = "We discuss one book every two weeks.",
                Category = "Education",
                City = "Kyiv",
                IsPrivate = false,
                CreatedAt = new DateTime(2025, 9, 6, 12, 30, 0)
            },
            new()
            {
                Name = "Evening Football",
                Description = "A private group for Wednesday games.",
                Category = "Sport",
                City = "Lviv",
                IsPrivate = true,
                CreatedAt = new DateTime(2025, 9, 10, 19, 0, 0)
            },
            new()
            {
                Name = "Carpathian Trips",
                Description = "Routes, stays and group trips.",
                Category = "Travel",
                City = "Ivano-Frankivsk",
                IsPrivate = false,
                CreatedAt = new DateTime(2025, 10, 3, 8, 45, 0)
            }
        };

        context.UserProfiles.AddRange(users);
        context.Groups.AddRange(groups);
        context.SaveChanges();

        context.Memberships.AddRange(
            new Membership { UserId = users[0].Id, GroupId = groups[0].Id, Role = "Administrator", JoinedAt = new DateTime(2025, 9, 2, 11, 5, 0), Note = "Group founder" },
            new Membership { UserId = users[1].Id, GroupId = groups[0].Id, Role = "Member", JoinedAt = new DateTime(2025, 9, 7, 15, 0, 0) },
            new Membership { UserId = users[2].Id, GroupId = groups[0].Id, Role = "Member", JoinedAt = new DateTime(2025, 9, 9, 13, 20, 0) },
            new Membership { UserId = users[1].Id, GroupId = groups[1].Id, Role = "Administrator", JoinedAt = new DateTime(2025, 9, 6, 12, 35, 0) },
            new Membership { UserId = users[0].Id, GroupId = groups[1].Id, Role = "Member", JoinedAt = new DateTime(2025, 9, 15, 17, 10, 0) },
            new Membership { UserId = users[2].Id, GroupId = groups[2].Id, Role = "Administrator", JoinedAt = new DateTime(2025, 9, 10, 19, 10, 0) },
            new Membership { UserId = users[0].Id, GroupId = groups[2].Id, Role = "Member", JoinedAt = new DateTime(2025, 9, 18, 20, 0, 0) },
            new Membership { UserId = users[3].Id, GroupId = groups[3].Id, Role = "Moderator", JoinedAt = new DateTime(2025, 10, 4, 10, 0, 0), Note = "Plans hiking routes" },
            new Membership { UserId = users[4].Id, GroupId = groups[3].Id, Role = "Administrator", JoinedAt = new DateTime(2025, 10, 3, 9, 0, 0) },
            new Membership { UserId = users[1].Id, GroupId = groups[3].Id, Role = "Member", JoinedAt = new DateTime(2025, 10, 20, 11, 30, 0) }
        );

        context.SaveChanges();
    }
}
