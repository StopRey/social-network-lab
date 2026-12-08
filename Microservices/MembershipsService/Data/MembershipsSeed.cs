using MembershipsService.Models;

namespace MembershipsService.Data;

/// <summary>Creates the database and the same 10 demo memberships as the main project.</summary>
public static class MembershipsSeed
{
    public static void Initialize(MembershipsDbContext db)
    {
        db.Database.EnsureCreated();
        if (db.Memberships.Any())
        {
            return;
        }

        db.Memberships.AddRange(
            new Membership { UserId = 1, GroupId = 1, Role = GroupRoles.Administrator, JoinedAt = new DateTime(2025, 9, 2, 11, 5, 0), Note = "Group founder" },
            new Membership { UserId = 2, GroupId = 1, Role = GroupRoles.Member, JoinedAt = new DateTime(2025, 9, 7, 15, 0, 0) },
            new Membership { UserId = 3, GroupId = 1, Role = GroupRoles.Member, JoinedAt = new DateTime(2025, 9, 9, 13, 20, 0) },
            new Membership { UserId = 2, GroupId = 2, Role = GroupRoles.Administrator, JoinedAt = new DateTime(2025, 9, 6, 12, 35, 0) },
            new Membership { UserId = 1, GroupId = 2, Role = GroupRoles.Member, JoinedAt = new DateTime(2025, 9, 15, 17, 10, 0) },
            new Membership { UserId = 3, GroupId = 3, Role = GroupRoles.Administrator, JoinedAt = new DateTime(2025, 9, 10, 19, 10, 0) },
            new Membership { UserId = 1, GroupId = 3, Role = GroupRoles.Member, JoinedAt = new DateTime(2025, 9, 18, 20, 0, 0) },
            new Membership { UserId = 4, GroupId = 4, Role = GroupRoles.Moderator, JoinedAt = new DateTime(2025, 10, 4, 10, 0, 0), Note = "Plans hiking routes" },
            new Membership { UserId = 5, GroupId = 4, Role = GroupRoles.Administrator, JoinedAt = new DateTime(2025, 10, 3, 9, 0, 0) },
            new Membership { UserId = 2, GroupId = 4, Role = GroupRoles.Member, JoinedAt = new DateTime(2025, 10, 20, 11, 30, 0) });
        db.SaveChanges();
    }
}
