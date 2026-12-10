# ARCANE RUSH — Unity Gaming Services setup

The multiplayer build uses Unity Authentication, Lobby and Relay. The Cloud Project ID is not a secret and must be linked to this Unity project before these services can initialize.

1. Open the project in Unity Hub using Unity 6000.3.0f1.
2. In the Editor, open Edit > Project Settings > Services.
3. Sign in with the Unity account that owns the Cloud project and link this project to that Cloud Project. Confirm that the Cloud Project ID is populated.
4. Open the linked project in Unity Dashboard.
5. Enable Authentication and allow Anonymous sign-in.
6. Enable Lobby and Relay for the same Cloud Project.
7. Rebuild and publish the game. All players must use the same game build.

The game now checks for a missing Cloud Project ID before initialization and logs the full inner-exception chain plus the Unity Services state. If the ID is present but initialization still fails, the status text and Player.log expose the underlying service/configuration error rather than only the generic ServicesInitializationException.
