# FPS game systems placeholders

Unity generates the prefabs in this folder when it imports `Editor/GameSystemsInstaller.cs`. It also adds `EnemyHealth` and battery drop support to the existing `Enemy` and `TVHead_enemy` prefabs. The installer creates `Scenes/GameSystemsSandbox_Linked.unity` without replacing your existing scenes. You can run it again from **Tools → Game Systems → Build Placeholder Prefabs**.

## Controls

- WASD: move; Space: jump; Left Ctrl: crouch; Left Shift: sprint
- E: interact; F: flashlight; Tab: inventory; Escape: pause
- Left mouse: fire; right mouse: scope; R: reload

Escape and Tab open one shared overlay with Inventory, Settings, and Main Menu pages. The settings page remaps the keyboard actions, and interaction text always reads the current Interact key. The HUD shows health, flashlight charge, ammo, reticle, and the current interaction prompt.

## Prefabs and gameplay

- `FPS_PlayerSystems`: graybox FPS capsule with camera, movement, health, inventory, flashlight, pistol, HUD, and interaction raycaster.
- `GameSessionManager`: new/resume menu, shared inventory/settings/pause pages, key rebinding, and checkpoint respawn.
- `Door_KeyLocked` and `KeyPickup`: door uses key ID `RoomKey`.
- `LinkedRoomDoorway`: place two, assign each other's Linked Doorway field, set each Arrival And View Anchor, then choose whether either door requires a key and projects the linked room.
- `Vent_ScrewdriverRequired` and `ScrewdriverPickup`: any vent can be opened after collecting the screwdriver.
- `BatteryPickup`: restores flashlight charge. Enemy health components have a battery drop chance.
- `RoomPreview_Portal`: renders a view through the portal using the player camera pose and its `DestinationViewAnchor` in the next room.
- `RoomTransition`: assign a destination Transform for same scene teleporting, or a scene name for a scene transition.
- `Checkpoint`: trigger that stores player position, health, keys, screwdriver, batteries, and scene.

Save data uses PlayerPrefs and only updates when the player enters a `Checkpoint` trigger. Opening vents disables their colliders while the cover animates. Door panels animate on a pivot, scope zoom eases, and paired doorways transform player position and view through the link without disabling the CharacterController. Add destination scenes to Build Settings for cross scene Resume. These are graybox foundations; art, animation, enemy tuning, and final UI styling can be added later.
