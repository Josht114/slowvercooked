using System;
using System.Collections.Generic;
using System.Linq;

namespace Slovercooked
{
    // Saves store these as numbers, so add new entries at the end
    public enum Food { Bun, Meat, Lettuce, Tomato, Onion, Dough, Cheese, Rice, Fish, IceCream, Berries, Beans, Milk, Cake }
    public enum Prep { Raw, Chopped, Cooked }
    public enum Place { Shelf, Fridge, Freezer, Cupboard } // the cupboard is in the coffee shop
    public enum Cooker { Grill, Pot, Oven, Espresso }
    public enum Dish { Burger, Salad, Soup, Pizza, Sushi, Sundae, Coffee, Latte, Cake }
    public enum Up
    {
        Table, Shoes, Tray, Shelves, Fridge, Soup, Decor, Grill, Waiter, Heat, Pizza, Plates, Cleaner,
        Dining, Freezer, Sundae, Chef, Kitchen, Wine, Sushi, Belt, Statue, Column,
        Knife, Sponge, Gloves,
        Cafe, Barista, CafeTable, CafeMachine, Cakes,
        Recipes, Sponsor,
    }
    public enum Shop { Builder, Agency, Furniture, Kitchen, Adverts, Clothes, Cafe }
    public enum Outfit { Chef, Holiday, Tracksuit, Dungarees, Sushi, Waistcoat, Pirate, Hero }

    public class FoodInfo
    {
        public string name;
        public int cost;          // for one portion
        public bool chop;         // can be chopped
        public float shelf, fridge, freezer; // days it keeps in each place
        public float cupboard;    // coffee shop supplies only: they are all kept in its cupboard
        public bool served;       // comes on its own plate, ready to serve
        public bool Cafe => cupboard > 0;
        public float Days(Place p) => p == Place.Shelf ? shelf : p == Place.Fridge ? fridge : p == Place.Freezer ? freezer : cupboard;
    }

    /// <summary>One ingredient in one state, such as chopped tomato.</summary>
    [Serializable]
    public struct Part : IEquatable<Part>
    {
        public Food food;
        public Prep prep;
        public Part(Food f, Prep p) { food = f; prep = p; }
        public bool Equals(Part o) => food == o.food && prep == o.prep;
        public override bool Equals(object o) => o is Part p && Equals(p);
        public override int GetHashCode() => (int)food * 3 + (int)prep;
        public override string ToString() => (prep == Prep.Raw ? "" : prep.ToString().ToLower() + " ") + food.Info().name;
    }

    /// <summary>Something a cooker does: these parts go in, and come out cooked.</summary>
    public class Cooking
    {
        public Cooker cooker;
        public float time;
        public Part[] parts;
        public IEnumerable<Part> Result => parts.Select(p => new Part(p.food, Prep.Cooked));
    }

    public class DishInfo
    {
        public string name;
        public int price;
        public Up? unlock;      // null: known from the start
        public Part[] parts;    // what has to be on the plate
        public Cooking cooking; // null: nothing to cook
        public bool cafe;       // sold in the coffee shop, in a paper cup or on a paper plate
    }

    public class UpgradeInfo
    {
        public string name, desc;
        public string laterName, laterDesc; // used once the first level is owned
        public int start;                   // level a new restaurant begins with
        public int day;                     // on sale after this many days
        public int[] costs;                 // price of each following level
        public float grows;                 // above 0: never runs out, and each level costs this many times the one before
        public string[] tool;               // tools: what each level is called, starting with the one you have
        public int wage;                    // staff: nothing to pay up front, but this much a day for each
        public bool cafe;                   // only on sale once you own the coffee shop
    }

    /// <summary>Clothes for the players. Bought once, then anyone in the team can wear them.</summary>
    public class OutfitInfo
    {
        public string name, desc, model;
        public int cost, day;                 // day: on sale after this many days
        public float walk, chop, clean, tips; // .2 is 20% faster, or 20% more
    }

    /// <summary>A shop in the town square.</summary>
    public class ShopInfo
    {
        public string name, desc;
        public Up[] sells;
    }

    /// <summary>An advert that brings more customers for one day.</summary>
    public class AdInfo
    {
        public string name, desc;
        public int cost, day; // day: on sale after this many days
        public float more;    // .2 is 20% more customers
    }

    /// <summary>Food, recipes, prices and upgrades. Change the numbers here to rebalance the game.</summary>
    public static class Rules
    {
        public const int BoxSize = 5;          // portions in a delivery box
        public const float RushPrice = 1.5f;   // extra paid for a delivery on the same morning
        public const int FreeOfRent = 10;      // things you can buy before there is any rent
        public const int RentEach = 5;         // rent a day for each thing bought after that
        public const int UsesBeforeDirty = 4;  // how often a cooker is used before it needs a scrub

        // Same order as the Food enum
        public static readonly FoodInfo[] Foods =
        {
            new FoodInfo { name = "bun", cost = 1, shelf = 2, fridge = 3, freezer = 9 },
            new FoodInfo { name = "meat", cost = 2, shelf = 1, fridge = 3, freezer = 12 },
            new FoodInfo { name = "lettuce", cost = 1, chop = true, shelf = 1, fridge = 3, freezer = 1 },
            new FoodInfo { name = "tomato", cost = 1, chop = true, shelf = 2, fridge = 4, freezer = 6 },
            new FoodInfo { name = "onion", cost = 1, chop = true, shelf = 3, fridge = 5, freezer = 8 },
            new FoodInfo { name = "dough", cost = 2, shelf = 1, fridge = 3, freezer = 12 },
            new FoodInfo { name = "cheese", cost = 2, chop = true, shelf = 1, fridge = 6, freezer = 10 },
            new FoodInfo { name = "rice", cost = 1, shelf = 8, fridge = 8, freezer = 8 },
            new FoodInfo { name = "fish", cost = 4, chop = true, shelf = 1, fridge = 2, freezer = 10 },
            new FoodInfo { name = "ice cream", cost = 2, shelf = 1, fridge = 1, freezer = 14 },
            new FoodInfo { name = "berries", cost = 2, shelf = 1, fridge = 3, freezer = 12 },
            new FoodInfo { name = "beans", cost = 1, cupboard = 14 },
            new FoodInfo { name = "milk", cost = 1, cupboard = 4 },
            new FoodInfo { name = "cake", cost = 3, cupboard = 3, served = true },
        };

        static Part Raw(Food f) => new Part(f, Prep.Raw);
        static Part Chopped(Food f) => new Part(f, Prep.Chopped);
        static Part Cooked(Food f) => new Part(f, Prep.Cooked);

        // Same order as the Dish enum
        public static readonly DishInfo[] Dishes =
        {
            new DishInfo { name = "burger", price = 16, parts = new[] { Raw(Food.Bun), Cooked(Food.Meat), Chopped(Food.Lettuce) },
                cooking = new Cooking { cooker = Cooker.Grill, time = 7, parts = new[] { Raw(Food.Meat) } } },
            new DishInfo { name = "salad", price = 11, parts = new[] { Chopped(Food.Lettuce), Chopped(Food.Tomato) } },
            new DishInfo { name = "soup", price = 17, unlock = Up.Soup, parts = new[] { Cooked(Food.Tomato), Cooked(Food.Onion) },
                cooking = new Cooking { cooker = Cooker.Pot, time = 9, parts = new[] { Chopped(Food.Tomato), Chopped(Food.Onion) } } },
            new DishInfo { name = "pizza", price = 28, unlock = Up.Pizza, parts = new[] { Cooked(Food.Dough), Cooked(Food.Tomato), Cooked(Food.Cheese) },
                cooking = new Cooking { cooker = Cooker.Oven, time = 11, parts = new[] { Raw(Food.Dough), Chopped(Food.Tomato), Chopped(Food.Cheese) } } },
            new DishInfo { name = "sushi", price = 30, unlock = Up.Sushi, parts = new[] { Cooked(Food.Rice), Chopped(Food.Fish) },
                cooking = new Cooking { cooker = Cooker.Pot, time = 8, parts = new[] { Raw(Food.Rice) } } },
            new DishInfo { name = "sundae", price = 19, unlock = Up.Sundae, parts = new[] { Raw(Food.IceCream), Raw(Food.Berries) } },
            new DishInfo { name = "coffee", price = 7, cafe = true, unlock = Up.Cafe, parts = new[] { Cooked(Food.Beans) },
                cooking = new Cooking { cooker = Cooker.Espresso, time = 5, parts = new[] { Raw(Food.Beans) } } },
            new DishInfo { name = "latte", price = 10, cafe = true, unlock = Up.Cafe, parts = new[] { Cooked(Food.Beans), Raw(Food.Milk) },
                cooking = new Cooking { cooker = Cooker.Espresso, time = 5, parts = new[] { Raw(Food.Beans) } } },
            new DishInfo { name = "cake", price = 9, cafe = true, unlock = Up.Cakes, parts = new[] { Raw(Food.Cake) } },
        };

        // Same order as the Up enum
        public static readonly UpgradeInfo[] Upgrades =
        {
            new UpgradeInfo { name = "Another table", desc = "Seats one more customer.", start = 2, costs = new[] { 45, 70, 110, 150, 200, 260 } },
            new UpgradeInfo { name = "Quicker shoes", desc = "Everyone in the team walks 10% faster.", costs = new[] { 50, 90, 160, 260 } },
            new UpgradeInfo { name = "Bigger tray", desc = "Carry one more of everything.", costs = new[] { 60, 180 } },
            new UpgradeInfo { name = "Bigger shelves", desc = "Room for 20 more portions.", costs = new[] { 50, 110 } },
            new UpgradeInfo { name = "Fridge", desc = "Keeps food fresh for longer. Holds 25.", laterName = "Walk-in fridge", laterDesc = "Holds 70 portions.", day = 1, costs = new[] { 60, 260 } },
            new UpgradeInfo { name = "Soup pot", desc = "Adds soup to your recipes.", laterName = "Second soup pot", laterDesc = "Cook two pots at once.", day = 2, costs = new[] { 80, 160 } },
            new UpgradeInfo { name = "Decoration", desc = "Better ambience: bigger tips, calmer customers.", day = 3, costs = new[] { 60, 120, 220, 360 } },
            new UpgradeInfo { name = "Second grill", desc = "Cook two burgers at once.", start = 1, day = 4, costs = new[] { 90 } },
            new UpgradeInfo { name = "Waiter", desc = "Takes orders, serves and clears.", day = 5, wage = 25, costs = new[] { 25, 25 } },
            new UpgradeInfo { name = "Hotter burners", desc = "Everything cooks 15% faster.", day = 6, costs = new[] { 80, 150, 260 } },
            new UpgradeInfo { name = "Pizza oven", desc = "Adds pizza to your recipes.", laterName = "Second pizza oven", laterDesc = "Bake two pizzas at once.", day = 7, costs = new[] { 200, 320 } },
            new UpgradeInfo { name = "More plates", desc = "Four more plates before you must wash up.", day = 8, costs = new[] { 60, 110 } },
            new UpgradeInfo { name = "Cleaner", desc = "Washes up, mops and wipes.", day = 9, wage = 20, costs = new[] { 20 } },
            new UpgradeInfo { name = "Bigger dining room", desc = "Room for up to eight tables.", day = 10, costs = new[] { 350 } },
            new UpgradeInfo { name = "Freezer", desc = "Keeps food for a week or more. Holds 25.", laterName = "Walk-in freezer", laterDesc = "Holds 70 portions.", day = 8, costs = new[] { 160, 340 } },
            new UpgradeInfo { name = "Ice cream sundaes", desc = "New recipe. Ice cream needs a freezer.", day = 9, costs = new[] { 120 } },
            new UpgradeInfo { name = "Chef", desc = "Cooks what customers order.", day = 13, wage = 90, costs = new[] { 90 } },
            new UpgradeInfo { name = "Bigger kitchen", desc = "More room, another board and two more counters.", day = 14, costs = new[] { 180 } },
            new UpgradeInfo { name = "Wine cupboard", desc = "Every table also buys a $4 drink.", laterName = "Wine cellar", laterDesc = "Drinks sell for $9.", day = 11, costs = new[] { 260, 520 } },
            new UpgradeInfo { name = "Sushi", desc = "New recipe. Needs a soup pot for the rice.", day = 12, costs = new[] { 280 } },
            new UpgradeInfo { name = "Sushi conveyor belt", desc = "Serves sushi from the pass to tables 1 and 2.", day = 16, costs = new[] { 400 } },
            new UpgradeInfo { name = "Golden sloth statue", desc = "The talk of the town. 15% more customers, every day.", day = 18, costs = new[] { 2000 } },
            new UpgradeInfo { name = "Newspaper column", desc = "10% more customers, every day.", day = 3, costs = new[] { 70, 150, 280 } },
            new UpgradeInfo { name = "Knife", desc = "Chops 25% faster.", tool = new[] { "Old knife", "Steel knife", "Chef's knife", "Master knife" }, costs = new[] { 40, 110, 240 } },
            new UpgradeInfo { name = "Sponge", desc = "Washes and cleans 25% faster.", tool = new[] { "Old sponge", "Scrubbing brush", "Stiff brush", "Power scrubber" }, costs = new[] { 35, 90, 200 } },
            new UpgradeInfo { name = "Oven gloves", desc = "Cooked food takes 5 seconds longer to burn.", tool = new[] { "Old oven gloves", "Thick oven gloves", "Padded oven gloves", "Fireproof gloves" }, day = 1, costs = new[] { 45, 100, 180 } },
            new UpgradeInfo { name = "Coffee shop", desc = "Clean it up and run two places.", day = 10, costs = new[] { 900 } },
            new UpgradeInfo { name = "Barista", desc = "Runs the coffee shop while you are out.", cafe = true, day = 10, wage = 90, costs = new[] { 90, 90 } },
            new UpgradeInfo { name = "Coffee shop table", desc = "Seats one more coffee drinker.", cafe = true, start = 3, day = 10, costs = new[] { 120, 180, 250 } },
            new UpgradeInfo { name = "Second coffee machine", desc = "Make two coffees at once.", cafe = true, day = 12, costs = new[] { 260 } },
            new UpgradeInfo { name = "Cakes", desc = "New for the coffee shop. No cooking needed.", cafe = true, day = 11, costs = new[] { 150 } },
            new UpgradeInfo { name = "Finer recipes", desc = "Every meal and drink sells for 3% more, in both places.", day = 19, costs = new[] { 600 }, grows = 1.2f },
            new UpgradeInfo { name = "Sponsor the town", desc = "3% more customers, every day.", day = 20, costs = new[] { 500 }, grows = 1.2f },
        };

        // Same order as the Shop enum. Every upgrade is sold in one of them.
        public static readonly ShopInfo[] Shops =
        {
            new ShopInfo { name = "Construction", desc = "We build on, knock through and put up shelves.", sells = new[] { Up.Dining, Up.Kitchen, Up.Shelves, Up.Wine } },
            new ShopInfo { name = "Recruitment", desc = "Good people for your team. Hiring is free. You pay each of them at the end of every day they work, and anyone you can't pay leaves.", sells = new[] { Up.Waiter, Up.Chef, Up.Cleaner, Up.Barista } },
            new ShopInfo { name = "Furniture", desc = "Tables, decoration and something very special.", sells = new[] { Up.Table, Up.CafeTable, Up.Decor, Up.Statue } },
            new ShopInfo { name = "Kitchen supplies", desc = "Cookers, cold storage, recipes and gear for your team.",
                sells = new[] { Up.Knife, Up.Sponge, Up.Gloves, Up.Fridge, Up.Freezer, Up.Grill, Up.Soup, Up.Pizza, Up.Heat, Up.Plates, Up.Tray, Up.Shoes, Up.Sushi, Up.Belt, Up.Sundae, Up.CafeMachine, Up.Cakes, Up.Recipes } },
            new ShopInfo { name = "Advertising", desc = "More customers through your door. Make sure you have enough tables and food for them.", sells = new[] { Up.Column, Up.Sponsor } },
            new ShopInfo { name = "Clothes", desc = "Outfits for sloths. Some make you better at your job. Buy one once and anyone in your team can wear it.", sells = new Up[0] },
            new ShopInfo { name = "The old coffee shop", desc = "Nobody has made a coffee here for years. Buy it, clean it up and run two places at once.", sells = new[] { Up.Cafe } },
        };

        // Same order as the Outfit enum
        public static readonly OutfitInfo[] Outfits =
        {
            new OutfitInfo { name = "Chef's whites", desc = "What you start with.", model = "Sloth" },
            new OutfitInfo { name = "Holiday shirt", desc = "Just for looks.", model = "SlothHoliday", cost = 30 },
            new OutfitInfo { name = "Tracksuit", desc = "Walk 15% faster.", model = "SlothTracksuit", cost = 90, day = 1, walk = .15f },
            new OutfitInfo { name = "Dungarees", desc = "Wash and clean 30% faster.", model = "SlothDungarees", cost = 110, day = 3, clean = .3f },
            new OutfitInfo { name = "Sushi chef", desc = "Chop 35% faster.", model = "SlothSushi", cost = 160, day = 6, chop = .35f },
            new OutfitInfo { name = "Waistcoat", desc = "Tips are 50% bigger when you serve.", model = "SlothWaistcoat", cost = 180, day = 8, tips = .5f },
            new OutfitInfo { name = "Pirate", desc = "Just for looks.", model = "SlothPirate", cost = 80, day = 10 },
            new OutfitInfo { name = "Superhero", desc = "Do everything 20% faster.", model = "SlothHero", cost = 450, day = 15, walk = .2f, chop = .2f, clean = .2f },
        };

        public static readonly AdInfo[] Ads =
        {
            new AdInfo { name = "Flyers", desc = "20% more customers for a day.", cost = 12, more = .2f },
            new AdInfo { name = "Radio advert", desc = "45% more customers for a day.", cost = 35, day = 4, more = .45f },
            new AdInfo { name = "TV advert", desc = "90% more customers for a day.", cost = 90, day = 10, more = .9f },
        };

        static readonly Dish[] EveryDish = (Dish[])Enum.GetValues(typeof(Dish));
        /// <summary>What the restaurant can serve.</summary>
        public static readonly Dish[] AllDishes = EveryDish.Where(d => !Dishes[(int)d].cafe).ToArray();
        /// <summary>What the coffee shop can serve.</summary>
        public static readonly Dish[] CafeDishes = EveryDish.Where(d => Dishes[(int)d].cafe).ToArray();
        public static readonly Food[] AllFoods = (Food[])Enum.GetValues(typeof(Food));
        public static FoodInfo Info(this Food f) => Foods[(int)f];
        public static DishInfo Info(this Dish d) => Dishes[(int)d];
        public static UpgradeInfo Info(this Up u) => Upgrades[(int)u];
        public static readonly Outfit[] AllOutfits = (Outfit[])Enum.GetValues(typeof(Outfit));
        public static OutfitInfo Info(this Outfit o) => Outfits[(int)o];
        public static ShopInfo Info(this Shop s) => Shops[(int)s];
        public static Shop SoldBy(Up u) => (Shop)Array.FindIndex(Shops, s => s.sells.Contains(u));
        public static string Cap(string s) => char.ToUpper(s[0]) + s.Substring(1);
    }
}
