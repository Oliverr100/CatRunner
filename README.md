<p align="center">
  <a href="https://oliverrr100.itch.io/cat-runner"><picture><source type="image/avif" srcset="https://github.com/Oliverr100/Oliverr100/raw/main/assets/card-cat-runner.avif"><img src="https://github.com/Oliverr100/Oliverr100/raw/main/assets/card-cat-runner.webp" alt="Cat Runner gameplay: a pixel-art cat in a hat jumps across platforms above the sea, collects coins, earns the Kitten paw stamp and ends on the results card." width="100%"></picture></a>
</p>

# Cat Runner

An addictive endless runner starring an adorable, hat-sporting cat. Keep running, stay on the platforms and chase the highest score, but the more coins you grab, the faster the enemies get. Made in Unity with C#.

**[Play it in your browser on itch.io](https://oliverrr100.itch.io/cat-runner)**

## How to play

- **Run:** A and D, or the left and right arrows
- **Jump:** Space
- **Start:** Enter or Space on the main menu
- **Pause:** Esc or P (settings are in the pause menu)
- **Retry:** R on the results card, or Esc for the main menu
- Grab coins for points. Every 3 coins the enemies get faster, and coin goals earn paw stamps (Kitten, Alley Cat, Top Cat, Cat Boss, Legend). Touching an enemy or an obstacle, running into a wall or falling off the platforms ends the run. Your high score is saved.

## How it works

- `LevelGenerator.cs` builds the level from chunks 45 units wide. It spawns new chunks ahead of the cat and removes the ones far behind, so the run never ends.
- `Movement.cs` handles running, grounded jumps, wall checks and the four ways to lose: enemy, obstacle, wall and fall.
- `EnemyMovement.cs` patrols platforms and turns around at edges, and `FlyingEnemyMovement.cs` drives the flying enemies.
- `GameManager.cs` keeps the score and the saved high score, and makes the enemies faster every 3 coins.
- `Scripts/Polish` adds game feel: camera shake through Cinemachine impulses, squash and stretch, particles, sound effects, score pops, floating text, scene fades, a moving sky and a slow-motion death.
- `Scripts/Polish/Final` builds the final UI from code when a scene loads: a settings panel (music, sound, screen shake), a READY 3-2-1 countdown, a speed meter, paw stamps, a pause menu and an animated results card. **Tools > Polish > Final UI > Turn ON / Turn OFF** switches it, and the original UI is kept.

## Built with

Unity 2022.3 LTS (2022.3.62f3), C#, Cinemachine, TextMesh Pro, the Nova UI framework (original UI) and a custom WebGL template. Art by ToffeeCraft (cats, furniture and UI), Spriteshift (ground tiles), Ansimuz (sky, CC0) and Gufiao Studios (flying enemy). Newer sound effects by Kenney (CC0), see `Assets/Polish/CREDITS.txt`.

## Open the project

Clone the repo, add the folder in Unity Hub and open it with Unity 2022.3.62f3. The newest build is on [itch.io](https://oliverrr100.itch.io/cat-runner).

---

More of my games are on my [GitHub profile](https://github.com/Oliverr100) and on [itch.io](https://oliverrr100.itch.io/).
