FPS GAME SYSTEMS PLACEHOLDERS

Generated prefabs are graybox building blocks. GameSystemsSandbox_Linked.unity demonstrates linked doorways; the earlier GameSystemsSandbox.unity is preserved.

Use FPS_PlayerSystems for the included FPS controls, crouch, flashlight, hitscan pistol, health and inventory. Add GameSessionManager once to each playable scene. Escape opens a unified overlay; Tab opens inventory.

LEVEL BUILDING: Use Tools > Level Design > Create Encounter Volume to place a player-triggered enemy group. Adjust its trigger size, prefabs, initial count, local cap and radius in the Inspector. A scene-wide EnemyPopulationSettings component on GameSessionManager limits active enemies (default 12). Spider broods respect the same global and encounter caps. Use Tools > Level Design > Create 10x10 Graybox Room for a shell with a doorway and editable collision, or Create Room Marker for named room bounds; Validate Selected Scene reports unlinked doors and non-trigger encounter colliders. Select two LinkedRoomDoorway objects and use Auto Align Selected Door Pair to connect them and generate matched arrival anchors; then adjust anchors if your room geometry needs a different exit position.

Enemy_WallSpider is a surface-crawling placeholder with a capped brood and camera-face attack. Enemy_RotaryStalker is a humanoid phone enemy with elastic, telegraphed arm strikes. Swap meshes/materials and tune behaviors in the Inspector. These are prototype AI and need play-mode balancing.

For connected rooms, pair LinkedRoomDoorway prefabs; set keys, door motion and room preview options in the Inspector. Vent covers open and disable collisions. KeyPickup grants RoomKey; ScrewdriverPickup enables vents. BatteryPickup recharges flashlight. Checkpoints save when triggered.