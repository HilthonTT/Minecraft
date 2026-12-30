# Tools

Programs used to author assets. Nothing here is built, referenced or shipped — the game only ever reads what
these produce, which is checked in under `src/Minecraft.Core/Resources/`.

| Tool                 | Produces                                                                    |
| -------------------- | --------------------------------------------------------------------------- |
| `runnable-hiero.jar` | `Resources/arial.fnt` and `Resources/arial.png`, the bitmap font the UI draws |
| `make-item-atlas.py`  | `Resources/items.png`, the tools, materials and food shown as items          |
| `make-mob-skins.py`   | `Resources/{zombie,pig,cow,sheep}.png`, the skins the mobs wear              |

## The Python scripts

Both need [Pillow](https://python-pillow.org/) and write straight over the sheets they produce, with the same
result every time:

```sh
python tools/make-item-atlas.py
python tools/make-mob-skins.py
```

The first redraws only the cells it knows about, so anything drawn into the item sheet by hand stays put.

## Hiero

[Hiero](https://libgdx.com/wiki/tools/hiero) rasterises a system font into a texture atlas and the `.fnt` file
that says where each glyph landed in it. Needs a Java runtime:

```sh
java -jar tools/runnable-hiero.jar
```

`FontRegistry` loads the pair at a fixed 512 by 512, so export at that size or the glyph coordinates in the
`.fnt` will not line up with the atlas beside it.
