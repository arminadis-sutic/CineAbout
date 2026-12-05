using System.Text.Json;
using System.Text.Json.Nodes;
using CineAboutApp.Services.Database;
using Microsoft.EntityFrameworkCore;

namespace CineAboutApp.Services.General
{
    public static class AuditSensitiveData
    {
        public const string PasswordChangedKey = "PasswordChanged";
        public const string CleanupSeedKey = "AuditPasswordFields-v1";

        private static readonly string[] PasswordFields = { nameof(MyAppUser.PasswordHash), nameof(MyAppUser.PasswordSalt) };

        public static bool IsPasswordField(string propertyName) =>
            PasswordFields.Contains(propertyName, StringComparer.OrdinalIgnoreCase);

        public static (string? OldValues, string? NewValues) Sanitize(string? action, string? oldJson, string? newJson)
        {
            var oldValues = Strip(oldJson, out var removedFromOld);
            var newValues = Strip(newJson, out var removedFromNew);

            if (action == "Update" && (removedFromOld || removedFromNew))
            {
                var values = newValues == null ? new JsonObject() : JsonNode.Parse(newValues)!.AsObject();
                values[PasswordChangedKey] = true;
                newValues = values.ToJsonString();
            }

            return (oldValues, newValues);
        }

        public static async Task RemoveStoredPasswordFieldsAsync(ApplicationDbContext db, CancellationToken cancellationToken)
        {
            var rows = await db.AuditLogs
                .Where(a => (a.OldValuesJson != null && (a.OldValuesJson.Contains("PasswordHash") || a.OldValuesJson.Contains("PasswordSalt")))
                    || (a.NewValuesJson != null && (a.NewValuesJson.Contains("PasswordHash") || a.NewValuesJson.Contains("PasswordSalt"))))
                .ToListAsync(cancellationToken);

            foreach (var row in rows)
            {
                (row.OldValuesJson, row.NewValuesJson) = Sanitize(row.Action, row.OldValuesJson, row.NewValuesJson);
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        private static string? Strip(string? json, out bool removed)
        {
            removed = false;
            if (string.IsNullOrWhiteSpace(json)) return json;

            JsonObject? values;
            try
            {
                values = JsonNode.Parse(json) as JsonObject;
            }
            catch (JsonException)
            {
                values = null;
            }

            if (values == null)
            {
                removed = PasswordFields.Any(f => json.Contains(f, StringComparison.OrdinalIgnoreCase));
                return removed ? null : json;
            }

            var sensitive = values.Select(p => p.Key).Where(IsPasswordField).ToList();
            if (sensitive.Count == 0) return json;

            foreach (var key in sensitive) values.Remove(key);
            removed = true;
            return values.Count == 0 ? null : values.ToJsonString();
        }
    }
}
