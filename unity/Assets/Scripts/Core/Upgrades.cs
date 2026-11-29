using System;

namespace PolicePursuit.Core
{
    // Car upgrades (GUI milestone G4): engine, handling and armour, levels 0..MaxLevel per car, bought with coins.
    // Must match shared/cars.json "upgrades" (the score server allows the engine's extra top speed); a test checks it.
    public enum Upgrade { Engine, Handling, Armor }

    [Serializable]
    public class CarUpgrades
    {
        public string car;
        public int engine, handling, armor;

        public int this[Upgrade u] => u == Upgrade.Engine ? engine : u == Upgrade.Handling ? handling : armor;

        public void Set(Upgrade u, int level)
        {
            if (u == Upgrade.Engine) engine = level;
            else if (u == Upgrade.Handling) handling = level;
            else armor = level;
        }
    }

    [Serializable]
    public class CarPaint
    {
        public string car;
        public int color; // 0xRRGGBB
    }

    public static class Upgrades
    {
        public const int MaxLevel = 3;
        public static readonly int[] Prices = { 300, 700, 1500 }; // for level 1, 2, 3
        public const float EngineStep = 0.03f, HandlingStep = 0.4f, ArmorStep = 0.05f, ArmorMax = 0.5f;

        // Free paint colours, besides each car's own.
        public static readonly int[] Paints = { 0xFF304F, 0x168BFF, 0xF5F7FA, 0x1A1D24, 0xFFB020, 0x22C55E, 0xB14CFF, 0x00E5FF };

        // Coins for the next level, or 0 when it is already at the top.
        public static int NextPrice(int level) => level >= MaxLevel ? 0 : Prices[level];

        // The car as it drives with these levels and this paint (a new Car; the list's own stays untouched).
        public static Car Apply(Car car, CarUpgrades levels, int paint)
        {
            int e = levels?.engine ?? 0, h = levels?.handling ?? 0, a = levels?.armor ?? 0;
            return new Car(car.Id, car.Name,
                car.TopSpeed * (1 + EngineStep * e),
                car.Handling + HandlingStep * h,
                Math.Min(ArmorMax, car.Armor + ArmorStep * a),
                car.Price, car.Premium, paint);
        }
    }
}
