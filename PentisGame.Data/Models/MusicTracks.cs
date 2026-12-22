namespace PentisGame.Data.Models;

/// <summary>
/// Piesele de fundal disponibile în setări.
/// </summary>
public static class MusicTracks
{
    public const string Unity = "unity";
    public const string Korobeiniki = "korobeiniki";
    public const string ButtonMash = "button-mash";
    public const string Machiavellian = "machiavellian";

    public static readonly (string Id, string FileName, string Label)[] All =
    [
        (Unity, "unity-bgm.m4a", "Unity"),
        (Korobeiniki, "korobeiniki.mp3", "Korobeiniki"),
        (ButtonMash, "button-mash-velocity.mp3", "Button Mash Velocity"),
        (Machiavellian, "machiavellian-nightmare.mp3", "Machiavellian Nightmare"),
    ];

    /// <summary>Mapează valori necunoscute la piesa implicită Unity.</summary>
    public static string Normalize(string? track)
    {
        if (string.IsNullOrWhiteSpace(track))
        {
            return Unity;
        }

        foreach (var item in All)
        {
            if (string.Equals(item.Id, track, StringComparison.OrdinalIgnoreCase))
            {
                return item.Id;
            }
        }

        return Unity;
    }

    public static string FileName(string? track)
    {
        var id = Normalize(track);
        foreach (var item in All)
        {
            if (item.Id == id)
            {
                return item.FileName;
            }
        }

        return All[0].FileName;
    }

    public static int IndexOf(string? track)
    {
        var id = Normalize(track);
        for (var i = 0; i < All.Length; i++)
        {
            if (All[i].Id == id)
            {
                return i;
            }
        }

        return 0;
    }
}
