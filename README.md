# Slovercooked

Run and upgrade a small restaurant as a sloth chef.

## Unity version

Open this folder in Unity 6000.4.3f1, open `Assets/Scenes/Restaurant.unity` and press Play.

- Move: WASD or arrow keys
- Cook, pick up, serve, clear: Space or E
- Pause: P
- Sound on or off: M

Prices and upgrades are in `Assets/Scripts/Rules.cs`. Day length, patience and speeds are on the `Game` object in the scene.

## Models and textures

Everything is made by the scripts in `BlenderSources`, so nothing is downloaded or licensed from elsewhere. After changing a script, run it with Blender 5.3 from this folder and Unity picks up the new files:

- `blender -b -P BlenderSources/textures.py` makes `Assets/Textures`
- `blender -b -P BlenderSources/props.py` makes the building, furniture, food and `Assets/Editor/materials.json`
- `blender -b -P BlenderSources/characters.py` makes the sloth, staff and customers

After changing colours or adding a material, choose **Slovercooked > Rebuild Scene** in Unity.

## Browser version

The first version of the game is `index.html`. Open it in a browser. It needs an internet connection.
