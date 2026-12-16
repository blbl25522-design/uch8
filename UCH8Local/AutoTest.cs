using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MorePlayers
{
    // Self-test, only active when the environment variable UCH8_AUTOTEST=1 is set.
    // Starts local play from the main menu, joins 8 local players on one controller,
    // logs the lobby state and saves screenshots to BepInEx/uch8_shots.
    public class AutoTest : MonoBehaviour
    {
        string shotDir;

        public static void StartIfEnabled()
        {
            if (Environment.GetEnvironmentVariable("UCH8_AUTOTEST") != "1")
            {
                return;
            }
            var go = new GameObject("UCH8AutoTest");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<AutoTest>();
        }

        void Start()
        {
            shotDir = Path.Combine(BepInEx.Paths.BepInExRootPath, "uch8_shots");
            Directory.CreateDirectory(shotDir);
            StartCoroutine(Run());
        }

        static string VersusScores()
        {
            var vc = FindObjectOfType<VersusControl>();
            if (vc == null) return "n/a";
            try { return string.Join(",", vc.Scores.Select(x => x.ToString()).ToArray()); }
            catch (Exception ex) { return "err " + ex.Message; }
        }

        static void Log(string s)
        {
            Debug.Log("[UCH8Test] " + s);
        }

        void Shot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, name + ".png"));
            Log("screenshot " + name);
        }

        IEnumerator Run()
        {
            Log("waiting for main menu");
            TabletMainMenuHome home = null;
            float t = 0f;
            while (home == null && t < 120f)
            {
                home = FindObjectOfType<TabletMainMenuHome>();
                if (home == null || home.mainMenuControl == null)
                {
                    home = null;
                    // title screen ("Player 1 Start"): join the keyboard as player 1, like pressing Enter
                    var mmc = FindObjectOfType<MainMenuControl>();
                    if (mmc != null && !mmc.Started && t >= 8f
                        && mmc.blackFade.State == UISplashScreen.STATE.HIDE && mmc.Splash.State == UISplashScreen.STATE.HIDE
                        && mmc.AudioSplash.State == UISplashScreen.STATE.HIDE && MainMenuControl.timeSinceLastDisabled > 1f)
                    {
                        var kb = Controller.allControllers.FirstOrDefault(c => c != null && c is KeyboardInput);
                        if (kb != null)
                        {
                            Log("title screen: joining keyboard as player 1");
                            mmc.JoinControllerToMainMenu(kb, true);
                        }
                    }
                    yield return new WaitForSecondsRealtime(1f);
                    t += 1f;
                    if (Mathf.Approximately(t % 10f, 0f)) Shot("wait_" + (int)t);
                }
            }
            if (home == null)
            {
                Log("FAIL main menu not found");
                Shot("fail_menu");
                yield break;
            }
            yield return new WaitForSecondsRealtime(3f);
            Shot("01_menu");
            Log("clicking Local");
            home.OnClickStartGame(null);

            LevelSelectController lsc = null;
            t = 0f;
            while ((lsc == null || LobbyManager.instance == null || !LobbyManager.instance.readyToAddPlayers) && t < 90f)
            {
                lsc = FindObjectOfType<LevelSelectController>();
                yield return new WaitForSecondsRealtime(1f);
                t += 1f;
            }
            if (lsc == null)
            {
                Log("FAIL lobby not reached");
                Shot("fail_lobby");
                yield break;
            }
            yield return new WaitForSecondsRealtime(4f);
            Shot("02_lobby");

            Controller ctrl = Controller.allControllers.FirstOrDefault(c => c != null && c is KeyboardInput)
                ?? Controller.allControllers.FirstOrDefault(c => c != null);
            Log("controllers: " + string.Join(", ", Controller.allControllers.Where(c => c != null).Select(c => c.GetType().Name).ToArray()));
            if (ctrl == null)
            {
                Log("FAIL no controller");
                yield break;
            }

            for (int i = 0; i < 8; i++)
            {
                int before = PlayerManager.GetInstance().NumPlayers;
                try
                {
                    lsc.TryAddLocalPlayer(ctrl);
                }
                catch (Exception ex)
                {
                    Log("EXC adding player " + (i + 1) + ": " + ex);
                }
                yield return new WaitForSecondsRealtime(2f);
                Log("join " + (i + 1) + ": players " + before + " -> " + PlayerManager.GetInstance().NumPlayers);
            }
            yield return new WaitForSecondsRealtime(4f);

            int slots = LobbyManager.instance.lobbySlots.Count(s => s != null);
            int lobbyPlayers = FindObjectsOfType<LobbyPlayer>().Length;
            int chars = FindObjectsOfType<Character>().Length;
            Log("RESULT localPlayers=" + PlayerManager.GetInstance().NumPlayers
                + " lobbySlots=" + slots + "/" + LobbyManager.instance.lobbySlots.Length
                + " lobbyPlayers=" + lobbyPlayers + " characters=" + chars
                + " maxPlayers=" + PlayerManager.maxPlayers + " GameSettings.MaxPlayers=" + GameSettings.GetInstance().MaxPlayers);
            foreach (var cur in FindObjectsOfType<Cursor>())
            {
                Log("cursor " + cur.name + " pos=" + cur.transform.position + " active=" + cur.isActiveAndEnabled);
            }
            for (int i = 0; i < lsc.CursorSpawnPoint.Length; i++)
            {
                Log("spawn " + i + " = " + (lsc.CursorSpawnPoint[i] != null ? lsc.CursorSpawnPoint[i].position.ToString() : "null"));
            }
            Shot("03_eight");
            yield return new WaitForSecondsRealtime(2f);

            // pick a different character for every lobby player
            var lobby = LobbyManager.instance.lobbySlots.OfType<LobbyPlayer>().Where(p => p != null).ToList();
            var free = FindObjectsOfType<Character>().Where(c => c != null && c.CharacterSprite != Character.Animals.NONE)
                .GroupBy(c => c.CharacterSprite).Select(g => g.First()).ToList();
            Log("characters available: " + string.Join(",", free.Select(c => c.CharacterSprite.ToString()).ToArray()));
            for (int i = 0; i < lobby.Count && i < free.Count; i++)
            {
                try
                {
                    // players 5-8 pick the same animals as 1-4, to check the colour halos on duplicates
                    int pick = Environment.GetEnvironmentVariable("UCH8_DUPES") == "1" ? i % 4 : i;
                    lobby[i].CallCmdRequestPickCharacter(free[pick].netId, free[pick].CharacterSprite);
                }
                catch (Exception ex)
                {
                    Log("EXC pick " + (i + 1) + ": " + ex);
                }
                yield return new WaitForSecondsRealtime(1.5f);
            }
            yield return new WaitForSecondsRealtime(3f);
            var cols = GameSettings.GetInstance().PlayerColors;
            try
            {
                var lscx = FindObjectOfType<LevelSelectController>();
                var par = lscx.PlayerJoinIndicators[0].transform.parent;
                var hlg = par.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                var prt = par as RectTransform;
                Log("join row: size=" + (prt ? prt.rect.size.ToString() : "-") + " spacing=" + (hlg ? hlg.spacing : -1) + " ctrlW=" + (hlg ? hlg.childControlWidth : false) + " forceW=" + (hlg ? hlg.childForceExpandWidth : false) + " pad=" + (hlg ? hlg.padding.ToString() : ""));
                for (int c = 0; c < par.childCount; c++)
                {
                    var ch = par.GetChild(c) as RectTransform;
                    var ji = ch.GetComponent<playerJoinIndicator>();
                    Log("  child " + c + " " + ch.name + " active=" + ch.gameObject.activeSelf + " pos=" + ch.anchoredPosition + " size=" + ch.rect.size + " scale=" + ch.localScale
                        + (ji ? " idx=" + System.Array.IndexOf(lscx.PlayerJoinIndicators, ji) + " choose=" + ji.ChooseCharacter.enabled + " pick=" + ji.PickLevel.enabled + " name=" + ji.AnimalName.enabled : ""));
                }
            }
            catch (Exception e) { Log("join row dump failed " + e); }
            Log("player colours: " + string.Join(" ", cols.Select(c => ColorUtility.ToHtmlStringRGB(c)).ToArray()));
            Log("picked: " + string.Join(",", lobby.Select(p => p.PickedAnimal.ToString()).ToArray()));
            Shot("04_picked");

            var portal = FindObjectsOfType<LevelPortal>().FirstOrDefault(p => !(p is CustomLevelPortal) && !p.Locked);
            if (portal == null)
            {
                Log("FAIL no unlocked portal");
                yield break;
            }
            Log("launching level via portal " + portal.name);
            try
            {
                lsc.LaunchLevel(portal);
            }
            catch (Exception ex)
            {
                Log("EXC launch: " + ex);
            }

            // play rounds: in every PLAY phase one player reaches the goal, the other 7 die,
            // so the score phase / scoreboard runs with 8 players
            int round = 0;
            int targetRounds = 4;
            string lastPhase = "";
            float elapsed = 0f;
            bool handled = false;
            while (round < targetRounds && elapsed < 600f)
            {
                yield return new WaitForSecondsRealtime(1f);
                elapsed += 1f;
                var gc = FindObjectOfType<GameControl>();
                string phase = gc != null ? gc.Phase.ToString() : "none";
                if (phase != lastPhase)
                {
                    Log("t=" + (int)elapsed + "s scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
                        + " gamePlayers=" + FindObjectsOfType<GamePlayer>().Length + " phase " + lastPhase + " -> " + phase
                        + " scores=" + string.Join(",", VersusScores()));
                    Shot("r" + round + "_" + phase);
                    if (phase != "PLAY")
                    {
                        handled = false;
                    }
                    lastPhase = phase;
                }
                if (phase == "PLAY" && !handled)
                {
                    yield return new WaitForSecondsRealtime(4f);
                    elapsed += 4f;
                    var live = FindObjectsOfType<Character>().Where(c => c != null && c.isActiveAndEnabled && !c.dead && !c.dying).ToList();
                    Log("round " + (round + 1) + ": " + live.Count + " live characters");
                    Shot("r" + round + "_play_live");
                    for (int i = 0; i < live.Count; i++)
                    {
                        try
                        {
                            if (i == round % live.Count)
                            {
                                live[i].succeeding = true; // walks into the goal state
                            }
                            else
                            {
                                live[i].KillCharacter("uch8test", false, 0, true);
                            }
                        }
                        catch (Exception ex)
                        {
                            Log("EXC round action: " + ex.Message);
                        }
                    }
                    handled = true;
                    round++;
                }
            }
            yield return new WaitForSecondsRealtime(15f);
            Shot("99_end");
            Log("RESULT rounds=" + round + " scores=" + string.Join(",", VersusScores()));
            Log("DONE");
        }
    }
}
