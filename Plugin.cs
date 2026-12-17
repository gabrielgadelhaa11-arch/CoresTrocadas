using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;

namespace CoresTrocadas
{
    [BepInPlugin("com.corestrocadas.mod", "Cores Trocadas", "1.1.0")]
    public class Plugin : BasePlugin
    {
        internal static BepInEx.Logging.ManualLogSource L;

        internal static void Info(string m) { if (L != null) L.LogInfo(m); }
        internal static void Aviso(string m) { if (L != null) L.LogWarning(m); }

        public override void Load()
        {
            L = Log;
            AddComponent<VigiaReuniao>();
            Log.LogInfo("Cores Trocadas carregado (sem gancho nativo)");
        }
    }

    // Olha todo frame se existe uma reunião. Quando uma começa (e você é o host),
    // embaralha as cores uma vez. As cores ficam até a próxima reunião.
    public class VigiaReuniao : MonoBehaviour
    {
        public VigiaReuniao(IntPtr ptr) : base(ptr) { }

        private static readonly System.Random Rng = new System.Random();
        private bool emReuniao = false;

        public void Update()
        {
            try
            {
                bool temReuniao = MeetingHud.Instance != null;

                if (temReuniao && !emReuniao)
                {
                    emReuniao = true;
                    TrocarCores();
                }
                else if (!temReuniao && emReuniao)
                {
                    emReuniao = false;
                }
            }
            catch (Exception e)
            {
                Plugin.Aviso("Erro no vigia: " + e.Message);
            }
        }

        private static void TrocarCores()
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

                Plugin.Info("Cores trocadas para " + jogadores.Count + " jogadores");
            }
            catch (Exception e)
            {
                Plugin.Aviso("Erro ao trocar cores: " + e);
            }
        }
    }
}
