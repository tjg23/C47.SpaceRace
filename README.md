# Space Race (MonoGame 3D)

A simple 3D space racing game built with C# and the [MonoGame](https://monogame.net/) framework.

## Overview

This project demonstrates 3D game development concepts in MonoGame, including:
- 3D rendering with custom cameras, primitives, and skyboxes
- Physics integration (`PhysicsWorld`)
- Entities, courses, and racing mechanics (Ships and Rings)
- A custom lightweight utility library (`MGLib`) for core inputs and graphics features

## Project Structure

- `SpaceRace/` - The main game application containing the gameplay logic, 3D rendering, UI, and content.
- `MGLib/` - A reusable utility library handling core Monogame logic, inputs (Keyboard, Mouse, Gamepad), and 2D/3D graphics helpers.

## Getting Started

### Prerequisites

- [.NET 9.0 SDK](https://dotnet.microsoft.com/download)

### How to Run

Clone the repository and run the game using the .NET CLI:

```bash
cd SpaceRace
dotnet run
```

Alternatively, you can open the `1B+3D-Monogame.sln` file in Visual Studio, JetBrains Rider, or VS Code and run the `SpaceRace` project.

---
### Credits
Swordfish II by Jose Rosero [CC-BY] via Poly Pizza