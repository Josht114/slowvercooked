using System;

namespace Slovercooked
{
    public enum Dish { Burger, Soup, Pizza }
    public enum Up { Table, Burger, Soup, Pizza, Shoes, Tray, Heat, Decor, Waiter, Cook, Statue }

    public class DishInfo
    {
        public string name;
        public int price, cost;
        public float time;
    }

    public class UpgradeInfo
    {
        public string name, desc;
        public string laterName, laterDesc; // used once the first level is owned
        public int start;                   // level a new restaurant begins with
        public int[] costs;                 // price of each following level
    }

    /// <summary>Prices and upgrades. Change the numbers here to rebalance the game.</summary>
    public static class Rules
    {
        public const int WaiterWage = 20, CookWage = 25;

        public static readonly DishInfo[] Dishes =
        {
            new DishInfo { name = "burger", price = 14, cost = 3, time = 6 },
            new DishInfo { name = "soup", price = 21, cost = 4, time = 8 },
            new DishInfo { name = "pizza", price = 32, cost = 6, time = 11 },
        };

        // Same order as the Up enum
        public static readonly UpgradeInfo[] Upgrades =
        {
            new UpgradeInfo { name = "Another table", desc = "Seats one more customer.", start = 2, costs = new[] { 40, 60, 90, 130, 190, 270 } },
            new UpgradeInfo { name = "Second grill", desc = "Cook two burgers at once.", start = 1, costs = new[] { 60 } },
            new UpgradeInfo { name = "Soup pot", desc = "Adds soup to the menu, $21 a bowl.", laterName = "Second soup pot", laterDesc = "Cook two soups at once.", costs = new[] { 90, 150 } },
            new UpgradeInfo { name = "Pizza oven", desc = "Adds pizza to the menu, $32 each.", laterName = "Second pizza oven", laterDesc = "Cook two pizzas at once.", costs = new[] { 220, 320 } },
            new UpgradeInfo { name = "Quicker shoes", desc = "You walk 14% faster.", costs = new[] { 45, 80, 140, 240 } },
            new UpgradeInfo { name = "Bigger tray", desc = "Carry one more dish.", costs = new[] { 80, 200 } },
            new UpgradeInfo { name = "Hotter burners", desc = "Everything cooks 18% faster.", costs = new[] { 70, 125, 225, 400 } },
            new UpgradeInfo { name = "Decoration", desc = "Customers wait longer and tip more.", costs = new[] { 60, 110, 200, 350 } },
            new UpgradeInfo { name = "Hire a waiter", desc = "Serves food and clears tables. $20 a day.", costs = new[] { 250, 500 } },
            new UpgradeInfo { name = "Hire a cook", desc = "Starts dishes as orders come in. $25 a day.", costs = new[] { 350 } },
            new UpgradeInfo { name = "Golden sloth statue", desc = "Buy this to win the game.", costs = new[] { 1500 } },
        };

        public static DishInfo Info(this Dish d) => Dishes[(int)d];
        public static Up Upgrade(this Dish d) => (Up)((int)d + 1);
    }

    /// <summary>Everything that is kept between sessions.</summary>
    [Serializable]
    public class SaveData
    {
        public int money = 20, day = 1;
        public float stars = 3;
        public int[] levels;

        public SaveData() { levels = Array.ConvertAll(Rules.Upgrades, u => u.start); }
        public int Level(Up u) => levels[(int)u];
        public int Bought(Up u) => levels[(int)u] - Rules.Upgrades[(int)u].start;

        /// <summary>Price of the next level, or 0 when there is none left.</summary>
        public int NextCost(Up u)
        {
            var costs = Rules.Upgrades[(int)u].costs;
            return Bought(u) < costs.Length ? costs[Bought(u)] : 0;
        }
    }
}
