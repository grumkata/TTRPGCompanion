using App.Data.Campaigns;

namespace App.Data.Tests.Campaigns;

public class CampaignRepositoryTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly CampaignRepository _repository;

    public CampaignRepositoryTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "TTRPGCompanionTests_" + Guid.NewGuid());
        _repository = new CampaignRepository(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
            Directory.Delete(_tempRoot, recursive: true);
    }

    [Fact]
    public void CreateCampaign_writes_the_database_file_and_art_folder()
    {
        var meta = _repository.CreateCampaign("The Salt Coast", "0.9-homebrew");

        string dbPath = CampaignPaths.GetDatabasePath(meta.Id, _tempRoot);
        string artFolder = CampaignPaths.GetArtFolder(meta.Id, _tempRoot);

        Assert.True(File.Exists(dbPath));
        Assert.True(Directory.Exists(artFolder));
    }

    [Fact]
    public void CreateCampaign_returns_metadata_matching_what_was_asked_for()
    {
        var meta = _repository.CreateCampaign("The Salt Coast", "0.9-homebrew");

        Assert.NotEqual(Guid.Empty, meta.Id);
        Assert.Equal("The Salt Coast", meta.Name);
        Assert.Equal("0.9-homebrew", meta.RulesetVersion);
        Assert.Equal(1, meta.SchemaVersion);
        Assert.True((DateTime.UtcNow - meta.CreatedUtc).TotalMinutes < 1);
    }

    [Fact]
    public void CreateCampaign_rejects_an_empty_name()
    {
        Assert.Throws<ArgumentException>(() => _repository.CreateCampaign("", "0.9-homebrew"));
        Assert.Throws<ArgumentException>(() => _repository.CreateCampaign("   ", "0.9-homebrew"));
    }

    [Fact]
    public void ListCampaigns_finds_every_campaign_created_so_far()
    {
        var first = _repository.CreateCampaign("The Salt Coast", "0.9-homebrew");
        var second = _repository.CreateCampaign("Ashfall Reaches", "0.9-homebrew");

        var listed = _repository.ListCampaigns();

        Assert.Contains(listed, c => c.Id == first.Id && c.Name == "The Salt Coast");
        Assert.Contains(listed, c => c.Id == second.Id && c.Name == "Ashfall Reaches");
    }

    [Fact]
    public void ListCampaigns_returns_empty_when_nothing_has_been_created_yet()
    {
        Assert.Empty(_repository.ListCampaigns());
    }

    [Fact]
    public void DeleteCampaign_removes_the_folder_and_it_no_longer_appears_in_the_list()
    {
        var meta = _repository.CreateCampaign("The Salt Coast", "0.9-homebrew");

        _repository.DeleteCampaign(meta.Id);

        Assert.False(Directory.Exists(CampaignPaths.GetCampaignFolder(meta.Id, _tempRoot)));
        Assert.DoesNotContain(_repository.ListCampaigns(), c => c.Id == meta.Id);
    }
}
