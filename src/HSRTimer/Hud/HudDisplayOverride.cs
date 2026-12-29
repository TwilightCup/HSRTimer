using System;
using System.Collections.Generic;

namespace HSRTimer
{
    /// <summary>
    /// Immutable-style display snapshot supplied by an external plugin (for
    /// example a replay player) to drive HSRTimer's HUD without mutating live
    /// <see cref="TimerCore.State"/>.
    /// </summary>
    public sealed class HudDisplaySnapshot
    {
        public double GameTimeSeconds;
        public double? RealTimeSeconds;
        public double? RealTimeAtLastSegmentSeconds;
        public double SegmentSeconds;
        public double? TotalAtLastSegmentSeconds;
        public double? LastSegmentSeconds;
        public double? LastRunSeconds;
        public GameState CurrentState = GameState.PlayingLevel;
        public double? WakeUpSeconds;

        /// <summary>
        /// Enabled tag IDs to display. <c>null</c> falls back to the live
        /// <see cref="ConfigService.EnabledTags"/>; an empty array hides the
        /// tags line and renders no-tags in <c>{category}</c>; a non-empty
        /// array renders the canonical tag IDs or short abbreviations
        /// (controlled by <see cref="SettingsModel.UseShortTagNames"/>).
        /// </summary>
        public string[] EnabledTags;

        /// <summary>
        /// Invalid reasons to render in the red <c>INVALID_RUN</c> banner.
        /// <c>null</c> or empty renders no invalid banner; live
        /// <see cref="RunState.Flags"/> is never shown while an override is
        /// active.
        /// </summary>
        public string[] InvalidReasons;
    }

    /// <summary>
    /// Registry of external HUD display snapshot providers. The first
    /// registered provider that returns a non-null snapshot drives
    /// <see cref="TimerHud"/> for that frame without mutating live timer state.
    /// </summary>
    public static class HudDisplayOverride
    {
        private sealed class Entry
        {
            public string SourceId;
            public Func<HudDisplaySnapshot> Provider;
            public bool HasLoggedError;
        }

        private static readonly List<Entry> Entries = new List<Entry>();

        /// <summary>
        /// Register (or replace) a HUD display snapshot provider for
        /// <paramref name="sourceId"/>. Passing a <c>null</c>
        /// <paramref name="provider"/> removes the entry.
        /// </summary>
        public static void Register(string sourceId, Func<HudDisplaySnapshot> provider)
        {
            if (string.IsNullOrEmpty(sourceId))
                return;
            if (provider == null)
            {
                Unregister(sourceId);
                return;
            }

            for (int i = 0; i < Entries.Count; i++)
            {
                if (string.Equals(Entries[i].SourceId, sourceId, StringComparison.Ordinal))
                {
                    Entries[i].Provider = provider;
                    Entries[i].HasLoggedError = false;
                    return;
                }
            }

            Entries.Add(new Entry
            {
                SourceId = sourceId,
                Provider = provider,
                HasLoggedError = false,
            });
        }

        /// <summary>Unregister a previously registered provider.</summary>
        public static void Unregister(string sourceId)
        {
            if (string.IsNullOrEmpty(sourceId))
                return;

            for (int i = 0; i < Entries.Count; i++)
            {
                if (string.Equals(Entries[i].SourceId, sourceId, StringComparison.Ordinal))
                {
                    Entries.RemoveAt(i);
                    return;
                }
            }
        }

        /// <summary>
        /// Query providers in registration order and return the first non-null
        /// snapshot. Throwing providers are logged once until they succeed
        /// again so a broken provider cannot spam warnings every frame.
        /// </summary>
        public static bool TryGetSnapshot(out HudDisplaySnapshot snapshot, out string sourceId)
        {
            for (int i = 0; i < Entries.Count; i++)
            {
                Entry entry = Entries[i];
                Func<HudDisplaySnapshot> provider = entry.Provider;
                if (provider == null)
                    continue;

                HudDisplaySnapshot candidate;
                try
                {
                    candidate = provider();
                    entry.HasLoggedError = false;
                }
                catch (Exception ex)
                {
                    if (!entry.HasLoggedError)
                    {
                        entry.HasLoggedError = true;
                        Plugin.Logger?.LogWarning($"HSRTimer: HUD display override provider '{entry.SourceId}' threw: {ex.Message}");
                    }
                    continue;
                }

                if (candidate != null)
                {
                    snapshot = candidate;
                    sourceId = entry.SourceId;
                    return true;
                }
            }

            snapshot = null;
            sourceId = null;
            return false;
        }

        /// <summary>True when at least one provider currently supplies a snapshot.</summary>
        public static bool IsActive => TryGetSnapshot(out _, out _);

        /// <summary>The source ID of the currently active provider, or <c>null</c>.</summary>
        public static string ActiveSourceId
        {
            get { return TryGetSnapshot(out _, out string id) ? id : null; }
        }
    }
}
