using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace CoresTrocadas
{
    [BepInPlugin(Id, Name, Version)]
    public class Plugin : BasePlugin
    {
        public const string Id = "com.corestrocadas.mod";
        public const string Name = "Cores Trocadas";
        public const string Version = "1.2.0";

        public static ManualLogSource Logger;

        public override void Load()
        {
            Logger = Log;
            new Harmony(Id).PatchAll();
            Log.LogInfo(Name + " " + Version + " carregado (host-only).");
        }
    }

    // Mesmo gancho do Loucur: roda todo frame no HudManager.
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    internal static class HudUpdatePatch
    {
        public static void Postfix()
        {
            Cores.Tick(Time.deltaTime);
        }
    }

    internal static class Cores
    {
        static readonly System.Random Rng = new System.Random();
        static bool reuniaoAntes;
        static float acc;

        static bool HostJogando()
        {
            var c = AmongUsClient.Instance;
            return c != null && c.AmHost && c.GameState == InnerNetClient.GameStates.Started
                   && ShipStatus.Instance != null && PlayerControl.LocalPlayer != null;
        }

        public static void Tick(float dt)
        {
            try
            {
                if (!HostJogando())
                {
                    reuniaoAntes = false;
                    return;
                }

                acc += dt;
                if (acc < 0.1f) return;
                acc = 0f;

                bool reuniao = MeetingHud.Instance != null;
                if (reuniao && !reuniaoAntes) TrocarCores();
                reuniaoAntes = reuniao;
            }
            catch (Exception e)
            {
                Plugin.Logger.LogWarning("Erro no Tick: " + e.Message);
            }
        }

        static void TrocarCores()
        {
            var jogadores = new List<PlayerControl>();
            foreach (var p in PlayerControl.AllPlayerControls)
            {
                if (p == null || p.Data == null || p.Data.Disconnected) continue;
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
                    byte tmp = novas[i];
                    novas[i] = novas[j];
                    novas[j] = tmp;
                }
                bool ok = true;
                for (int i = 0; i < novas.Count; i++)
                {
                    if (novas[i] == atuais[i]) { ok = false; break; }
                }
                if (ok) break;
            }

            for (int i = 0; i < jogadores.Count; i++)
                jogadores[i].RpcSetColor(novas[i]);

            // notificação que todos veem
            PlayerControl.LocalPlayer.RpcSendChat("Mod: Cores Trocadas");

            Plugin.Logger.LogInfo("Cores trocadas para " + jogadores.Count + " jogadores");
        }
    }
}
