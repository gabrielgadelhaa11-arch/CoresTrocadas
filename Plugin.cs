using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace CoresTrocadas
{
    [BepInPlugin("com.corestrocadas.mod", "Cores Trocadas", "1.1.0")]
    public class Plugin : BasePlugin
    {
        internal static BepInEx.Logging.ManualLogSource L;

        internal static void Info(string m)
        {
            if (L != null) L.LogInfo(m);
        }

        internal static void Aviso(string m)
        {
            if (L != null) L.LogWarning(m);
        }

        private static readonly Random Rng = new Random();

        public override void Load()
        {
            L = Log;

            new Harmony("com.corestrocadas.mod").PatchAll();

            Log.LogInfo("Cores Trocadas carregado!");
        }

        internal static void TrocarCores()
        {
            try
            {
                if (AmongUsClient.Instance == null ||
                    !AmongUsClient.Instance.AmHost)
                    return;

                var jogadores = new List<PlayerControl>();

                foreach (var p in PlayerControl.AllPlayerControls)
                {
                    if (p != null && p.Data != null &&
                        !p.Data.Disconnected)
                    {
                        jogadores.Add(p);
                    }
                }

                if (jogadores.Count < 2) return;

                var atuais = new List<byte>();

                foreach (var p in jogadores)
                    atuais.Add((byte)p.Data.DefaultOutfit.ColorId);

                var novas = new List<byte>(atuais);

                bool encontrou = false;

                for (int t = 0; t < 50; t++)
                {
                    for (int i = novas.Count - 1; i > 0; i--)
                    {
                        int j = Rng.Next(i + 1);

                        byte tmp = novas[i];
                        novas[i] = novas[j];
                        novas[j] = tmp;
                    }

                    bool valido = true;

                    for (int i = 0; i < novas.Count; i++)
                    {
                        if (novas[i] == atuais[i])
                        {
                            valido = false;
                            break;
                        }
                    }

                    if (valido)
                    {
                        encontrou = true;
                        break;
                    }
                }

                if (!encontrou) return;

                for (int i = 0; i < jogadores.Count; i++)
                {
                    jogadores[i].RpcSetColor(novas[i]);
                }

                if (PlayerControl.LocalPlayer != null)
                {
                    PlayerControl.LocalPlayer.RpcSendChat(
                        "Mod: Cores Trocadas"
                    );
                }

                Info("Cores trocadas para " + jogadores.Count);
            }
            catch (Exception e)
            {
                Aviso("Erro ao trocar cores: " + e);
            }
        }
    }

    [HarmonyPatch(typeof(MeetingHud), "Start")]
    internal static class MeetingHudStartPatch
    {
        private static void Postfix()
        {
            Plugin.TrocarCores();
        }
    }
}
