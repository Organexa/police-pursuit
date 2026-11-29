using PolicePursuit.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PolicePursuit.UI
{
    // Garage (GUI milestone G4, master prompt section 10): the 3D showroom picture (drag to turn, wheel or +/- to zoom),
    // the carousel, real stats with a preview of the next upgrade, upgrade buttons, free paint, and select / unlock / buy.
    // Every number comes from CarList, the save and Upgrades; locked cars show their price and cannot be changed.
    // shortcut: no pinch zoom (buttons and the mouse wheel instead) and no accessories (the game has none yet).
    public partial class GameUI
    {
        public Showroom Showroom { get; private set; }
        public int GarageIndex => carIndex;
        public TMP_Text GarageName { get; private set; }
        public TMP_Text GarageStatus { get; private set; }
        public TMP_Text GarageAction => carButton;
        public readonly TMP_Text[] StatValues = new TMP_Text[3];
        public readonly RectTransform[] StatFills = new RectTransform[3];
        public readonly RectTransform[] StatPreviews = new RectTransform[3];
        public readonly TMP_Text[] UpgradeLabels = new TMP_Text[3];
        public readonly Button[] UpgradeButtons = new Button[3];
        public readonly Button[] PaintChips = new Button[Upgrades.Paints.Length + 1]; // the car's own colour first

        static readonly string[] StatNames = { "TOP SPEED", "HANDLING", "ARMOUR" };
        // Bar ends: a little above the best car fully upgraded.
        const float SpeedScale = 45, HandlingScale = 11, ArmorScale = 0.5f;
        TMP_Text carText, carCoins, carButton;
        int carIndex;

        void BuildGarage(RectTransform safe)
        {
            Showroom = Showroom.Create(GraphicsPresets.Load() == GfxPreset.Low);
            garage = Panel(safe, "Garage", Style.Backdrop);
            var root = garage.transform;
            Title(garage, "GARAGE", 190);
            carCoins = Label(root, Vector2.one, new Vector2(-16, -12), new Vector2(220, 32), 18, TextAnchor.MiddleRight);
            carCoins.color = Style.Warning;

            var view = new GameObject("Showroom view", typeof(RectTransform)).AddComponent<RawImage>();
            view.transform.SetParent(root, false);
            Place(view.rectTransform, Middle, new Vector2(-170, 30), new Vector2(420, 210));
            view.texture = Showroom.Texture;
            view.gameObject.AddComponent<Outline>().effectColor = Style.Edge;
            view.gameObject.AddComponent<ShowroomView>().Room = Showroom;
            MakeButton(view.transform, "<", new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(44, 52), () => ShowCar(carIndex - 1));
            MakeButton(view.transform, ">", new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(44, 52), () => ShowCar(carIndex + 1));
            MakeButton(view.transform, "+", Vector2.one, new Vector2(-8, -8), new Vector2(36, 36), () => Showroom.Zoom(1));
            MakeButton(view.transform, "-", Vector2.one, new Vector2(-52, -8), new Vector2(36, 36), () => Showroom.Zoom(-1));

            var paintLabel = Label(root, Middle, new Vector2(-170, -96), new Vector2(420, 18), 12, TextAnchor.MiddleLeft);
            paintLabel.text = "PAINT";
            paintLabel.color = Style.Muted;
            paintLabel.characterSpacing = 8;
            for (int i = 0; i < PaintChips.Length; i++)
            {
                int chip = i;
                var image = Box(root, "Paint", Middle, new Vector2(-361 + i * 42, -124), new Vector2(34, 34), Color.white);
                image.gameObject.AddComponent<Outline>().effectColor = Style.Edge;
                PaintChips[i] = image.gameObject.AddComponent<Button>();
                PaintChips[i].onClick.AddListener(() => { game.Sound.Click(); SetPaint(chip); });
            }

            GarageName = Heading(root, Middle, new Vector2(225, 118), new Vector2(320, 34), 22, TextAnchor.MiddleLeft);
            GarageStatus = Label(root, Middle, new Vector2(225, 92), new Vector2(320, 20), 14, TextAnchor.MiddleLeft);
            for (int i = 0; i < 3; i++)
            {
                int stat = i;
                float y = 58 - i * 48;
                var name = Label(root, Middle, new Vector2(160, y), new Vector2(180, 18), 12, TextAnchor.MiddleLeft);
                name.text = StatNames[i];
                name.color = Style.Muted;
                name.characterSpacing = 6;
                StatValues[i] = Label(root, Middle, new Vector2(240, y), new Vector2(110, 18), 15, TextAnchor.MiddleRight);
                var bar = Box(root, StatNames[i], Middle, new Vector2(200, y - 18), new Vector2(190, 8), new Color(1, 1, 1, 0.1f));
                bar.raycastTarget = false;
                StatPreviews[i] = Rect("Next", bar.transform); // the next upgrade, under the current value
                Stretch(StatPreviews[i]);
                var next = StatPreviews[i].gameObject.AddComponent<Image>();
                next.color = new Color(Style.Blue.r, Style.Blue.g, Style.Blue.b, 0.35f);
                next.raycastTarget = false;
                StatFills[i] = Rect("Fill", bar.transform);
                Stretch(StatFills[i]);
                var fill = StatFills[i].gameObject.AddComponent<Image>();
                fill.color = Style.Blue;
                fill.raycastTarget = false;
                UpgradeLabels[i] = MakeButton(root, "", Middle, new Vector2(350, y - 9), new Vector2(74, 34), () => BuyUpgrade((Upgrade)stat));
                UpgradeLabels[i].fontSize = 14;
                UpgradeButtons[i] = UpgradeLabels[i].transform.parent.GetComponent<Button>();
            }
            carButton = MakeButton(root, "", Middle, new Vector2(225, -112), new Vector2(300, 48), UseCar);
            MakeButton(root, "Back", Middle, new Vector2(225, -168), new Vector2(300, 44), () => Show(GameState.Menu));
        }

        void OpenGarage()
        {
            menu.SetActive(false);
            garage.SetActive(true);
            Showroom.gameObject.SetActive(true);
            var selected = CarList.Get(SaveData.Load(SaveData.DefaultPath).selectedCar);
            ShowCar(System.Array.IndexOf(CarList.All, selected));
        }

        int ChipColour(Car car, int chip) => chip == 0 ? car.Color : Upgrades.Paints[chip - 1];

        public void ShowCar(int index)
        {
            carIndex = (index + CarList.All.Length) % CarList.All.Length;
            var car = CarList.All[carIndex];
            var save = SaveData.Load(SaveData.DefaultPath);
            bool owned = save.Owns(car);
            var driven = save.Driven(car);
            Showroom.Show(Gameplay.Shapes.Hex(driven.Color));
            GarageName.text = car.Name.ToUpperInvariant();
            carCoins.text = $"COINS {save.coins}";
            GarageStatus.text = save.selectedCar == car.Id ? "SELECTED" : owned ? "OWNED"
                : car.Premium ? "PREMIUM" : $"LOCKED  -  {car.Price} COINS";
            GarageStatus.color = owned ? Style.Success : Style.Warning;

            // Values and bars as driven, with the next level shown faintly behind.
            float[] now = { driven.TopSpeed / SpeedScale, driven.Handling / HandlingScale, driven.Armor / ArmorScale };
            StatValues[0].text = $"{Mathf.RoundToInt(driven.TopSpeed * 3.6f)} km/h";
            StatValues[1].text = driven.Handling.ToString("0.0");
            StatValues[2].text = $"{Mathf.RoundToInt(driven.Armor * 100)}%";
            for (int i = 0; i < 3; i++)
            {
                var u = (Upgrade)i;
                int level = save.Level(car, u), price = Upgrades.NextPrice(level);
                var levels = new CarUpgrades { engine = save.Level(car, Upgrade.Engine), handling = save.Level(car, Upgrade.Handling), armor = save.Level(car, Upgrade.Armor) };
                levels.Set(u, Mathf.Min(Upgrades.MaxLevel, level + 1));
                var next = Upgrades.Apply(car, levels, car.Color);
                float[] then = { next.TopSpeed / SpeedScale, next.Handling / HandlingScale, next.Armor / ArmorScale };
                SetMeter(StatFills[i], now[i]);
                SetMeter(StatPreviews[i], owned ? then[i] : now[i]);
                UpgradeLabels[i].text = !owned ? "-" : price == 0 ? "MAX" : $"+{price}";
                UpgradeButtons[i].interactable = owned && price > 0 && save.coins >= price;
                UpgradeLabels[i].color = UpgradeButtons[i].interactable ? Style.Text : Style.Muted;
            }
            for (int i = 0; i < PaintChips.Length; i++)
            {
                int colour = ChipColour(car, i);
                PaintChips[i].GetComponent<Image>().color = Gameplay.Shapes.Hex(colour);
                PaintChips[i].gameObject.SetActive(i == 0 || colour != car.Color); // no second chip for the car's own colour
                PaintChips[i].interactable = owned;
                PaintChips[i].GetComponent<Outline>().effectColor = colour == driven.Color ? Style.Text : Style.Edge;
                PaintChips[i].GetComponent<Outline>().effectDistance = Vector2.one * (colour == driven.Color ? 3 : 1);
            }
            carButton.text = save.selectedCar == car.Id ? "Selected"
                : owned ? "Select"
                : car.Premium ? (game.Shop.Price(Shop.CarProduct(car)) is string price2
                    ? "Buy: " + price2 : "Premium: not available")
                : $"Unlock: {car.Price} coins";
        }

        // Unlocks the shown car if needed, then selects it.
        void UseCar()
        {
            var car = CarList.All[carIndex];
            var save = SaveData.Load(SaveData.DefaultPath);
            if (car.Premium && !save.Owns(car))
            {
                game.Shop.Buy(Shop.CarProduct(car));
                return;
            }
            bool bought = !save.Owns(car);
            if (bought && !save.TryUnlock(car)) return;
            save.Select(car);
            save.Save(SaveData.DefaultPath);
            if (bought) game.Cloud.MarkDirty();
            if (bought) game.PayEarned(); // Collector
            game.ApplySelectedCar();
            ShowCar(carIndex);
        }

        public void BuyUpgrade(Upgrade u)
        {
            var car = CarList.All[carIndex];
            var save = SaveData.Load(SaveData.DefaultPath);
            if (!save.TryUpgrade(car, u)) return;
            save.Save(SaveData.DefaultPath);
            game.Cloud.MarkDirty();
            game.PayEarned(); // Fully Tuned
            game.ApplySelectedCar();
            ShowCar(carIndex);
        }

        public void SetPaint(int chip)
        {
            var car = CarList.All[carIndex];
            var save = SaveData.Load(SaveData.DefaultPath);
            if (!save.SetPaint(car, ChipColour(car, chip))) return;
            save.Save(SaveData.DefaultPath);
            game.Cloud.MarkDirty();
            game.ApplySelectedCar();
            ShowCar(carIndex);
        }
    }
}
