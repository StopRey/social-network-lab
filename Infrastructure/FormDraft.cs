using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace SocialNetwork.Infrastructure;

/// <summary>What the views need to know about a draft, whatever its type.</summary>
public interface IFormDraft
{
    bool IsNew { get; }

    DateTime StartedAt { get; }

    DateTime? ChangedAt { get; }

    List<string> ChangedFields();
}

/// <summary>
/// A copy of a form's data kept in the session while the user edits it.
/// Original is the record as it was read from the database (null for a new record).
/// </summary>
public class FormDraft<T> : IFormDraft where T : class
{
    public T Data { get; set; } = null!;

    public T? Original { get; set; }

    public DateTime StartedAt { get; set; }

    public DateTime? ChangedAt { get; set; }

    public bool IsNew => Original == null;

    /// <summary>Display names of the fields whose draft value differs from the database.</summary>
    public List<string> ChangedFields()
    {
        if (Original == null)
        {
            return new List<string>();
        }

        var changed = new List<string>();
        foreach (var property in typeof(T).GetProperties())
        {
            var display = property.GetCustomAttribute<DisplayAttribute>();
            if (display == null || !IsSimple(property.PropertyType))
            {
                continue;
            }

            var before = property.GetValue(Original);
            var after = property.GetValue(Data);
            if (!Equals(Normalize(before), Normalize(after)))
            {
                changed.Add(display.Name ?? property.Name);
            }
        }

        return changed;
    }

    private static object? Normalize(object? value) => value switch
    {
        string s when string.IsNullOrWhiteSpace(s) => null,
        string s => s.Trim(),
        _ => value
    };

    private static bool IsSimple(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type.IsPrimitive || type == typeof(string) || type == typeof(DateTime) || type == typeof(decimal);
    }
}

/// <summary>Session keys under which drafts are stored.</summary>
public static class DraftKeys
{
    public static string User(int? id) => $"draft:user:{(id.HasValue ? id.Value.ToString() : "new")}";

    public static string Group(int? id) => $"draft:group:{(id.HasValue ? id.Value.ToString() : "new")}";
}

/// <summary>Reads, writes and removes drafts in the session.</summary>
public static class DraftSessionExtensions
{
    public static FormDraft<T>? GetDraft<T>(this ISession session, string key) where T : class
        => session.GetObject<FormDraft<T>>(key);

    /// <summary>Puts a record just read from the database into the session for editing.</summary>
    public static FormDraft<T> StartDraft<T>(this ISession session, string key, T original) where T : class
    {
        var draft = new FormDraft<T>
        {
            Data = original,
            Original = original,
            StartedAt = DateTime.Now
        };
        session.SetObject(key, draft);
        return draft;
    }

    /// <summary>Saves the values typed into the form; the database is not touched.</summary>
    public static FormDraft<T> UpdateDraft<T>(this ISession session, string key, T data) where T : class
    {
        var draft = session.GetDraft<T>(key) ?? new FormDraft<T> { StartedAt = DateTime.Now };
        draft.Data = data;
        draft.ChangedAt = DateTime.Now;
        session.SetObject(key, draft);
        return draft;
    }

    public static bool HasDraft(this ISession session, string key) => session.Keys.Contains(key);

    /// <summary>True when the session holds edits that differ from the database (or a new record).</summary>
    public static bool HasUnsavedChanges<T>(this ISession session, string key) where T : class
    {
        var draft = session.GetDraft<T>(key);
        return draft != null && (draft.IsNew || draft.ChangedFields().Count > 0);
    }

    public static void RemoveDraft(this ISession session, string key) => session.Remove(key);
}
