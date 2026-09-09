# Small rock v01 — CONCEPT ONLY

Reference: Assets/Sprite/Reisen.png, Player.prefab root sprite Reisen_0. Original sprite approximately 16×27 px, 100 PPU, player transform scale 2: reference display bounds 0.32×0.54 world units. Do not resize the player to fit props. Animation-specific visible bounds may differ.

Rock target: 24×16 logical pixels, displayed at 0.48×0.32 world units, matching the player's 0.02 world units per source pixel. This is a proposed small-cover size, not a verified collider or imported sprite.

Generated via built-in image_gen using the Reisen sheet as style reference. The output is a 1536×1024 enlarged concept, NOT a production 24×16 sprite. Generation and one background-extraction edit both produced RGB images with an opaque checkerboard. Alpha inspection failed. Saved outside Assets deliberately; no Unity import, scene replacement, player edits, collider edits, or in-game verification performed.

Next: approve the silhouette, then explicitly choose deterministic pixel cleanup/redrawing or another supported transparent-export workflow. Do not import the checkerboard concept as an asset.

## Generation prompt

Use case: stylized-concept
Asset type: a single static pixel-art small rock sprite, prototype for a top-down 2D bullet-hell game.
Reference image: attached Reisen.png is ONLY the pixel-density, small-scale chibi RPG rendering and viewing-angle reference. Do not redraw, modify or include the character. Produce ONLY ONE ROCK, not a sprite sheet or illustration.
Fixed scale design: existing character is roughly 16 pixels wide and 27 pixels tall, displayed in game at 0.32 x 0.54 world units. Match that pixel density. The rock's intended occupied logical pixel footprint is approximately 24 pixels wide x 16 pixels tall (0.48 x 0.32 world units). Show a clean nearest-neighbor enlarged preview of that very low-resolution sprite, with a regular uniform coarse pixel grid. A 32 x 32 logical transparent canvas with this 24 x 16 rock centered is the design target. Do NOT add fine subpixel detail.
Subject: one small squat solid irregular rounded forest stone, unmistakably a rock usable as cover. Broad stable bottom, slightly asymmetrical faceted top, 3 to 4 readable large planes. Muted cool gray stone, restrained olive-gray shade at base; 6 to 8 solid colors total, dark charcoal outline one logical pixel wide, gentle upper-left highlight. Slight overhead RPG viewpoint consistent with the supplied sprite, visible top and front face, not isometric. Compact silhouette, no piles, no scattered pebbles, no grass, no moss fringe, no ground patch.
Background: genuine alpha transparency, not a checkerboard drawn into the image, not a white or colored rectangle. Entire rock fully visible with clean transparent padding. No soft drop shadow, no glow, no gradients, no anti-aliasing, no painting, no 3D render, no photographic texture, no text, no labels, no dimension arrows, no UI, no characters. Prioritize readability at 24x16 logical pixels over detail.

## Follow-up edit

Preserve rock silhouette, size, position and colors; remove all checkerboard pixels to actual alpha=0, export RGBA PNG; keep flat solid pixel-art planes and no extra elements. This alpha-export attempt also failed inspection.
