using UnityEngine;

namespace BlockPathRunner
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateGame()
        {
            if (Object.FindAnyObjectByType<BuildGameManager>() != null)
            {
                return;
            }

            var game = new GameObject("Block Path Runner");
            game.AddComponent<BuildGameManager>();
        }
    }
}
