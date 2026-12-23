namespace FindTheNose.Core;

/// <summary>A quest's marker, in world coordinates.</summary>
/// <param name="IconId">The icon the game chose for it.</param>
/// <param name="IsUnlock">Whether its icon should be replaced.</param>
public readonly record struct QuestMarker(float X, float Z, uint IconId, bool IsUnlock);

/// <summary>Decides which icon a map marker should show, from the quests at its position.</summary>
public static class QuestMarkers
{
    /// <summary>
    /// Allows for the rounding of marker coordinates. Some quest NPCs stand less than a yalm apart.
    /// </summary>
    private const float MaxDistance = 0.25f;

    /// <summary>Returns the icon to change a marker to, or null to leave it alone.</summary>
    public static uint? Convert(IReadOnlyList<QuestMarker> quests, IconSwap swap, uint iconId, float x, float z)
    {
        var hasOther = false;
        var isOthersIcon = false;
        foreach (var quest in quests)
        {
            if (Math.Abs(quest.X - x) > MaxDistance || Math.Abs(quest.Z - z) > MaxDistance)
            {
                continue;
            }

            if (quest.IsUnlock)
            {
                return swap.Replace(iconId);
            }

            hasOther = true;
            isOthersIcon |= quest.IconId == iconId;
        }

        // The game reuses markers, so another quest's can still show a replaced icon.
        return hasOther && !isOthersIcon ? swap.Restore(iconId) : null;
    }
}
