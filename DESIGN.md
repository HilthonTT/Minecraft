# Design

How the engine works. For building and playing it, see [README.md](README.md).

- [Project layout](#project-layout)
- [Client and server](#client-and-server)
- [World generation](#world-generation)
- [Structures](#structures)
- [Saved worlds](#saved-worlds)
- [Settings](#settings)
- [Game modes](#game-modes)
- [Lighting](#lighting)
- [Inventory](#inventory)
- [Rendering](#rendering)
- [Interface](#interface)
- [Particles](#particles)
- [Mobs](#mobs)
- [Sound](#sound)
- [Releases](#releases)
- [Noise](#noise)

## Project layout

| Path                   | Purpose                                                            |
| ---------------------- | ------------------------------------------------------------------ |
| `src/Minecraft.Core/`  | Engine library                                                      |
| `src/Minecraft.App/`   | Executable entry point                                              |
| `src/Minecraft.Tests/` | Tests for the parts that need neither a window nor a GPU            |
| `tools/`               | Programs that author assets, neither built nor shipped with the game |

Directories mirror namespaces exactly, so where a type lives is where its `using` says it does.

Inside `Minecraft.Core`:

| Directory            | Contents                                                                 |
| -------------------- | ------------------------------------------------------------------------ |
| `Audio/`             | Sound loading, the mixer, and what decides when anything plays             |
| `Entities/`          | Camera, the player on both sides of a connection, the mobs, and dropped items |
| `Games/`             | Game loop, window, game state, menu flow, input, start argument parsing    |
| `Inventories/`       | Stacks, the slots that hold them, and the catalogue of what can go in one  |
| `Inventories/Items/` | What a stack can be of: blocks, materials, tools, and how a tool meets a block |
| `Inventories/Crafting/` | The benches, the recipe book and what matches one against the other     |
| `IO/`                | Buffered binary reader and writer for network packets                      |
| `Logging/`           | Levelled console logger                                                    |
| `Network/`           | Client, server, sessions, packets, their handlers, and the chat commands   |
| `Physics/`           | Axis aligned boxes and ray tracing                                         |
| `Render/`            | Master renderer, chunk meshing, debug overlays, UI and the menu screens    |
| `Render/Particles/`  | The specks in the air: what moves them, what draws them, what throws them  |
| `Resources/`         | Textures, fonts and models, copied to the output directory on build        |
| `Shaders/`           | GLSL programs and their typed wrappers                                     |
| `Shapes/`            | Block and entity model geometry, and the registries that hold it           |
| `Textures/`          | Texture atlas, texture loading and the offscreen framebuffer               |
| `Utilities/`         | Only what belongs to no one caller: math, noise, directions, object pool, where player data lives, the build's version |
| `Worlds/`            | The world itself, and the client and server halves of it                   |
| `Worlds/Biomes/`     | The biomes and the climate map that decides between them                   |
| `Worlds/Blocks/`     | Block types, their states and the registry and palette that number them    |
| `Worlds/Chunks/`     | Chunks, the sections they are sliced into, and what streams them           |
| `Worlds/Generation/` | The generator itself: terrain sampling, ore veins and cave carving         |
| `Worlds/Decoration/` | What each biome grows on its surface, and the trees it grows               |
| `Worlds/Lighting/`   | The flood fill, its four channels and the map it writes into               |
| `Worlds/Structures/` | Villages and the framework that sites them and builds them across chunks   |
| `Worlds/Storage/`    | Reading and writing saved worlds                                           |

`Utilities/` is held to things with no one owner — a type used by exactly one area lives with that area
instead, which is why loading a texture sits in `Textures/`, the VAO wrapper in `Render/`, and the input
wrapper in `Games/` beside the window it reads.

## Client and server

The world only ever changes on the server. A client sends a request — place, break, interact — and applies
nothing until the server broadcasts the result back. Singleplayer runs the same path, with a server hosted in
the same process, so there is one code path rather than two.

Where a client is trusted, it is trusted to *observe* and never to decide: what was aimed at, how long a
button was held, how far a body fell. Every one of those is something this side has just simulated and the
server has only a tenth of a second old copy of, and every one of them is answered by the server deciding what
it is worth. The inventory is the single exception, and a deliberate one — it lives on the client alone, which
is why picking something up is a packet saying what you now have rather than a slot the server wrote into.

Chunks are generated on a background thread and streamed per player, nearest first, by a `ChunkProvider` that
each session owns. A chunk stays loaded while at least one player can see it. Meshing runs on its own thread
and hands one finished mesh to the renderer at a time, which keeps the large vertex buffers reusable and stops
a chunk change from stalling a frame.

## World generation

Which biome a column belongs to is read off a climate map — temperature and moisture, each its own noise
field. The surface blocks come from whichever biome dominates, but the height is a blend of all of them, so a
border comes out as a slope rather than as a step.

The climate is not read at the column being asked about but at a point dragged off it by a second, slower
field. Read straight, a climate field gives biomes the shape of the field itself: rounded blobs meeting along
smooth curves. Displacing the sample first bends those curves into something that interlocks — a tongue of
forest reaching into a plain, a bay of desert cut into the savanna beside it — without changing how large a
biome is or what share of the world it gets. The rivers are warped the same way, by a tighter field of their
own, which is what makes them meander.

| Biome        | Surface              | Character                                                     |
| ------------ | -------------------- | ------------------------------------------------------------- |
| Plains       | Grass over dirt      | Open and gentle, flowers through the grass, few trees          |
| Forest       | Grass over dirt      | Rolling, thick with oak and birch, mushrooms in the shade      |
| Taiga        | Grass over dirt      | Close pine forest on long low swells, moss and mushrooms       |
| Swamp        | Grass over dirt      | Lies about the waterline, so it comes out as pools and reeds   |
| Savanna      | Grass over dirt      | Flat topped plateaus with a scramble between one and the next  |
| Desert       | Sand over sandstone  | Dunes marching across a broad basin, cactus and dead bush      |
| Badlands     | Banded sand and clay | Mesas cut into level tables, walls striped by the beds of rock |
| Mountain     | Bare stone           | Ridged spines and gullies, patched with gravel and moss        |
| Snowy peaks  | Snowy grass          | The highest ground there is, pine over its lower shoulders     |
| Snowy plains | Snowy grass          | Flat cold country at sea level, lone pines and drifts          |

Two of them take something beyond a surface block from the biome. A swamp holds its own ground down to the
water rather than being washed to sand the way a shore is — beached wherever it met its own water it would be
a field of sand with puddles in it. The badlands lay their surface down in beds by height rather than by
depth, so a band runs level all the way around a mesa and carries on at the same height on the next one along,
and the wall between two tables is what puts those beds on show.

![Grassland running back to pine covered outcrops with grey mountains on the horizon, an oak village and its fenced wheat field in the middle distance](Screenshots/sample-2.png)

### Land and sea

How much of a column is land at all is decided before any of that, by a much broader field than the climate:
where it falls away the ground is taken down into an ocean basin, and the biome's own hills are faded out along
with it, so a sea has a floor of its own rather than the hills of whatever biome nominally covers it carried on
under the waves. Between the two the ground climbs, which is what puts a shelf and then a beach between a sea
and the land behind it instead of a wall.

Rivers are cut along the line where a second, finer field crosses zero — a contour of a continuous field either
closes on itself or runs forever, so a river never stops halfway. A river only ever lowers ground and only cuts
so deep, so it carves a valley through the highlands and holds water once the land it crosses is low enough to
fill.

Everything left standing open below sea level is then filled with water, which is what puts the sea into a
basin, the water into a river and a lake into any hollow that happens to fall below it. Ground the water
reaches is washed to sand whichever biome it belongs to, and to gravel further down, so every shore has a beach
and a sea reads as getting deeper rather than as one flat basin. Nothing is grown on a seabed, and no village
is sited on one.

![A river running down a broad valley between grassy hills, sand along both banks, a grey mountain rising on the left and a stick of TNT held in the corner of the view](Screenshots/sample-8.png)

### Snow and cliffs

Above the snow line the ground goes under snow, with sheets of glacial ice across part of it. The line itself
wanders, so it does not draw a contour around every summit at exactly the same height. Anywhere the ground
drops three blocks or more from one column to the next is left as the bare rock of its biome, which is what
puts faces on the cliffs and keeps soil off them.

### Underground

Veins of coal, iron, gold, redstone and diamond are laid in bands by depth, along with pockets of dirt, gravel
and clay, and the occasional seam of glowstone that lights a cave when one breaks into it. A vein belongs to
the chunk its centre falls in but is laid down by every chunk it reaches into, so it comes out whole instead of
sheared off at a border. Caves are carved after the veins, so a tunnel cutting through one leaves its face
showing in the wall, and the floor of the world is bedrock.

A tunnel is normally pinched shut as it comes near the surface, which is what keeps the ground from being
riddled with holes. Where a slow mask field is high that pinch is lifted, so any tunnel that happens to pass
close by breaks out of the hillside as a mouth. Doing it that way rather than digging shafts down to meet the
caves is what makes an entrance read as one: the cave behind it was already going that way, where shafts dug
from above all arrive as the same round hole.

Ravines are cut afterwards, along the line where a low frequency field crosses zero — the same trick the
rivers use, so a gorge wanders for hundreds of blocks and never ends in a wall. A second, broader field
decides which stretches of that line actually gave way, which is what keeps them rare. The walls lean in as
they go down, so a ravine has a mouth wider than its base, and its floor wanders along its length rather than
bottoming out at one height. Cut after the caves, a gorge deep enough opens the tunnels it crosses into its
own wall.

### Springs

Wet country with a wall in it gets water coming down that wall: a spring at the lip, a ribbon on its way down
and a pool at the foot. Mostly the wall is the side of a ravine, since terrain noise on its own is far too
smooth to drop six blocks between one column and the next, and sometimes it is the mouth of a cave.

The whole fall is written out rather than a source left for the water physics to run. Terrain is written into
a chunk that is not part of a world yet, so nothing generated is ever ticked; and a chunk nobody has touched
is thrown away and regenerated rather than stored, so what is generated has to be what the physics would have
settled on anyway. It is: a spring feeds the cell below it, water coming down a face feeds the next one, and
both hand on what a source would.

![A wide cave chamber lit by torches along its floor, a seam of coal showing in the far wall and a pocket of dirt broken into overhead](Screenshots/sample-10.png)

## Structures

A village is larger than a chunk, so every chunk it covers works out the whole layout from scratch and keeps
only its own slice; two chunks that disagreed would leave a house cut in half along the border.

An `IStructure` therefore has to be a pure function of the world seed and its position, and it reads the ground
through `ITerrainSampler` — which recomputes terrain from the seed — rather than out of the world, since the
neighbouring chunks it spans are not loaded while any one of them is being generated.

![Plank and log houses stepping down a terraced meadow, sheep grazing between them, mountains on the horizon and a torch held in the corner of the view](Screenshots/sample-4.png)

## Moving blocks

Water runs and sand falls, and both are driven the same way. A block asks `World.ScheduleBlockUpdate` to be
looked at again in so many ticks, and gets `OnScheduledUpdate` when the delay runs out. Nothing is polled: a
cell earns an entry only when it is placed or when something next to it changed, so an ocean nobody has touched
costs exactly nothing however many million cells of it are loaded. Only the server schedules — a client is told
what came of an update rather than running the same simulation against block changes that arrive a moment apart
and reaching a different answer.

### Water

How deep water stands in a cell is carried by *which block it is* rather than by a state hung off the side of
it. A section stores a bare id per cell and keeps a full state only for the handful of blocks that need one, so
a level held as state would put an object and a dictionary entry behind every cell of every ocean in view. Nine
registry entries — a source, water on its way down a drop, and seven thinning levels of it — cost that once,
and everything downstream reads the depth off the id it was already reading.

A source never empties, which is what makes a lake a lake: breaking its wall floods what is beyond it rather
than draining what is behind. Running water holds nothing of its own and is worked out afresh from what feeds
it every time it is looked at, so cutting a flow off makes it retreat towards its source and dry up. Water
pooled between two sources becomes one itself, which is what makes a pool dug between a pair of them worth
drawing from. Water runs down before it runs sideways, so a drop is a column rather than a spray, and a fall
reaching the floor spreads out from there as strongly as a source would.

Anything with no body of its own — a flower, a torch, a tuft of grass — is washed out of the way. Anything that
holds a body up holds water back. An entity in the water is carried along by it, read off how deep the water
stands against the cells around it: still water cancels out to nothing from every side, and a run of it pushes
towards its shallow end, which is the way it is going.

### Lava

Lava is water's machinery run at a different speed. Both are a `BlockFluid`, which holds everything about
reading a level off the id, feeding from neighbours and running down before sideways; what a fluid is left to
say is how far it spreads, how long it waits between steps, and whether two springs make a third. Lava has
four levels against water's eight, waits thirty ticks against five, and never pools into a new source, so a
lake of it stays the size it was and a spill of it stays short.

The two only ever meet at the lava. A lava cell touching water hardens as its next update comes round,
obsidian from a source and cobblestone from anything running, and lava that runs down or across into water
turns that cell to stone. Water needs no rule of its own for it: water arriving beside lava is a change
beside the lava, which is already what schedules the lava to look again.

A source is a light source, through the same `ILightSource` a torch uses, and it is drawn with the solid
blocks rather than the translucent pass water takes. What it does to things in it is the server's to decide:
every tick it looks for entities overlapping lava, burns a player or a mob four half hearts through the same
gates any other blow goes through, and destroys a dropped item outright.

The deepest caves are filled with it, anything the carver hollows out at or below `CaveCarver.LavaLevel`.
That is a pure function of the carve like the rest of it, so it regenerates identically. A world saved
before lava existed keeps air in the caves of the chunks it had stored, beside neighbours that now generate
with lava in them; the border is ten blocks off bedrock and settles the first time something disturbs it,
which was not worth refusing old worlds over.

### Sand and gravel

A block with nothing holding it together drops a cell at a time rather than turning into a falling body of its
own. A fall is therefore a run of ordinary block changes, which everything downstream already knows what to do
with: the clients watching are told about it the way they are told about any other placement, and a pile that
came down while nobody was near is on disk as the blocks it settled into rather than as something in flight.
Somebody standing underneath holds the fall up where it is rather than being buried, since a placement into an
entity is refused and the block would otherwise have gone from the world altogether.

## Saved worlds

```
saves/world/
  level.dat          format version, seed, time of day and game mode, as plain text
  chunks/c.0.-1.gz   one gzipped chunk, named after its grid position
```

Only chunks that were actually **modified** are stored. Everything else is regenerated from the seed on demand,
which is both faster and far smaller than writing terrain nobody has touched — a world that has only been
walked across saves nothing at all.

This works because generation is fully deterministic: the noise fields are seeded from `seed`, and each chunk's
decoration draws from a `Random` seeded by mixing the world seed with the chunk position. Two worlds created
with the same seed generate byte-identical terrain.

> That determinism is load bearing. If you add generation code, drive every random choice from the `Random`
> handed to `IDecorator.Decorate`, never from an unseeded one, or stored chunks will stop matching their
> regenerated neighbours.

Renaming a world moves its directory and deleting one removes it outright, both only ever from the main menu,
where nothing is loaded to be moved out from under.

A block that holds things, a chest or a furnace, keeps its contents in its block state, written after the
id in the same payload a torch writes its attachment into. So they are saved with the chunk, sent in chunk
data, and carried in a placement without a second store beside the world to keep in step with it. Adding
them did not bump the format: a chunk written before they existed contains none of their ids.

The save format is at version 2. Version 1 worlds are refused rather than opened: only modified chunks are
stored and the rest are regenerated, so a world made before the terrain was reshaped to hold water would come
back as half its old ground and half new ground that no longer joins onto it. A save whose `version` does not
match the running build is refused rather than misread, and a corrupt chunk file is reported and regenerated
instead of taking the world down with it.

Passing `seed` for a world that already exists is ignored, with a warning — its terrain is already fixed. To
start over, delete the world directory or pick a different `world` name. `gamemode` follows the same rule and
for a weaker but real version of the same reason: a world built up in creative and reopened in survival is a
world whose contents were never earned.

The game mode was added without bumping the format version, because an absent key reads as its fallback rather
than as a broken file: a version 2 world written before there was a choice comes back as creative, which is
the only mode it was ever played in.

## Settings

`GameSettings` holds what one player prefers of the game, as against `Constants`, which is what the game is. It
lives in `options.txt` in the player's data folder, in the same plain `key=value` text a `level.dat` uses, and
is read before anything built from it — the camera is constructed with the chosen field of view rather than
being corrected to it afterwards.

The data folder, which also holds `saves/`, is decided once by `UserData`. It is `%APPDATA%\MinecraftClone`,
so that a release unzipped into a fresh folder finds the worlds the last one made. Anything already living
beside the executable wins over that — a `saves` directory, an `options.txt`, or an empty `portable.txt` put
there on purpose — because a copy that has always kept its worlds next to itself must not appear to have lost
them after an update. `MINECRAFT_CLONE_DATA` overrides both, which is what a test or a second install wants.
Shipped assets are a different thing and are still read from beside the executable through `Assets`.

Every setting applies the moment it changes rather than at the next world, which is why the options screen dims
the world instead of covering it: a render distance or a field of view can be judged against the thing it
changes. A single `OnChangedHandler` carries each change out to the camera, the mixer and the fog, and it is
only raised when a value has really moved, so a handler that costs something can hang off it directly while a
slider is being dragged.

Render distance is the one that cannot be settled on this side. The server owns which chunks are loaded and
streamed, so the client sends a `PlayerSettings` packet — on joining, and again on every change — and the
server holds what it asks for against a ceiling of its own before storing it on the session. `ChunkProvider`
reads that figure every update, so the world being streamed follows the slider. The fog is measured against the
same distance, so moving it moves the horizon rather than leaving the haze somewhere the world no longer ends.

## Game modes

A world is played in one of two modes, chosen when it is created and moved afterwards by `/gamemode`. Creative
is the drawing board the game was before there was a choice; survival is the loop of breaking a block, picking
up what it left and spending it again.

The mode belongs to the server. It is fixed on the world in `level.dat`, everyone who joins is put into it,
and a client is told what it is with its join accept — carried there rather than sent after the fact, so there
is never a frame in which a client has a world in front of it and the wrong rules for it. `/gamemode` writes
the new mode back onto the world as well as onto the player, so a world reopens in the mode it was left in.

### Breaking

A block carries how long a bare hand takes to get through it, held as a time rather than as Minecraft's own
hardness figure because it is the numerator of the one division that matters: that time divided by the dig
speed of the right tool for the block. `Harvesting` is where the two meet, and it is the only place either
half is read against the other.

Which tool is the right one is a property of the block — a log answers to an axe, earth to a shovel, stone and
ore to a pickaxe, and a flower to nothing at all. A tool of any other kind is worth no more than a fist. Two
further facts sit beside it: whether the block leaves anything behind for a bare hand, and how deep it is
buried, meaning the lowest material that earns anything from it. They are kept apart because they answer
different questions — one asks whether a tool was needed, and the other whether the one brought was good
enough, and a block that needs no tool has nothing to be too poor for.

A block that wants a tool and is being dug without one takes three times as long as its bare figure rather
than the same. Without that, the fastest way through a wall of stone would be to throw the pickaxe away and
keep the cobblestone you were not going to get either way.

The timing runs on the client, and has to: this side knows what is under the crosshair on every frame, where
the server has a look direction a tenth of a second old. Nothing else moves, though. What is sent when the
time is up is the same removal request a click has always sent, and the server still decides whether the block
goes — so all the client decides is *when to ask*, which is the same thing it decides for a punch.

The outline around the block is the progress bar, brightening and thickening as the block comes apart. A bar
somewhere on the interface would be read a long way from the thing it is about; the block is where the player
is already looking.

### Drops

Breaking a block throws out a `DroppedItem`, an entity a quarter of a block across that falls, slides and is
swept up by walking over it. What a block leaves behind is its own business, and most things leave themselves:
the exceptions are the ones that come apart on the way out — stone into cobblestone, grass into the dirt under
it, and each of the five ores into what was buried in it.

Nothing is left at all when the swing was made with too little. That is the gate in front of the drop, and it
is asked before the block is asked what it would leave: a wall of stone still comes apart under bare hands,
and still leaves no cobblestone.

Leaves are deliberately not an exception. In the game this borrows from they tear and leave a sapling instead,
but dropping nothing would put a full building block permanently out of reach. So leaves leave themselves, and
one break in ten leaves a sapling as well. Every tree is crowned with the same leaves, so which sapling it is
comes from the nearest trunk. Wild grass works the same way with seeds, which is where wheat starts. A block
that can leave more than one thing says so through `Block.AddDrops`, which is handed the world and the position
for exactly this kind of question. Ripe wheat is the plainest case: a wheat and a few seeds to plant again.

Drops are thrown by the **packet handler**, not by the world's own block removal. Everything goes through that
removal: water washing a flower away, a bank of sand settling a cell at a time, a blast taking a hillside
apart. Only a player swinging at a block has earned anything, and the handler is the one place that knows a
swing is what this was. A removal carrying more than one position is a debug tool clearing a volume rather
than a break, and pays out nothing.

A player can also put one there on purpose, with `Q`. That travels the other way along the same seam: the
stack leaves the inventory on the client, which is the only thing that has one, and the server is told what
was thrown so it can put it in the world. What it is asked to throw is taken on trust for exactly that
reason — there is no second copy here to check it against — so what the server does check is that the stack
is a possible one at all, since a count out of range or an id naming nothing would otherwise put something
impossible into the world. How worn a tool is travels with it both ways, or throwing a nearly spent pickaxe
down and picking it up again would mend it. Throwing is survival's alone: a creative slot has a bottomless supply behind it,
so a stack thrown out of one is a stack made from nothing.

A thrown stack cannot be collected for two seconds, against the fifth of a second a broken block's drop
waits. Both numbers are the same idea — long enough that what happens next reads as a separate event — but a
throw has to outlast the walk away from it, or the key would hand the stack straight back.

Pickup is the one seam where the two sides hold different halves of one fact. The server owns the item lying
in the world and decides who collected it; the inventory it lands in lives on the client and nowhere else. So
the item leaves the world on the server and the player is told what they now have. Anything that will not fit
is lost with it — thirty six slots is a great deal of room, and a server side inventory is the change that
would close this properly.

A third strand runs along the same seam, and tools are what put it there. What a seam of iron leaves behind
now depends on what was swung at it, and only the client knows that, so the client says what is in its hand
whenever the answer changes — `PlayerHeldItemPacket`, sent on a change of selection rather than with every
swing, and once more on joining so that the server is never left assuming an empty hand. The server keeps that
one stack on the player and asks it about every break. It is trusted exactly as far as the other two are: a
client that lied here would be claiming a better pickaxe than it owns, and the same server side inventory is
what would close all three.

### Health

Health lives on `ServerPlayer` for the same reason a mob's lives on the server side of the world: the only
thing that decides a blow lands is there, and a client holding its own copy of the number would be a second
opinion on it. What the client is sent is the bar to draw, and a flag saying whether the change was a blow or
the bar mending, because nothing about a number going down says which.

A zombie's swing is dealt where the zombie is. A fall is not: the server sees a position every tenth of a
second and could not tell a drop from a walk down a staircase without rebuilding the whole flight, while the
client has just simulated the body and knows exactly where it left the ground and where it stopped. So the
client reports how far it fell and the server decides what that is worth — the same division a punch already
uses, where the client says what it aimed at and the server says what it cost.

The bar mends itself a half heart every four seconds once a player has been left alone for six, as long as
they are well fed. Dying puts the player back at the world spawn with everything they were carrying, since a
lost inventory is hours of digging with no way to make any of it back quickly.

Survival reach is five blocks against creative's forty, and that is load bearing rather than cosmetic: a block
broken falls where it stood, and one broken from forty blocks away is one nobody can pick up. Reaching a thing
and collecting it are the same distance, so they are the same number.

### Hunger

Food lives on `ServerPlayer` beside health and for the same reason. The server charges a player for what it
sees them do: the distance between two position reports, ten times over while they sprint, a swing, a block
broken, a blow taken, and above all a half heart healed. The charges pile up as exhaustion and every four of
it costs half a shank. Regeneration waits for eighteen of twenty, which is what makes food the thing health
is paid for with, and an empty bar drains health back down to a single half heart, never below it. Starving
is a push to go and find something, not a way to die.

Sprinting is reported rather than inferred. The server could work out a speed from positions a tenth of a
second apart, but not tell a sprint from a fall or a current, so the client says when it starts and stops,
alongside its fall and its held item. A jump of more than eight blocks between two reports is a teleport or a
respawn and is not charged as a walk.

Eating is the client's, like placing a block. It holds the button, spends one from the stack when the time is
up, and tells the server what it ate. The server checks that it is food and that there is room for it and
answers with the new figure. Only a survival player's kill leaves meat, by the same argument that only a
swing earns a block's drop.

## Lighting

Lighting is a flood fill over four channels — red, green, blue and sunlight — packed into a `ushort` per block.
Placing or breaking a block repairs only the affected region rather than relighting the chunk, and
`SmoothLighting` averages the neighbouring cells at mesh time to get per vertex gradients and ambient
occlusion.

### Torches

A torch is the only light the player can put down, and the reason the coloured channels are worth having: it
burns a deep orange, short of glowstone on every channel and much shorter on blue, so a lit passage reads as
having been lit by somebody rather than as daylight let in.

Nothing had to be added to the lighting for it. A `BlockState` that implements `ILightSource` is collected into
the chunk's `LightSourceBlocks` when it is placed and dropped from it when it is broken, and the flood fill
already works from that list, so the torch only had to say what colour it burns.

What a torch does need of its own is which way it was put down. The face that was clicked is known only at the
moment of placing and is gone by the time the world has the block, so `IOrientedBlockState` hands it over on
the way past; the attachment is then a byte of the block's saved state, and the model is one of five shapes
built once at start up rather than sheared per torch as it is meshed. A torch on a wall watches only the block
it is attached to, so digging the floor out from under one leaves it where it is, and taking its wall away
drops it.

![A narrow alley between village buildings, lit warm orange by a torch on the wall, with a torch held in the corner of the view](Screenshots/sample-5.png)

## Inventory

Thirty six slots — nine of hotbar and three rows of storage — held as one array rather than as two collections
with a rule joining them. A stack moving from the storage down onto the hotbar is then an ordinary write to a
slot, and the screen that moves it never has to know which half of the run it is writing into.

An `ItemStack` is a value type, so a slot holds a pile rather than a reference to one: two slots that happen
to contain the same thing are still two separate piles of it, and copying one out of a slot cannot leave the
two aliased.

What a stack is *of* is an `Item`, and every block has one carrying the block's own id. That is what keeps one
run of ids under both halves: an id that has always meant a block still means it, on the wire and in a save,
and the things that are not blocks start at 256, well clear, so neither half has to move to let the other
grow. `ItemRegistry` fills the block half in by walking `BlockRegistry` rather than by naming every block
twice, so a block added there needs nothing done to it to become something that can be carried.

Wear lives on the stack rather than on the item, because two pickaxes are the same item and are not the same
pickaxe, and only the thing in the slot can know which of them has been swung more. It follows that anything
carrying wear comes one to a slot: pouring two half spent pickaxes together would have to invent a number for
the result.

The same thirty six slots are two different things in the two game modes. In creative the inventory has an
endless supply behind it: the hotbar opens filled, placing a block costs nothing, and the list across the top
of the screen hands out whole stacks of anything in the game. In survival it is a container and nothing else — it opens empty,
a placement comes out of the stack in hand, and the only way anything gets in is `Inventory.TryAdd`, which
pours a stack into the first slots that will take it and is where a block just picked up off the ground lands.

Which of the two it is decides three things that would otherwise be ways of helping yourself to what survival
is about earning, so all three are gated on it: that list is left off the screen, the middle mouse button
reaches no further than selecting a hotbar slot that already holds the block, and the hotbar opens empty.
Switching modes starts the inventory over rather than carrying it across, because a hotbar filled by creative
is a hundred blocks of building material and a stack of TNT that survival never had to earn.

Placing a block is the one place the client gets ahead of the server: the stack is spent when the request is
sent rather than when the placement comes back confirmed. It can afford to be. Everything the server would
refuse a placement for is tested first — the block being able to stand there, and nothing standing where it
would go — so the answer is only ever no when the world changed underneath within the tenth of a second
between. Waiting instead would mean a hotbar that lags a block behind every click.

![The inventory screen open over a grassland at dusk: four rows holding every block in the game under the heading Blocks, three empty rows of storage under Carried, and the nine hotbar slots along the bottom each with a stack of sixty four](Screenshots/sample-12.png)

The stack on the cursor lives on the inventory rather than on the screen showing it, so closing the screen
mid-move cannot lose it; what is on the cursor is poured back into the slots on the way out.

### Crafting

A recipe is either a picture or a bag. A shaped one cares where its ingredients sit relative to one another —
a pickaxe is a bar across the top with a shaft under the middle of it, and the same three planks in a row with
two sticks beside them is nothing at all — and a shapeless one cares only what is on the bench, because planks
are planks wherever the log was put down.

A shaped pattern is slid over every position it could sit at rather than being required to start in the
corner, and every cell of the bench is checked and not only the ones the pattern covers, so a correct pattern
with a stray plank beside it is not a match. Patterns may also be read from the other side, which costs
nothing for the symmetric ones and means an axe laid out left handed is still an axe.

What a bench makes is worked out from the bench rather than stored: every write to a cell walks the book
again. At this many recipes that is nothing, and it means there is no second copy of the answer to be left
stale by an edit that forgot to refresh it.

There are two benches and one class. The two by two is carried around inside the inventory and the three by
three belongs to whichever crafting table is open, and a recipe does not care which it is being laid out on,
only whether it fits. Where the line falls between them is the whole shape of the early game: everything
needed to reach a first pickaxe — planks, sticks, torches, and the table itself — fits in the small one, and
every tool needs the large one. A player who has never found a table is never stuck for want of one, and a
player who wants a tool has to build the table first.

There is one screen for both. Opened with the inventory key it shows the small bench; opened by reaching for a
table it shows the large one, and everything else about it is the same. Two screens would have been the same
layout written twice, differing in one number.

A crafting table holds nothing and remembers nothing. What is laid out on it lives on the client that opened
it and is handed back the moment the screen closes, which is why the server is never told the block was
reached for at all: there is nothing there for it to keep, and the inventory the bench draws from is already
on the side that opened it. It is a real interaction only in the sense that a right click has to open the
bench rather than build on top of it.

### Tools

A tool is a kind and a material and nothing else. The kind decides which blocks it is the right thing to swing
at; the material decides how fast it digs, how deep it reaches, how long it lasts and how hard it hits, and
all five materials' figures are written down in one place. Gold sits off the ladder rather than on it — it
digs faster than diamond and wears out faster than wood — so it is a thing to spend a lucky vein on rather
than a step on the way anywhere.

Wear is spent on the client, alongside the placement that is spent there and for the same reason: the
inventory is that side's. A tool worn through simply empties its slot, and the server hears about it through
the held item packet the change raises.

Iron and gold ore drop the ore block, and a furnace turns it into the ingot.

### Furnaces and chests

A chest and a furnace are the blocks that hold things, and what they hold is their block state: an
`IContainerState` with a slot count, a rule for what each slot takes, and whether a slot can only be taken
from. That puts their contents wherever a block state already goes, as described under saved worlds, and
the server's copy is the real one.

The inventory the other half of every move comes out of still lives only on the client, so a move is the
client's to make. It changes the slot in its own copy at once and sends the server what the slot now holds.
The server checks what it can: the container is there and in reach, the stack is a possible one, the slot
would take it, and a slot that can only be taken from has not grown. Then it writes the slot and sends the
whole state to everyone in range. That is the same trust `Q` and pickups already run on, and the same
server side inventory would close all of them together.

A furnace ticks on the server and changes its own slots while somebody may be moving things in and out of
them. A client that let a sync written before its last move overwrite that move would see a stack it had
already taken reappear, and could take it twice. So each move carries a number, every sync carries the last
number the server had processed from that player, and a client ignores syncs that are behind its own moves.
Two players in one chest at once are still last write wins, which can double a stack moved by both in the
same instant.

A furnace burns fuel only while there is something it can smelt and room for the result, so nothing is wasted
on an empty furnace or a full one. It sends its progress every half second while it burns and at once
whenever a slot or the flame changes. Being lit changes the face it shows, which is the one thing a sync can
alter that the mesh depends on, so a state reports an `Appearance` and the client remeshes only when that
has moved. It does not give off light; that needs relighting a source in place, which the lighting does not
do yet.

Breaking one spills its contents, on the server, whatever broke it. The contents were never the swing's to
earn, so unlike a block's own drop they do not wait for a survival player. A placement arrives with its state
emptied, since a client is otherwise free to place a chest already full.

### Things in slots

A slot could have shown a flat square of the block's texture, but half the blocks in the game are not squares
— a torch, a flower, a cactus — and the ones that are read as the same grey tile as each other until they are
turned. So a slot draws the real model, through an orthographic projection laid out in canvas pixels: the same
geometry, atlas and face shading the world uses, seen from a fixed corner and lit by a flat daylight, so a
slot reads the same at midnight as at noon.

That is geometry with a depth buffer, which a canvas is not — a canvas is a stack of flat quads drawn in the
order it was given them, and a cube needs to know which of its own faces is in front. So the interface is
drawn in three parts: the panels, then the blocks standing in whichever of them are slots, then the counts and
labels that have to be read over those blocks. A canvas says which of the two passes it belongs to, and the
screens that own slots keep their numbers on an overlay while their panels stay behind the blocks.

The projection puts its origin at the top left so that a screen laying its slots out in pixels can hand those
same numbers straight over. That flips the winding of every face, so culling is off for the pass and the depth
test alone decides which side of a block is seen — which the models made of thin quads needed anyway.

Everything that is not a block is a picture rather than a shape, and in a slot it has nothing to gain from being
turned. So those are drawn face on, wearing one cell of a second sheet. The two kinds share the one pass and
differ only in which sheet is bound and whether the icon is turned before it is drawn, and the sheet is tracked
across the batch rather than uploaded per icon, so a screen full of blocks binds once.

That second sheet is kept apart from the block sheet rather than squeezed into the spare cells of it, because
the two are read in different ways: a block cell is a surface, tiled over a face and lit by which way that
face is turned, while an item cell is a silhouette, cut out and shown whole. It also carries a real alpha
channel, where the block sheet marks the see through parts of a plant in white and has them punched out on
load — which means the cut out costs the shader nothing new, since it already throws away anything under half
an alpha. The artwork is generated rather than drawn: twenty five tools are five shapes in five colours, so the
shapes are written down once in `tools/make-item-atlas.py` and stamped out in each material's palette, and its
output is committed so a build never depends on the script having been run. Each palette is five shades of one
material, from an outline to a shine, and a shape is shaded in them from its lower right edge to its upper left,
so a tool reads as something solid even at the size of a slot.

Outside a slot a picture is given a thickness. `ItemSpriteMesh` puts it on a front and a back a sixteenth of a
block apart and walks the outline of its solid pixels, closing the gap with a rim that takes its colour from the
pixel it belongs to. That is what lets a sword be held nearly edge on, the way Minecraft holds one, and still
have an edge to show. The outline is read off the image on the way in, by `OpacityMask`, since once a texture
has gone to the graphics card there is nothing left to ask.

Meshes are built once per item and kept, since an icon's light never changes. `HeldItemRenderer` builds its
own the same way and through the same code, the difference being that whatever is in a hand is lit by where the
player is standing, and so is rebuilt when they carry it into a cave. `DroppedItemRenderer` shares them again:
anything lying on the ground turns on the spot, a block and a tool alike.

## Rendering

### Water

A chunk is meshed into two buffers rather than one. The solid blocks go down first, and the water is drawn
after them and after the entities, blended over whatever ended up behind it, with depth writes off so one
stretch of water does not cut a hole in the stretch behind it and with culling off so its surface is still
there when looked at from underneath.

Two cells of water share no face, so the inside of a sea carries no geometry at all: what is drawn is the skin
where it meets the air. The one exception is water lying against shallower water, where the strip of side
standing above the shallower one's waterline is open to the air and has to be drawn, or a flow running downhill
would be see through along every step of its way. Under water the sky is left out entirely and the fog closes
to a few blocks of dim blue, which is what reads as having gone under.

The second buffer is chosen by a block being translucent rather than by it being liquid. Lava is liquid in
every way that matters to a body in it and opaque to the eye, so it goes down with the solid blocks, and being
inside it closes the fog to a couple of blocks of orange instead of blue.

### Glass

Glass is a full cube cut out of the block sheet the way a flower is: its cell is marked for punching out, so
the pane is its frame and nothing else. It is not opaque, so the blocks behind it draw the faces that touch
it. A wall of it would then show every inner frame, so a block can say that it hides the faces it shares with
another of itself, which glass does. Broken, it leaves nothing, as in the game it comes from. Sand is
plentiful and a furnace makes more.

### Fog

Distance is hazed over with fog, in the horizon colour of whatever hour the world is at, so that it turns
orange at sunset and near black at night along with the sky behind it. The distance it is measured over ignores
height, because that is the shape the world is loaded in — chunks are columns kept or dropped on how far away
they are horizontally.

It closes over completely at exactly one view distance, which is the nearest the edge of the loaded world can
ever be, so terrain dissolves into the sky instead of ending along a line. The loaded area is a square, so
measuring the fog as a radius also closes it over the corners first, and what is left visible reads as a circle
rather than as four straight edges.

### Realistic shaders

`Options` → `Shaders` switches between two pipelines while the game runs. Off is the original one, unchanged:
the world shader, the skydome and a vignette pass over an eight bit framebuffer. Realistic is a
`RealisticPipeline`, built the first time it is asked for, so a player who never turns it on never pays for
its programs or its buffers. Turning it off again hands back the float framebuffer and the bloom buffers, which
are what take the memory, and keeps the programs for the next time. `MasterRenderer` reads the setting
each frame and draws through whichever is current, which is what lets it change under a moving camera.

Both draw the same chunk meshes. The vertex's packed illumination had two bits spare at the top, and the mesher
now writes a material into them — solid, leaves, plant or water — which the original shader masks off and the
realistic one reads to decide what sways and what ripples. Leaves move as a whole and plants only at their top
corners, so a stalk stays rooted; sugar cane and cactus stack, and are left still so the pieces of one do not
drift apart.

Light comes from where the sky says the sun or moon is, with the sun's arc tilted some twenty four degrees off
the vertical so that walls are not all left in the dark at noon. That direct light is laid over the baked sky
and block light rather than replacing it, so a torch in a cave and smooth lighting's corner shading look as
they always did, and it warms towards sunrise and sunset and turns to a dim cool moonlight at night.

Shadows come from a 2048 square depth map covering some hundred and sixty blocks, centred a little ahead of the
camera and moved only in whole texels of itself, so edges do not crawl as the player walks. Only the solid
part of each chunk inside it is drawn into it, cut out blocks by their texture so a flower casts the shape of
a flower, and the same sway is applied so a moving leaf and its shadow agree. It is sampled with a three by
three filter, faded out towards its own edges, and skipped entirely when the sun is too low to cast anything.

Water bends its lighting with four layers of moving waves without moving a single vertex, reflects the sky's
colour more the flatter it is looked across, and carries a glint of the sun bright enough to bloom. Under
water and underground the reflection is left out, because there is no sky there for it to show.

The frame is drawn into a sixteen bit float target so the sun and its glint can be brighter than white. A
quarter resolution pass picks out what is brightest and blurs it into bloom, and the final pass rolls off
highlights with a curve that leaves the mid tones where the original pipeline puts them — a full filmic curve
was tried and crushed the shadows — before a mild grade and the vignette. The interface is drawn after all of
that, so neither pipeline tints the menus.

The fog keeps the distances it always had, so terrain still dissolves exactly at the edge of the loaded world,
and takes on the glow around the sun when looking towards it so the horizon meets the sky in the same colour.
Mobs and dropped items go through their own shaders and are graded with everything else, but do not receive
shadows.

### The block in hand

The held block is whatever is in the selected hotbar slot, so this and the bar along the bottom of the screen
are two views of the same thing: the slot says which block and how many are left of it, and this says what it
looks like in the hand carrying it.

It is drawn through the same shader the world is, with the view matrix set to the identity. That is
what pins it to the screen: its vertices are already where the eye is looking from, so turning the head moves
the world past it and leaves it where it was. The depth buffer is cleared first, so terrain the player is
standing against can never cut into it, and it is drawn through a projection of its own at a fixed field of
view, so widening the view opens up the world without throwing the block off the corner of the screen.

Its mesh takes every face of the block, hidden ones included, since there is no neighbouring block in a hand
for any of them to be buried against, and shades them by orientation with the same fixed figures the chunk
mesher uses, so a block in the hand reads the same way one in the world does. The mesh is rebuilt only when the
block, its state or the light where the player is standing changes, which is what lets a torch carried into a
cave go dark with the room around it without rebuilding anything per frame.

![A wide grassland of long grass and flowers under a clear sky with a plank platform built out across it, the hotbar along the bottom of the screen with a torch selected in the first slot and that torch held in the corner of the view](Screenshots/sample-11.png)

## Interface

Every screen is a `UICanvas` of components in pixels, and those pixels are scaled. `UIScale` picks a factor
from the window — the smaller of its height against 720 and its width against 1000 — and multiplies the GUI
scale setting into it, so the interface grows with the window and still fits a short one. Mouse positions and
the item icons drawn into slots are converted between the window and the canvas through it, which is the one
place the two meet.

Looks are kept in one place: `UITheme` holds the palette, spacing and text sizes, `UIPanel` and `UISurface`
draw cards and bevelled buttons, and `UIMotion` eases hover, pressed and selection changes on a frame clock so
nothing snaps. The few images the interface needs — hearts and shanks with their halves, the title backdrop —
are drawn into textures in code by `UIPixelArt` rather than shipped.

Controls derive from `UIWidget`, which knows about focus. Every screen gives its controls an order, `Tab` and
the arrow keys walk it, and the focus ring only appears once the keyboard has been used, so it stays out of
the way of someone using the mouse. A control can claim the arrow keys or typed text for itself, which is how a
slider or a text box keeps `Left` and `Right`. A button acts when the mouse is released over it rather than
when it goes down, so a press can still be dragged off and abandoned. `Escape` goes back on every screen, and
`Enter` presses whatever the screen has marked as its main action.

Text editing lives in `TextEditBuffer`, apart from any drawing, so the text boxes and the chat share one set of
rules for the caret, selection, word jumps and the clipboard, and those rules are tested without a window.

The options screen is a list of rows, each one a line in its constructor — `Section`, `Slider`, `Toggle` or
`Cycle`, given a name and a way to read and write its setting. Rows lay themselves out, read their values
again whenever the screen opens, join the keyboard order, and scroll if there are ever more than fit.

The world list reads each world's `level.dat` and the times on its files to show the mode, how long ago it was
played and its seed. Deleting puts `Keep It` first and focused, so `Enter` and `Escape` both keep the world,
and holds `Delete Forever` back for a moment and a half.

## Particles

Specks are a fixed array of structs reused in place: there are hundreds of them at a time and every one is
walked each frame, so a class per speck would cost more than simulating it. A full array drops the newest
rather than growing.

They are moved one axis at a time against the world, which is what lets a chip slide along a wall it has run
into rather than stop dead against it, and what is solid is measured by whether a block has a collision box
rather than by whether it can be seen through — so a speck falls past grass and into water, and is stopped by
leaves. A speck has no width, so where a body needs a swept box this only has to ask what is in the cell it is
about to enter.

Their geometry changes every frame, so unlike everything else the renderer owns its buffers directly and
refills them in place rather than building a `VAOModel` per frame, which would mean creating and deleting GL
buffers sixty times a second. They are drawn after the solid world and before the water, so terrain hides them
and a splash thrown up out of a lake is seen through its surface rather than painted over it.

What throws them is decided the same way the sound is: on the client, from what it can already see.

| Speck             | Thrown by                                                          |
| ----------------- | ------------------------------------------------------------------ |
| Chips of a block  | That block breaking, in pieces of its own texture                   |
| Dust              | Sprinting, in pieces of whatever is underfoot                       |
| Droplets          | Going into water                                                    |
| Smoke             | A blast, which also holds the chips off while the terrain comes apart |
| Flame             | Every torch in sight, on a flicker of its own                       |

A chip is a randomly placed quarter of the broken block's cell rather than the whole of it, which is what makes
a shower read as pieces of what was broken instead of a cloud of the same picture repeated. Nothing needed a
texture adding: the flame is the top of the torch's own artwork, and the smoke is cobblestone held at a low
brightness, since the shader multiplies the sheet by the light it is given.

Torch flames are found by walking the light sources the chunks around the player already keep a list of — the
same list the lighting itself is driven from — so nothing has to be searched for.

![A line of torches down a grassy bank, some standing on the ground and some leaning off the earth face beside them, each with orange flame specks drifting up from its tip](Screenshots/sample-9.png)

## Mobs

Sheep graze by day and zombies come out after dark, both built as cuboid models wearing a skin sheet laid out the
way Minecraft lays one out. The mobs' sheets are drawn by `tools/make-mob-skins.py`, and a sheep wears two sets
of boxes: a shorn body, and a fleece a little larger over the top of it that its face looks out of.
Only the server runs their behaviour and physics; every client eases each mob towards the last position and
facing it was told about, the same way it does for other players.

![A cow and a sheep grazing on a terraced meadow below a village house, with an oak log held in the corner of the view](Screenshots/sample-6.png)

A limb is its own mesh and turns about its own joint. Nothing about walking is sent over the network: each client
works a stride out from how far it has seen the mob move, so the feet keep pace with the ground and settle when
it stops. An animal's legs move in diagonal pairs, and a zombie holds its arms out in front of it. A mob is lit by
the block its middle is in, with each side of it shaded by which way it faces, so one standing by a torch glows
and one in a cave does not. It is never let go completely black, or nobody would see a zombie coming at night.

Passive and hostile mobs are counted against caps of their own rather than one shared total. Sharing a cap
starves the animals out — a hostile mob follows the player and so never wanders far enough off to be despawned,
while an animal drifts away and is cleared. Hostile mobs left over from the night burn up a few seconds after
the sun finds them, wherever they are standing and whoever is watching.

A hostile mob is also held much further off a player than an animal is — twenty eight blocks against fourteen,
which is clear of the twenty four a zombie notices anybody at. That gap is load bearing rather than cosmetic.
By day every hostile attempt aims underground, so a shorter one had them appearing in the caves directly under
a player's feet, already within notice, and walking straight up out of them; a mob here hops any step a player
could, so a cave mouth is no obstacle at all. What that looked like from the surface was a fresh zombie in the
open every few seconds at noon — none of which had spawned in the daylight. Every one had walked into it, and
then had eight unhurried seconds before the sun was allowed to take it. Holding them back past the distance
they notice anybody means one that appears nearby starts out wandering its cave instead, and three seconds
rather than eight means the few that still climb out do not get to stroll about while they do it.

Zombies only appear in the dark. The server keeps no light map — those are built by the renderer on each client
— so the spawner works out where the daylight falls from the heightmap every chunk already carries: the sun
comes down each column that has nothing solid over it and then spreads out from where it lands, losing a step
for every block it travels sideways and every block it drops. Anything more than seven steps from the open sky
is dark, which is what tells a cave from the shade of a tree. Leaves do not count as something solid
for this, though the renderer draws them as opaque: under a canopy the ground can be eight or nine blocks
below the treetops, and taking that as a roof made the floor of every forest as dark as a cave. So by day they are confined to the caves, and at
night they have the run of the surface as well, apart from wherever a torch is burning.

![Zombies scattered across a dark meadow at night, one of them close to the camera](Screenshots/sample-3.png)

A zombie that catches up with somebody swings at them, once a second, for three of the twenty a player
carries — Minecraft's own figure on normal difficulty. Seven blows to kill somebody standing still, which is
long enough to notice and run and short enough that being cornered by three of them is the end of it. What the
blow costs is the world's to decide rather than the zombie's, which is what keeps a creative player
untouchable and a dead one back at the spawn without the zombie knowing about either.

### Punching them

A left click that finds a mob within arm's length hits it instead of breaking the block behind it. Which of
the two the click meant is settled on the client, by measuring both: the mob is only taken if its hitbox is
nearer along the eye line than whatever block is being looked at, so a punch never goes through a wall. Reach
here is Minecraft's three blocks rather than the forty this game gives a block, because something that is a
speck on the horizon is something to walk up to rather than something to hit from where you are standing.

Nothing else about the blow is decided there. The client sends only who it aimed at; the server checks the
distance again against a looser figure of its own — the position it holds for a player is a tenth of a second
old and the mob has moved since — decides what the blow was worth from the tool it was told the player is
holding, takes the health off, and broadcasts the result to everyone who can see it. That is the same shape as
placing and breaking: a client asks, and applies nothing until it is told.

| Mob    | Health | Punches | Diamond sword |
| ------ | ------ | ------- | ------------- |
| Sheep  | 8      | 8       | 2             |
| Pig    | 10     | 10      | 2             |
| Cow    | 10     | 10      | 2             |
| Zombie | 20     | 20      | 3             |
| Player | 20     | —       | —             |

A sword is the only tool that is not for anything else: no block names it, so it never speeds a break up and
never earns a drop. What it is for is this table. The digging tools are worth one less each in the order they
are worse shaped for it, which leaves a wooden shovel level with the fist it replaced — a tool is not always
better than no tool, and swinging a shovel at a zombie is the case where it is not.

A bare fist takes off one, which is what an empty hand does in the game these figures come from, so the mob
healths borrowed along with it come out at the number of blows they are supposed to.

A mob killed by a survival player leaves what `Mob.RollDrops` rolls for it: one to three raw beef from a cow,
the same of porkchop from a pig, a block of wool and a raw mutton or two from a sheep, and up to two rotten
flesh from a zombie, which sometimes leaves nothing. Lava, a fall or a creative player's blow kills without
paying out, for the same reason creative breaking leaves no blocks.

A blow leaves the mob alone for half a second, and that half second is also exactly how long it shows red for.
One figure serves both because the flash is then telling the player when the next punch will land rather than
merely that the last one did — and it is why a client is sent nothing but "this was hit", with the health
behind it kept on the server, where the only thing that reads it lives.

What the mob does about it is the difference between the two kinds. An animal has nothing to fight back with,
so it bolts: for three seconds it runs at twice its grazing pace, aimed away from whoever hit it and re-aimed
a little off that line each time, so it veers rather than running down a rail and is not simply walked after.
A zombie does the opposite. Being hit is not a reason to back off but a reason to know exactly who did it, so
it takes the attacker's id and keeps after that one player for ten seconds, further out than the distance it
would have noticed anybody at in the first place. Backing out of its sight is not enough to end that.

A death is broadcast as the last blow rather than as its own event, and the mob leaves by the ordinary despawn
the entity tracker sends a moment later. The hurt packet carries the one thing a despawn cannot say — that
the mob was killed and not merely walked out of range — which is the whole difference between a death cry and
a mob quietly ceasing to be tracked.

The sound set is Minecraft's, and it is not evenly stocked: a cow has recordings of being hurt but none of
dying, and neither the sheep nor the pig has any of being hurt at all. That is not a gap to fill, it is how
the game it came from sounds — a struck sheep bleats — so the ones with nothing of their own are pointed at
their ordinary call.

## Sound

Sounds are placed in the world: quieter the further off they are, weighted towards the ear they are on, and
dropped entirely past the distance anything can be heard from. Where the listener stands is the active camera
rather than the player, so the detached overhead camera hears the world from where it is actually looking at
it.

Almost all of it is decided on the client from what it can already see, so hardly any of it needed anything new
from the server. Footsteps come from watching things move rather than from being told about a step, which is
what lets another player's footfalls sound without a packet per stride. Every sound is drawn from a set of
interchangeable recordings and pitched slightly either side of where it was recorded, so a run across open
ground does not read as the same handful of clips looping.

| Sound             | When                                                  |
| ----------------- | ----------------------------------------------------- |
| Footsteps         | Anything walking, in the voice of the block underfoot  |
| Breaking, placing | A block changing, in that block's own material         |
| Splash, strokes   | Going into water, and swimming through it              |
| Animals, zombies  | Their own calls on a timer, and their own footfalls    |
| Hurt, death       | A mob being punched, and the blow that finishes it     |
| Fuse, explosion   | TNT being struck, and the blast at the end of it       |
| Hurt              | The player being hit, or landing from a height         |
| Pop               | A stack swept up off the ground                        |

A block says which of seven sets it belongs to — stone, grass, gravel, sand, wood, snow or cloth — rather than
carrying sounds of its own, since a dozen kinds of stone all break the same way. The greenery sounds like the
grass it grows out of; cloth is for the cactus, which gives under a blow rather than tearing.

Three of them cannot be worked out that way. Anything being hit is two: nothing about how a mob looks or moves
says a blow landed, and nothing about a player who has just been walked into by a zombie looks different from
one who has not, so the packets that report those are what the cries hang off. A stack being picked up is the
third, for the same reason — the item leaves the world on the server, and only the player who collected it is
told which of the several people standing around it that was.

The blast is the other, sent as an `Explosion` packet carrying where it went off. What a
client would otherwise see of it is the hundreds of separate block removals it leaves behind, which arrive one
at a time and are indistinguishable from somebody mining quickly. Those removals are then held silent for a
moment, so what is heard is the bang rather than the terrain it destroyed being taken apart block by block.

The set on disk is far larger than what is used, so only what is reachable is read; that takes about two thirds
of a second, which is done off the main thread so the window is not held up by it. A machine with no sound
device logs it once and runs silently rather than refusing to start.

## Releases

A build knows its own version: `Directory.Build.props` sets one for every project, `0.1.0-dev` between
releases, and the release workflow replaces it with the version in the tag. `GameVersion` reads it back from
the assembly for the title screen and the window title, so a screenshot in a bug report says which build it
came from.

Releases are only ever made from a tag. The workflow builds and tests the tagged commit before anything is
published, then publishes it twice — once leaning on an installed .NET 11 runtime, and once self contained
and compiled ahead of time for a quicker start — and runs the runtime asset check against both, because a
shader missing from a zip only shows itself as a crash on launch. Checksums go up beside the zips, and the
notes are that version's section of `CHANGELOG.md` followed by GitHub's own list of what was merged.

## Noise


Four generators live in `Minecraft.Core.Utilities.Noise`, all returning values in `[-1, 1]`, with `Noise01` for
the `[0, 1]` range that height maps usually want. The single octave fields are zero on the integer lattice, so
scale block coordinates down before sampling rather than feeding them in whole.

| Type                  | Use                                                             |
| --------------------- | --------------------------------------------------------------- |
| `Noise2DPerlin`       | Single octave 2D gradient noise                                  |
| `Noise2DPerlinOctave` | Fractal brownian motion over the above, for terrain height maps  |
| `Noise3DPerlin`       | Improved 3D Perlin noise, for caves and ore distribution         |
| `TerrainNoise`        | Ridges, terraces and distribution flattening built on the above  |

`TerrainNoise` is where the shapes that are not noise in themselves live. `Ridged01` folds a field about zero to
turn its smooth valleys into the creases a mountain range is built from, `Terrace01` cuts a range into plateaus
with an escarpment between them, and `Spread01` flattens the bell shaped distribution Perlin noise produces
into an even one — without which a climate map puts nearly the whole world into a single biome.

```csharp
using Minecraft.Core.Utilities.Noise;

// Reseed once at world creation so a seed always reproduces the same world.
Noise2DPerlin.Reseed(worldSeed);
Noise3DPerlin.Reseed(worldSeed);

// Terrain height: 4 octaves of 2D noise, remapped to a block height.
float height = Noise2DPerlinOctave.Noise01(blockX * 0.01f, blockZ * 0.01f, octaves: 4);
int surfaceY = (int)(height * 64) + 32;

// Caves: carve where the 3D field crosses a threshold.
bool isCave = Noise3DPerlin.Noise(blockX * 0.05f, blockY * 0.05f, blockZ * 0.05f) > 0.6f;
```

Both octave generators take `octaves`, `persistence` (amplitude falloff per octave), `lacunarity` (frequency
gain per octave) and a starting `frequency`. Lower the frequency for larger features.
