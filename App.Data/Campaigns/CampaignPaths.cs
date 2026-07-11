namespace App.Data.Campaigns;

/// <summary>
/// The per-campaign file convention (design doc §5.1): each campaign is one
/// SQLite file on disk, plus a sibling Art folder for referenced images,
/// under {LocalApplicationData}/TTRPGCompanion/Campaigns/{campaignId}/.
///
/// Pure path logic, no filesystem access — trivial to test in isolation, and
/// the <paramref name="overrideRoot"/> parameter threaded through every method
/// is what lets tests point at a temp folder instead of the real one.
/// </summary>
public static class CampaignPaths
{
    public const string DatabaseFileName = "campaign.db";
    public const string ArtFolderName = "Art";

    public static string GetRootFolder(string? overrideRoot = null)
    {
        string baseFolder = overrideRoot
            ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        return Path.Combine(baseFolder, "TTRPGCompanion", "Campaigns");
    }

    public static string GetCampaignFolder(Guid campaignId, string? overrideRoot = null) =>
        Path.Combine(GetRootFolder(overrideRoot), campaignId.ToString());

    public static string GetDatabasePath(Guid campaignId, string? overrideRoot = null) =>
        Path.Combine(GetCampaignFolder(campaignId, overrideRoot), DatabaseFileName);

    public static string GetArtFolder(Guid campaignId, string? overrideRoot = null) =>
        Path.Combine(GetCampaignFolder(campaignId, overrideRoot), ArtFolderName);
}
