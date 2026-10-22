# Scrubble With Friends: chameleon model spec (for the modeller)

Style: stylized cartoon, low-poly, bright flat colours. Big head and eyes, short limbs, curled tail. Readable from 15 m away
in a theater and from 1 m in the customization preview. PC target (GTX 1660 at 1080p, 60 fps, 8 players on screen).

## Delivery
- Format: FBX (preferred) or glTF 2.0, one file with mesh, skeleton and all animation clips. Metres, Y up, forward +Z, origin at the feet.
- Height about 1.0 m standing (the current placeholder is 1.0 m tall, 0.7 m wide). Collider is a capsule we add in Unity.
- Triangles: 8,000 to 15,000 for the body (8 of them can be on screen). One LOD is fine to start; an optional LOD1 at about 3,000 helps.
- Licence: tell us the licence/author in a text file next to the model. We do not ship anything without one.

## Materials (so the player colour picker works)
- `Body`: one material, flat/neutral light colour (we multiply it by the player's chosen 24-bit colour). Paint shading into vertex colours or a greyscale texture, not hue.
- `Eyes` (white and pupils), `Claws/Feet`, `Belly` (optional, a lighter second tint) and `Tongue`: separate materials, never tinted.
- Textures at most 1024x1024, power of two, PNG; one atlas is better than many.

## Skeleton
- Unity Humanoid-compatible if the pose allows, otherwise a generic rig with these bone names (clear, English, no spaces):
  `Root, Hips, Spine, Chest, Neck, Head, Jaw (optional), Eye_L, Eye_R (eyes may look around), Shoulder_L/R, UpperArm_L/R, LowerArm_L/R, Hand_L/R, UpperLeg_L/R, LowerLeg_L/R, Foot_L/R, Tail_01..Tail_05 (curled tail, used for secondary motion)`.
- Hands must be able to hold a baseball bat (one-handed or two-handed grip). Provide an empty `Hand_R_Hold` attachment bone.
- Attachment empties (position and rotation matter, scale 1): `Attach_Head_Top` (hats), `Attach_Head_Antenna` (antenna), `Attach_Face` (glasses/masks), `Attach_Back` (backpacks/wings). We have 4 accessories now (top hat, propeller cap, robot antenna, one more) and want more later.
- Eyes should be able to point independently or at least blink by a blendshape/scale on `Eye_L/R` (a `Blink` blendshape is a bonus).

## Animation clips (30 fps, names exact, loop where noted)
| Clip | Loop | Notes |
|---|---|---|
| `Idle` | yes | About 3 s, breathing, tail sway, an occasional eye roll |
| `Walk` | yes | Forward walk about 1.5 m/s, root motion in place |
| `Run` | yes | Sprint about 2.4 m/s (1.6x walk), leaning forward, root motion in place |
| `Turn` | no | Optional in-place turn |
| `Swing` | no | One-handed baseball swing, about 0.6 s, contact at about 0.3 s, a left-to-right arc |
| `Tumble` | no | Knocked sideways and falling over, about 0.8 s, ends lying down |
| `GetUp` | no | About 1 s from lying to standing |
| `Cough` | no | About 0.8 s, a doubled-over cough, readable in first person too |
| `Throw` | no | Overarm throw, about 0.5 s, release at about 0.25 s |
| `Cheer` | yes/no | Optional, for the winners' podium |

Optional: a ragdoll setup (we add the colliders/joints in Unity from your bone names), and first-person arms (a separate arms-only mesh with `Idle`, `Throw` and `Swing`).

## Checklist before sending
- [ ] Opens in Unity without errors, materials as listed, no missing textures
- [ ] Feet at y = 0, facing +Z, about 1 m tall
- [ ] All bone and clip names as above
- [ ] Triangle count and texture sizes within limits
- [ ] A licence note
