using PentisGame.Data.Models;

namespace PentisGame.UI.Forms;

/// <summary>
/// Navigare și fullscreen pe fereastra unică a aplicației.
/// </summary>
internal interface IAppHost
{
    void ShowMenu();

    void ShowNewGame();

    void ShowContinue();

    void ShowGame(SavedGame savedGame);

    void ShowHighScores();

    void ShowSettings();

    void ShowAbout();

    void SetFullscreen(bool enabled);

    bool IsFullscreen { get; }

    Form Shell { get; }
}
