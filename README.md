# OCB Way-Point Icons - 7 Days to Die (V3.4) Addon

Custom icons for map waypoints (extendable via xml). Multiplayer recipients
need the mod to display its custom icons and waypoint colors. Waypoints at the
same position have independent markers, though their map icons may overlap.

![In-Game Add Way-Point](Screens/in-game-add-waypoint.jpg)

![In-Game Colorized Way-Points](Screens/in-game-colorize.jpg)

This mod is not EAC (Easy Anti-Cheat) compatible, so turn it off!

[![GitHub CI Compile Status][4]][3]

## Download and Install

End-Users are encouraged to download my mods from [NexusMods][1].  
Every download there helps me to buy stuff for mod development.

Otherwise please use one of the [official releases][2] here.  
Only clone or download the repo if you know what you do!

## Changelog

### Version 0.6.0

- Update for 7 Days to Die V3.4, which changes the game code this mod relies on
- Keep the custom icon picker from changing other popup lists on the map
- Restore waypoint colors reliably after loading and after sharing waypoints
- Apply the game's text filter to saved waypoint names on map markers too
- Show the filtered waypoint name when you preview a shared waypoint invite
- Stop delayed text filtering from relabeling reused waypoint list entries
- Ignore the hidden color code when searching the waypoint list by its name
- Keep the waypoint popups and the color picker inside the visible screen
- Clear the selected invite whenever the waypoint invite list is refreshed
- Open the waypoint popups to the left side when close to the screen edge
- Keep the right waypoint selected when the waypoint list gets refreshed
- Refuse to accept an invite for a waypoint that you already have on the map
- Fix the waypoint search keeping some entries that do not match the search
- Prevent creating a second identical waypoint at the very same map position
- Give waypoints that share the same position their own separate map markers
- Fix the waypoint color picker selecting another color than the one clicked
- Release the old textures while dragging on the waypoint color hue bar
- Draw the waypoint color picker opaque, so the icons behind stay hidden

### Version 0.5.1

- Update for 7D2D V2.3 (b9)

### Version 0.5.0

- Update for 7D2D V2.0 (b295)

### Version 0.4.0

- First compatibility with V1.0 (exp)
- Fix small vanilla bug with colors
- Verified compatibility with V1 stable (b333)

### Version 0.3.0

- Update compatibility for 7D2D A21.0(b313)

### Version 0.2.0

- Add color picker to colorize text and icons
- Automated deployment and release packaging

### Version 0.1.0

- Initial version

## Icons licensed under CC-BY 3.0

- Car: https://thenounproject.com/icon/2389506/ (Vectors Point)
- Bus: https://thenounproject.com/icon/4493588/ (SHAHAREA)
- Moped: https://thenounproject.com/icon/3337522/ (Firza Alamsyah)
- Bicycle: https://thenounproject.com/icon/1067030/ (Nico Ilk)
- Motorcycle: https://thenounproject.com/icon/4046333/ (Iconiqu)

[1]: https://www.nexusmods.com/7daystodie/mods/1883
[2]: https://github.com/OCB7D2D/OcbWayPointIcons/releases
[3]: https://github.com/OCB7D2D/OcbWayPointIcons/actions/workflows/ci.yml
[4]: https://github.com/OCB7D2D/OcbWayPointIcons/actions/workflows/ci.yml/badge.svg
