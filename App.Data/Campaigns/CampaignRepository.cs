using App.Core.Campaigns;
using Microsoft.Data.Sqlite;

namespace App.Data.Campaigns;

/// <summary>
/// Creates, lists, and deletes campaigns on disk, following the convention
/// in <see cref="CampaignPaths"/>. This is the "base" — later phases add
/// repositories for characters, encounters, and compendium entries on top
/// of the same per-campaign database file.
/// </summary>
public sealed class CampaignRepository
{
    private readonly string? _rootOverride;

    public CampaignRepository(string? rootOverride = null)
    {
        _rootOverride = rootOverride;
    }

    /// <summary>Creates a new campaign folder, database file, and Art folder, and returns its metadata.</summary>
    public CampaignMeta CreateCampaign(string name, string rulesetVersion)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Campaign name cannot be empty.", nameof(name));

        var meta = new CampaignMeta(
            Id: Guid.NewGuid(),
            Name: name,
            CreatedUtc: DateTime.UtcNow,
            RulesetVersion: rulesetVersion,
            SchemaVersion: 1);

        Directory.CreateDirectory(CampaignPaths.GetCampaignFolder(meta.Id, _rootOverride));
        Directory.CreateDirectory(CampaignPaths.GetArtFolder(meta.Id, _rootOverride));

        string dbPath = CampaignPaths.GetDatabasePath(meta.Id, _rootOverride);
        using var connection = new SqliteConnection($"Data Source={dbPath}");
        connection.Open();

        CreateSchema(connection);
        InsertMeta(connection, meta);

        return meta;
    }

    /// <summary>Reads every campaign's metadata by scanning the campaigns root folder.</summary>
    public IReadOnlyList<CampaignMeta> ListCampaigns()
    {
        string root = CampaignPaths.GetRootFolder(_rootOverride);
        var results = new List<CampaignMeta>();

        if (!Directory.Exists(root))
            return results;

        foreach (string campaignFolder in Directory.EnumerateDirectories(root))
        {
            string dbPath = Path.Combine(campaignFolder, CampaignPaths.DatabaseFileName);
            if (!File.Exists(dbPath))
                continue;

            using var connection = new SqliteConnection($"Data Source={dbPath}");
            connection.Open();

            CampaignMeta? meta = TryReadMeta(connection);
            if (meta is not null)
                results.Add(meta);
        }

        return results;
    }

    /// <summary>Deletes a campaign's entire folder (database and Art) from disk. Not recoverable.</summary>
    public void DeleteCampaign(Guid campaignId)
    {
        string campaignFolder = CampaignPaths.GetCampaignFolder(campaignId, _rootOverride);
        if (Directory.Exists(campaignFolder))
            Directory.Delete(campaignFolder, recursive: true);
    }

    private static void CreateSchema(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS CampaignMeta (
                Id             TEXT PRIMARY KEY,
                Name           TEXT NOT NULL,
                CreatedUtc     TEXT NOT NULL,
                RulesetVersion TEXT NOT NULL,
                SchemaVersion  INTEGER NOT NULL
            );
            """;
        command.ExecuteNonQuery();
    }

    private static void InsertMeta(SqliteConnection connection, CampaignMeta meta)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO CampaignMeta (Id, Name, CreatedUtc, RulesetVersion, SchemaVersion)
            VALUES ($id, $name, $createdUtc, $rulesetVersion, $schemaVersion);
            """;
        command.Parameters.AddWithValue("$id", meta.Id.ToString());
        command.Parameters.AddWithValue("$name", meta.Name);
        command.Parameters.AddWithValue("$createdUtc", meta.CreatedUtc.ToString("O"));
        command.Parameters.AddWithValue("$rulesetVersion", meta.RulesetVersion);
        command.Parameters.AddWithValue("$schemaVersion", meta.SchemaVersion);
        command.ExecuteNonQuery();
    }

    private static CampaignMeta? TryReadMeta(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, CreatedUtc, RulesetVersion, SchemaVersion FROM CampaignMeta LIMIT 1;";
        using var reader = command.ExecuteReader();

        if (!reader.Read())
            return null;

        return new CampaignMeta(
            Id: Guid.Parse(reader.GetString(0)),
            Name: reader.GetString(1),
            CreatedUtc: DateTime.Parse(reader.GetString(2), null, System.Globalization.DateTimeStyles.RoundtripKind),
            RulesetVersion: reader.GetString(3),
            SchemaVersion: reader.GetInt32(4));
    }
}
