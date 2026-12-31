using System;
using System.IO;
using BepInEx;
using HarmonyLib;
using CloverPitAccess.Core;
using CloverPitAccess.Speech;
using UnityEngine;

namespace CloverPitAccess
{
    [BepInPlugin(Guid, "CloverPit Access", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "gomsen.cloverpit.access";
        public const string Version = "1.0.1";

        internal static Plugin Instance;
        internal static string Dir;
        internal static Harmony Harmony;

        private void Awake()
        {
#if DEV
            Core.DevPad.AtStart();
#endif
            Instance = this;
            Dir = Path.GetDirectoryName(Info.Location);
            ModConfig.Init(Config);
            Log.Init(Logger, Dir);
            Log.Info("CloverPit Access " + Version + " starting.");
            BuildCheck.Run();
            Loc.Init();
            Buffers.Init();
            Say.Init(Dir);
            Harmony = new Harmony(Guid);
            Patches.PatchRegistry.ApplyAll(Harmony);

            var go = new GameObject("CloverPitAccess");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<Controller>();
        }
    }

    /// <summary>Checks the game assembly against the build this mod was verified on, and says so if it differs.</summary>
    internal static class BuildCheck
    {
        // Assembly-CSharp.dll of Steam build 22785177 (Unity 6000.2.6f2).
        private const long KnownSize = 1278976;
        public static bool Known = true;

        public static void Run()
        {
            try
            {
                long size = new FileInfo(typeof(GameplayMaster).Assembly.Location).Length;
                Known = size == KnownSize && !ModConfig.DevUnknownBuild;
                Log.Info("Game assembly: " + size + " bytes" + (Known ? " (the verified build)." : " (NOT the verified build)."));
            }
            catch (Exception ex) { Log.Warn("Build check failed: " + ex.Message); }
        }
    }
}
