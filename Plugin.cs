using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace CoresTrocadas
{
    [BepInPlugin("com.corestrocadas.mod", "Cores Trocadas", "1.0.0")]
    public class Plugin : BasePlugin
    {
        internal static BepInEx.Logging.ManualLogSource L;
        internal static void Instance_Log(string m) { if (L != null) L.LogWarning(m); }

        public override void Load()
        {
            L = Log;
            new Harmony("com.corestrocadas.mod").PatchAll();
            Log.LogInfo("Cores Trocadas carregado");
        }
    }

    // A cada reunião (só o host executa), embaralha as cores dos jogadores.
    // As cores ficam assim depois da reunião, até a próxima.
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
    public static class TrocarCoresNaReuniao
    {
        private static readonly Random Rng = new Random();

        public static void Postfix(MeetingHud __instance)
        {
            try
            {
                if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;

                var jogadores = new List<PlayerControl>();
                foreach (var p in PlayerControl.AllPlayerControls)
                {
                    if (p != null && p.Data != null && !p.Data.Disconnected)
                        jogadores.Add(p);
                }
                if (jogadores.Count < 2) return;

                var atuais = new List<byte>();
                foreach (var p in jogadores)
                    atuais.Add((byte)p.Data.DefaultOutfit.ColorId);

                // embaralha até ninguém ficar com a mesma cor (máx. 50 tentativas)
                var novas = new List<byte>(atuais);
                for (int t = 0; t < 50; t++)
                {
                    for (int i = novas.Count - 1; i > 0; i--)
                    {
                        int j = Rng.Next(i + 1);
                        byte tmp = novas[i]; novas[i] = novas[j]; novas[j] = tmp;
                    }
                    bool ok = true;
                    for (int i = 0; i < novas.Count; i++)
                        if (novas[i] == atuais[i]) { ok = false; break; }
                    if (ok) break;
                }

                for (int i = 0; i < jogadores.Count; i++)
                    jogadores[i].RpcSetColor(novas[i]);

                // atualiza as cores na tela da reunião (host)
                try
                {
                    foreach (var area in __instance.playerStates)
                    {
                        var info = GameData.Instance.GetPlayerById(area.TargetPlayerId);
                        if (info != null) area.SetCosmetics(info);
                    }
                }
                catch (Exception e) { Plugin.Instance_Log("Refresh vote areas: " + e.Message); }

                // notificação que todos veem
                PlayerControl.LocalPlayer.RpcSendChat("Mod: Cores Trocadas");
            }
            catch (Exception e)
            {
                Plugin.Instance_Log("Erro: " + e);
            }
        }
    }
}
