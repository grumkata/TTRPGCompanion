using App.Data.Campaigns;

namespace App.Data.Tests.Campaigns;

public class CampaignPathsTests
{
    private const string TestRoot = "/tmp/faketest";
    private static readonly Guid CampaignId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void Root_folder_sits_under_the_override_root()
    {
        string expected = Path.Combine(TestRoot, "TTRPGCompanion", "Campaigns");
        Assert.Equal(expected, CampaignPaths.GetRootFolder(TestRoot));
    }

    [Fact]
    public void Campaign_folder_is_named_after_the_campaign_id()
    {
        string expected = Path.Combine(TestRoot, "TTRPGCompanion", "Campaigns", CampaignId.ToString());
        Assert.Equal(expected, CampaignPaths.GetCampaignFolder(CampaignId, TestRoot));
    }

    [Fact]
    public void Database_path_and_art_folder_live_under_the_campaign_folder()
    {
        string campaignFolder = CampaignPaths.GetCampaignFolder(CampaignId, TestRoot);

        Assert.StartsWith(campaignFolder, CampaignPaths.GetDatabasePath(CampaignId, TestRoot));
        Assert.StartsWith(campaignFolder, CampaignPaths.GetArtFolder(CampaignId, TestRoot));
        Assert.EndsWith("campaign.db", CampaignPaths.GetDatabasePath(CampaignId, TestRoot));
        Assert.EndsWith("Art", CampaignPaths.GetArtFolder(CampaignId, TestRoot));
    }

    [Fact]
    public void Different_campaign_ids_never_collide()
    {
        Guid otherId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        Assert.NotEqual(
            CampaignPaths.GetCampaignFolder(CampaignId, TestRoot),
            CampaignPaths.GetCampaignFolder(otherId, TestRoot));
    }

    [Fact]
    public void Falls_back_to_a_real_special_folder_when_no_override_is_given()
    {
        Assert.False(string.IsNullOrWhiteSpace(CampaignPaths.GetRootFolder()));
    }
}
