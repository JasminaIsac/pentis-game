using PentisGame.Core;
using PentisGame.Data;
using PentisGame.Data.Models;

namespace PentisGame.Tests;

public class SettingsRepositoryTests
{
    [Fact]
    public void SaveAndLoad_RoundTripsNewOptions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PentisSettings_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var repo = new SettingsRepository(dir);
            var settings = new GameSettings
            {
                Fullscreen = true,
                DemoEnabled = false,
                MusicEnabled = false,
                MusicVolume = 40,
                MusicTrack = MusicTracks.Korobeiniki,
                SfxEnabled = true,
                SfxVolume = 80,
                BoardWidth = 14,
                BoardHeight = 28,
                StartLevel = 3,
                BoardFillPercent = 50,
                Theme = GameSettings.ThemeChristmas,
            };

            repo.Save(settings);
            var loaded = repo.Load();

            Assert.True(loaded.Fullscreen);
            Assert.False(loaded.DemoEnabled);
            Assert.False(loaded.MusicEnabled);
            Assert.Equal(40, loaded.MusicVolume);
            Assert.Equal(MusicTracks.Korobeiniki, loaded.MusicTrack);
            Assert.True(loaded.SfxEnabled);
            Assert.Equal(80, loaded.SfxVolume);
            Assert.Equal(14, loaded.BoardWidth);
            Assert.Equal(28, loaded.BoardHeight);
            Assert.Equal(3, loaded.StartLevel);
            Assert.Equal(50, loaded.BoardFillPercent);
            Assert.Equal(GameSettings.ThemeChristmas, loaded.Theme);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        var dir = Path.Combine(Path.GetTempPath(), "PentisSettings_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var loaded = new SettingsRepository(dir).Load();
            Assert.Equal(GameConstants.BoardWidth, loaded.BoardWidth);
            Assert.Equal(GameConstants.BoardHeight, loaded.BoardHeight);
            Assert.Equal(0, loaded.BoardFillPercent);
            Assert.True(loaded.DemoEnabled);
            Assert.True(loaded.MusicEnabled);
            Assert.Equal(MusicTracks.Unity, loaded.MusicTrack);
            Assert.True(loaded.SfxEnabled);
            Assert.False(loaded.Fullscreen);
            Assert.Equal(GameSettings.ThemeCave, loaded.Theme);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Clamp_LimitsBoardSizeAndFillPercent()
    {
        var settings = new GameSettings { BoardWidth = 99, BoardHeight = 1, BoardFillPercent = 90 };
        settings.Clamp();
        Assert.Equal(GameConstants.MaxBoardWidth, settings.BoardWidth);
        Assert.Equal(GameConstants.BoardHeight, settings.BoardHeight);
        Assert.Equal(75, settings.BoardFillPercent);
    }

    [Fact]
    public void Clamp_MapsLegacyThemeToCave()
    {
        var settings = new GameSettings { Theme = "dark" };
        settings.Clamp();
        Assert.Equal(GameSettings.ThemeCave, settings.Theme);

        settings.Theme = "CHRISTMAS";
        settings.Clamp();
        Assert.Equal(GameSettings.ThemeChristmas, settings.Theme);

        settings.Theme = "FOREST";
        settings.Clamp();
        Assert.Equal(GameSettings.ThemeForest, settings.Theme);

        settings.Theme = "SPACE";
        settings.Clamp();
        Assert.Equal(GameSettings.ThemeSpace, settings.Theme);
    }

    [Fact]
    public void Clamp_MapsUnknownMusicTrackToUnity()
    {
        var settings = new GameSettings { MusicTrack = "unknown" };
        settings.Clamp();
        Assert.Equal(MusicTracks.Unity, settings.MusicTrack);

        settings.MusicTrack = "KOROBEINIKI";
        settings.Clamp();
        Assert.Equal(MusicTracks.Korobeiniki, settings.MusicTrack);
    }
}
