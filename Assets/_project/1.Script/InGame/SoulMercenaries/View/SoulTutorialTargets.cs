using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    // What the tutorials point at, by name. The screens are built in code and rebuilt often (a list redrawn on every
    // change), so a tutorial cannot hold on to a button: the screen marks it under a name each time it draws it, and
    // the tutorial asks for that name when its step shows (TutorialStep takes a Func, read then).
    //
    //  names: "hud.auto" · "hud.scroll" · "board.claim" · "Guild.tab.3" · "guild.perk.PartySize" …
    public static class SoulTutorialTargets
    {
        static readonly Dictionary<string, RectTransform> marks = new Dictionary<string, RectTransform>();

        public static T Mark<T>(string name, T thing) where T : Component
        {
            if (thing != null) marks[name] = thing.transform as RectTransform;
            return thing;
        }

        // The one drawn under this name, while it is still there and shown (null: not now).
        public static RectTransform Get(string name)
            => marks.TryGetValue(name, out var mark) && mark != null && mark.gameObject.activeInHierarchy ? mark : null;

        public static System.Func<RectTransform> Of(string name) => () => Get(name);

        public static bool Has(string name) => Get(name) != null;
    }
}
