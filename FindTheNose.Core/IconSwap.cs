namespace FindTheNose.Core;

/// <summary>
/// Converts icons between matching sets, keeping the state an icon shows, such as available or
/// ready to turn in.
/// </summary>
/// <param name="sets">The first icon of each original set and of its replacement.</param>
/// <param name="lastOffset">The offset of the last icon in every set.</param>
public sealed class IconSwap(IReadOnlyList<(uint Original, uint Replacement)> sets, uint lastOffset)
{
    /// <summary>Returns the replacement icon, or null if the icon isn't in an original set.</summary>
    public uint? Replace(uint iconId)
    {
        foreach (var (original, replacement) in sets)
        {
            if (iconId >= original && iconId <= original + lastOffset)
            {
                return iconId - original + replacement;
            }
        }

        return null;
    }

    /// <summary>Returns the original icon, or null if the icon isn't in a replacement set.</summary>
    public uint? Restore(uint iconId)
    {
        foreach (var (original, replacement) in sets)
        {
            if (iconId >= replacement && iconId <= replacement + lastOffset)
            {
                return iconId - replacement + original;
            }
        }

        return null;
    }
}
