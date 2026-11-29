using UnityEngine;

namespace PolicePursuit.UI
{
    // A HUD theme per play mode (GUI master prompt section 8: police and jailbreaker look different but work the same).
    // A ScriptableObject so a designer can make theme assets later; the three built in here are made in code.
    [CreateAssetMenu(menuName = "Police Pursuit/UI Theme")]
    public class UITheme : ScriptableObject
    {
        public string Mode;  // shown on the HUD, e.g. "POLICE PURSUIT"
        public Color Accent; // objective stripe, speaker names, progress bar, your map marker

        static UITheme police, escape, roam;
        public static UITheme Police => police != null ? police : police = Make("POLICE PURSUIT", Style.Blue);
        public static UITheme Escape => escape != null ? escape : escape = Make("JAILBREAKER ESCAPE", Style.Red);
        public static UITheme Roam => roam != null ? roam : roam = Make("FREE ROAM", Style.Silver);

        static UITheme Make(string mode, Color accent)
        {
            var t = CreateInstance<UITheme>();
            t.name = mode;
            t.Mode = mode;
            t.Accent = accent;
            return t;
        }

        public static UITheme For(Gameplay.OpenWorld world) =>
            world.PlayerIsPolice ? Police : world.Mission != null ? Escape : Roam;
    }
}
