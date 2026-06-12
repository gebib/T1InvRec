Internal PT-1 demo assets only. Disposable. Never use commercially.

Ground diamonds are cropped from Kenney Dungeon Pack 2.3 (CC0, kenney.nl) dirt/stone tops, then recolored into grass / dirt / water variants.

Trees are scaled from the local `Pt1Assets` isometric tree set (plus a few palms/broadleafs from the isometric tiles pack). Black mattes keyed out.

RTS cursors are sliced from the Pt1 cursor atlas (metallic HUD set). Glyphs map to
select / move / attack / harvest / place / repair / sell / pan / deploy / invalid.

HUD tab emblems are original prototype placeholders (cyan/gunmetal military HUD), not Kenney art.

Weapon SFX: dry short pistol/chaingun cracks for infantry (Michel Baradari, CC BY 3.0). Tank/naval cannons use a pitched-down shotgun/black-powder boom, not the rifle crack. Kenney Digital Audio lasers/zaps (CC0) for beam/missile families.

Harvest SFX: synthesized dirt scoop (blade scrape + soil mass + grit). Audible digging, not a muffled rumble.

Unit sprites: original 32-dir prototype sheets (`{kind}_disposable_{idle|walk|attack}_32.png`, 96×80 cells). Runtime snaps to 16 or 8. Muzzle flashes are `fx_muzzle_*_disposable.png`. Placeholder, not production Blender renders.

Team color: units, buildings, placement ghosts, and sidebar cameos author uniforms / stripes / banners as magenta `(255,0,255)`. The engine `TeamColor` pass remaps those texels to the slot color (C&amp;C / OpenRA chroma-key). HUD cameos keep the magenta key and remap at runtime to the local player.

Buildings: prototype 3/4 isometric meshes (`hq_disposable.png` and the other structure stems), same magenta key.

Menu music: SRG774 Dark Sci-Fi Audio Pack `title` loop (CC0, OpenGameArt). Menus only; match still uses the golf-course bed.
