using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace CoresTrocadas
{
    [BepInPlugin("com.corestrocadas.mod", "Cores Trocadas", "1.0.1")]
    public class Plugin : BasePlugin
    {
        internal static BepInEx.Logging.ManualLogSource L;

        internal static void Info(string m) { if (L != null) L.LogInfo(m); }
        internal static void Aviso(string m) { if (L != null) L.LogWarning(m); }

        public override void Load()
        {
            L = Log;
            new Harmony("com.corestrocadas.mod").PatchAll();
            Log.LogInfo("Cores Trocadas carregado");
        }
    }

    // A cada reunião (só o host executa), embaralha as cores dos jogadores.
    // As cores ficam assim depois da reunião, até a próxima.
    [HarmonyPatch]
    public static class TrocarCoresNaReuniao
    {
        private static readonly Random Rng = new Random();

        // Procura a classe da reunião pelo nome (sem depender dela na compilação)
        private static MethodBase Achar()
        {
            string[] nomes = { "MeetingHud", "MeetingHUD", "MeetingScreen" };
            foreach (var nome in nomes)
            {
                var t = AccessTools.TypeByName(nome);
                if (t == null) continue;
                var m = AccessTools.Method(t, "Start");
                if (m != null)
                {
                    Plugin.Info("Patch aplicado em " + t.FullName + ".Start");
                    return m;
                }
            }
            Plugin.Aviso("Classe da reunião não encontrada: mod desativado");
            return null;
        }

        [HarmonyPrepare]
        public static bool Prepare()
        {
            return Achar() != null;
        }

        [HarmonyTargetMethod]
        public static MethodBase TargetMethod()
        {
            return Achar();
        }

        [HarmonyPostfix]
        public static void Postfix()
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
            }
            catch (Exception e)
            {
                Plugin.Aviso("Erro: " + e);
            }
        }
    }
}
