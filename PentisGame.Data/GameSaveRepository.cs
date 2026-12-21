using System.Globalization;
using System.Text;
using PentisGame.Core;
using PentisGame.Data.Models;

namespace PentisGame.Data;

/// <summary>
/// Salvează partidele în %AppData%\PentisGame\clasament.txt
/// Format: Name|Score|Level|Lines|StartLevel|Finished|W|H|Cells|Current|Hold|CanHold|Bag|SavedAt|Salt|Hash|AutoHelpUses
/// </summary>
public sealed class GameSaveRepository
{
    private readonly string _filePath;

    public GameSaveRepository()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "PentisGame"))
    {
    }

    public GameSaveRepository(string directory)
    {
        Directory.CreateDirectory(directory);
        _filePath = Path.Combine(directory, "clasament.txt");
    }

    public IReadOnlyList<SavedGame> LoadAll()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return [];
            }

            var result = new List<SavedGame>();
            foreach (var line in File.ReadAllLines(_filePath, Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                {
                    continue;
                }

                if (TryParse(line, out var game))
                {
                    result.Add(game);
                }
            }

            return result;
        }
        catch (IOException)
        {
            return [];
        }
    }

    public IReadOnlyList<SavedGame> LoadContinuable() =>
        LoadAll()
            .Where(g => !g.IsFinished)
            .OrderByDescending(g => g.SavedAt)
            .ToArray();

    public IReadOnlyList<SavedGame> LoadLeaderboard() =>
        LoadAll()
            .OrderByDescending(g => g.Score)
            .ThenByDescending(g => g.Level)
            .ThenBy(g => g.Name, StringComparer.OrdinalIgnoreCase)
            .Take(GameConstants.MaxHighScores * 3)
            .ToArray();

    /// <summary>
    /// Caută salvarea cu numele dat (fără a ține cont de majuscule).
    /// </summary>
    public SavedGame? FindByName(string name)
    {
        var cleaned = SavedGame.SanitizeName(name);
        return LoadAll().FirstOrDefault(
            g => string.Equals(g.Name, cleaned, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Verifică dacă <paramref name="name"/> poate fi folosit cu <paramref name="keyword"/>.
    /// Un nume existent poate fi refolosit doar cu parola salvării respective.
    /// </summary>
    public NameClaimResult CheckNameClaim(string name, string keyword)
    {
        var existing = FindByName(name);
        if (existing is null)
        {
            return NameClaimResult.Available;
        }

        return existing.HasKeyword &&
               KeywordProtector.Verify(keyword, existing.KeywordSaltHex, existing.KeywordHashHex)
            ? NameClaimResult.Owned
            : NameClaimResult.Taken;
    }

    /// <summary>
    /// Salvează sau înlocuiește partida aceluiași jucător (același nume).
    /// Apelantul verifică dreptul asupra numelui cu <see cref="CheckNameClaim"/>.
    /// </summary>
    public void Upsert(SavedGame game)
    {
        game.Name = SavedGame.SanitizeName(game.Name);
        var all = LoadAll().ToList();
        all.RemoveAll(g => string.Equals(g.Name, game.Name, StringComparison.OrdinalIgnoreCase));
        all.Add(game);
        WriteAll(all);
    }

    public void DeleteByName(string name)
    {
        var cleaned = SavedGame.SanitizeName(name);
        var all = LoadAll().ToList();
        all.RemoveAll(g => string.Equals(g.Name, cleaned, StringComparison.OrdinalIgnoreCase));
        WriteAll(all);
    }

    private void WriteAll(IEnumerable<SavedGame> games)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Pentis clasament / salvări");
        sb.AppendLine("# Name|Score|Level|Lines|StartLevel|Finished|W|H|Cells|Current|Hold|CanHold|Bag|SavedAt|KeywordSalt|KeywordHash|AutoHelpUses");
        foreach (var game in games.OrderByDescending(g => g.Score))
        {
            sb.AppendLine(Format(game));
        }

        File.WriteAllText(_filePath, sb.ToString(), Encoding.UTF8);
    }

    private static string Format(SavedGame game)
    {
        var cells = game.Cells.Length == 0 ? "-" : string.Join(',', game.Cells);
        var current = game.CurrentType is null
            ? "-"
            : $"{game.CurrentType}:{game.CurrentX}:{game.CurrentY}:{game.CurrentRotation}";
        var hold = game.HeldPiece?.ToString() ?? "-";
        var bag = game.Bag.Count == 0 ? "-" : string.Join(',', game.Bag);
        var finished = game.IsFinished ? "1" : "0";
        var canHold = game.CanHold ? "1" : "0";
        var savedAt = game.SavedAt.ToString("o", CultureInfo.InvariantCulture);
        var salt = string.IsNullOrWhiteSpace(game.KeywordSaltHex) ? "-" : game.KeywordSaltHex;
        var hash = string.IsNullOrWhiteSpace(game.KeywordHashHex) ? "-" : game.KeywordHashHex;

        return string.Join('|',
            game.Name,
            game.Score.ToString(CultureInfo.InvariantCulture),
            game.Level.ToString(CultureInfo.InvariantCulture),
            game.TotalLines.ToString(CultureInfo.InvariantCulture),
            game.StartLevel.ToString(CultureInfo.InvariantCulture),
            finished,
            game.BoardWidth.ToString(CultureInfo.InvariantCulture),
            game.BoardHeight.ToString(CultureInfo.InvariantCulture),
            cells,
            current,
            hold,
            canHold,
            bag,
            savedAt,
            salt,
            hash,
            game.AutoHelpUsesRemaining.ToString(CultureInfo.InvariantCulture));
    }

    private static bool TryParse(string line, out SavedGame game)
    {
        game = new SavedGame();
        var parts = line.Split('|');
        if (parts.Length < 14)
        {
            return false;
        }

        try
        {
            game.Name = SavedGame.SanitizeName(parts[0]);
            game.Score = int.Parse(parts[1], CultureInfo.InvariantCulture);
            game.Level = int.Parse(parts[2], CultureInfo.InvariantCulture);
            game.TotalLines = int.Parse(parts[3], CultureInfo.InvariantCulture);
            game.StartLevel = int.Parse(parts[4], CultureInfo.InvariantCulture);
            game.IsFinished = parts[5] is "1" or "true" or "True";
            game.BoardWidth = int.Parse(parts[6], CultureInfo.InvariantCulture);
            game.BoardHeight = int.Parse(parts[7], CultureInfo.InvariantCulture);
            game.Cells = parts[8] == "-"
                ? []
                : parts[8].Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => int.Parse(s, CultureInfo.InvariantCulture))
                    .ToArray();

            if (parts[9] != "-")
            {
                var cur = parts[9].Split(':');
                game.CurrentType = Enum.Parse<PentominoType>(cur[0], ignoreCase: true);
                game.CurrentX = int.Parse(cur[1], CultureInfo.InvariantCulture);
                game.CurrentY = int.Parse(cur[2], CultureInfo.InvariantCulture);
                game.CurrentRotation = int.Parse(cur[3], CultureInfo.InvariantCulture);
            }

            game.HeldPiece = parts[10] == "-"
                ? null
                : Enum.Parse<PentominoType>(parts[10], ignoreCase: true);
            game.CanHold = parts[11] is "1" or "true" or "True";
            game.Bag = parts[12] == "-"
                ? []
                : parts[12].Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => Enum.Parse<PentominoType>(s, ignoreCase: true))
                    .ToList();
            game.SavedAt = DateTimeOffset.Parse(parts[13], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

            if (parts.Length >= 16)
            {
                game.KeywordSaltHex = parts[14] == "-" ? "" : parts[14];
                game.KeywordHashHex = parts[15] == "-" ? "" : parts[15];
            }

            if (parts.Length >= 17 &&
                int.TryParse(parts[16], NumberStyles.Integer, CultureInfo.InvariantCulture, out var autoUses))
            {
                game.AutoHelpUsesRemaining = Math.Clamp(autoUses, 0, GameConstants.AutoHelpMaxUses);
            }
            else
            {
                game.AutoHelpUsesRemaining = GameConstants.AutoHelpMaxUses;
            }

            return true;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or OverflowException or IndexOutOfRangeException)
        {
            return false;
        }
    }
}
