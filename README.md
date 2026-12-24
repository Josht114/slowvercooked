# Slovercooked

Run and upgrade a small restaurant as a sloth chef, then buy the old coffee shop and run two places. There is no ending: play for as long as you like.

## Unity version

Open this folder in Unity 6000.4.3f1, open `Assets/Scenes/Restaurant.unity` and press Play.

## Controls

| | Controller | Keyboard, left | Keyboard, right |
|---|---|---|---|
| Move | Left stick or D-pad | WASD | Arrow keys |
| Use, pick up, put down (hold to chop, wash and clean) | A or Cross | Space or E | Enter |
| Close a cupboard | B or Circle | Q | Backspace |
| Open or close your inventory | Y or Triangle | Tab | / |
| Pause | Start | Escape | Escape |

The shelf, fridge and freezer show one box for each food inside, with the number left on it. Open one to put away what you are holding or take out what you need. Move down past the last row to close it. You can put things down on any free kitchen worktop.

Playing alone, you can use any of these. For 2 to 4 players on one screen, choose a restaurant and then join with a controller or half of the keyboard.

## Your inventory

Each player carries a knife, a sponge and oven gloves, shown in the bottom right corner. The team shares the upgrades. Open the inventory to see them, and to change into any outfit the team owns. The game waits while it is open.

## A day

1. **Morning.** Put the delivery in the storeroom, visit the town square, set the menu, then turn the sign by the door to open.
2. **Open, 5 minutes.** Take orders, fetch the ingredients, chop, cook, plate and serve. Wash plates and scrub pans as you go. Faster service gets bigger tips.
3. **Closing.** A pop-up shows what you made and what is new in the shops. Clear the tables, mop the floor and order food for tomorrow. Food goes off, more slowly in a fridge or freezer.
4. **Evening.** See how the day went and start the next one.

If an ingredient runs out after someone has ordered, they pick something else, or leave without costing you any stars. Customers get a little less patient every day. A poor rating recovers quickly, but the fifth star takes a while to earn. If you run out of money and food, or run out of money with a very poor rating, a neighbour helps you out.

## The town square

The shops are open before you open and after you close. Something new comes to town most days.

- **Market:** cheap food, different every morning.
- **Construction:** a bigger dining room and kitchen, more shelves and a wine cellar.
- **Recruitment:** waiters, chefs, cleaners and baristas. Hiring is free, but each one is paid at the end of every day they work. Let them go here too. Anyone you can't pay leaves.
- **Furniture:** tables, decoration, coffee shop tables and the golden sloth statue, which brings 15% more customers.
- **Kitchen supplies:** cookers, fridges, freezers, recipes and gear, and better knives, sponges and oven gloves. Finer recipes make everything sell for 3% more each time.
- **Clothes:** outfits for the players. Some make you walk, chop or clean faster, or earn bigger tips. Buy one once and anyone in the team can wear it.
- **Advertising:** adverts that bring more customers for a day, or every day. Sponsoring the town brings 3% more each time.

Finer recipes and sponsoring never run out, but each one costs a fifth more than the last.

There is rent to pay at the end of each day: $5 for everything you have bought after the first ten. Staff don't count. If you can't afford it, you pay what you have.

## The coffee shop

An abandoned coffee shop stands at the east end of the square. After day 10 you can buy it for $900 at the board outside.

- Its sign decides whether it opens. It stays the way you leave it, and trades during the same five minutes as the restaurant.
- **Coffee:** put beans in the machine and serve the cup. **Latte:** take milk from the cupboard while you hold a coffee. **Cake:** a recipe from kitchen supplies, straight from the cupboard.
- Customers sit down already knowing what they want. Cups are paper, so there is nothing to wash up. The machine still needs a scrub now and then.
- Order beans, milk and cake at either order desk. They are put away for you. The cupboard holds 90 portions.
- It has its own star rating, shown under the money with how many people are waiting.
- A barista costs $90 a day and runs it while you are in the restaurant. You can hire two.
- More tables, a second machine and cakes are sold in the square once you own it.

## Saves

There are three restaurants to save. The game saves every morning and evening, in `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Slovercooked`. If you leave during a day, that day starts again from its morning.

Prices, recipes and upgrades are in `Assets/Scripts/Rules.cs`. Day length, patience and speeds are on the `Game` object in the scene.

## Models and textures

Everything is made by the scripts in `BlenderSources`, so nothing is downloaded or licensed from elsewhere. After changing a script, run it with Blender 5.3 from this folder and Unity picks up the new files:

- `blender -b -P BlenderSources/textures.py` makes `Assets/Textures`
- `blender -b -P BlenderSources/props.py` makes the building, furniture, food and `Assets/Editor/materials.json`
- `blender -b -P BlenderSources/characters.py` makes the sloth, staff and customers

After changing colours or adding a material, choose **Slovercooked > Rebuild Scene** in Unity.

## Browser version

The first version of the game is `index.html`. Open it in a browser. It needs an internet connection.
