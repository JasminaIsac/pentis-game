namespace PentisGame.UI.Rendering;

/// <summary>Fundal animat al ecranului de joc.</summary>
internal interface IGameBackground : IDisposable
{
    bool HasImages { get; }

    void Update(double elapsedMs, bool animate, int level);

    void Draw(Graphics g, Rectangle client, int fromLevel, int toLevel, float fade);
}
