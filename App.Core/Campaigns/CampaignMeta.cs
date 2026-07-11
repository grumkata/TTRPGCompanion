namespace App.Core.Campaigns;

/// <summary>
/// The one row every campaign file has (design doc §5.1). Lives in Core
/// rather than Data because Data (and eventually Networking) depend on
/// Core's entity types for serialization, not the other way around —
/// this type has no idea SQLite exists.
/// </summary>
public sealed record CampaignMeta(
    Guid Id,
    string Name,
    DateTime CreatedUtc,
    string RulesetVersion,
    int SchemaVersion);
