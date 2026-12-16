using HarmonyLib;
using UnityEngine;

namespace MorePlayers
{
    // Coloured outline + soft glow around every owned character, in that player's colour,
    // so two players on the same animal are still easy to tell apart.
    public class CharacterHalo : MonoBehaviour
    {
        static readonly Vector2[] Dirs =
        {
            new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1),
            new Vector2(0.71f, 0.71f), new Vector2(-0.71f, 0.71f), new Vector2(0.71f, -0.71f), new Vector2(-0.71f, -0.71f),
        };

        static Material haloMat;

        Character character;
        SpriteRenderer src;
        SpriteRenderer[] outline;
        SpriteRenderer[] glow;
        GameObject root;

        static Material HaloMaterial
        {
            get
            {
                if (haloMat == null)
                {
                    // renders the sprite's shape in a flat colour (alpha from the texture, rgb from the vertex colour)
                    var sh = Shader.Find("GUI/Text Shader") ?? Shader.Find("Sprites/Default");
                    haloMat = new Material(sh);
                    // GUI/Text draws with ZTest Always by default: respect depth like the character itself does,
                    // otherwise the halo shows through things that hide the character (lobby copies)
                    haloMat.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.LessEqual);
                }
                return haloMat;
            }
        }

        static readonly System.Collections.Generic.List<CharacterHalo> live = new System.Collections.Generic.List<CharacterHalo>();
        static bool hooked;

        // the game re-sorts characters late in the frame (after LateUpdate), so copy the order right before culling
        static void PreCull(Camera cam)
        {
            for (int i = 0; i < live.Count; i++)
            {
                var h = live[i];
                if (h != null && h.root != null && h.root.activeSelf && h.src != null)
                {
                    h.SyncOrder();
                }
            }
        }

        void SyncOrder()
        {
            int o = src.sortingOrder;
            int l = src.sortingLayerID;
            for (int i = 0; i < outline.Length; i++)
            {
                outline[i].sortingLayerID = l;
                outline[i].sortingOrder = o - 1;
                glow[i].sortingLayerID = l;
                glow[i].sortingOrder = o - 2;
            }
        }

        void OnEnable()
        {
            if (!live.Contains(this)) live.Add(this);
            if (!hooked)
            {
                Camera.onPreCull += PreCull;
                hooked = true;
            }
        }

        void OnDisable()
        {
            live.Remove(this);
        }

        void Start()
        {
            character = GetComponent<Character>();
            src = character != null ? character.sprite : null;
            if (src == null)
            {
                enabled = false;
                return;
            }
            root = new GameObject("UCH8 Halo");
            root.transform.SetParent(src.transform, false);
            root.layer = src.gameObject.layer;
            outline = Make(8, "o");
            glow = Make(8, "g");
            root.SetActive(false);
        }

        SpriteRenderer[] Make(int n, string tag)
        {
            var arr = new SpriteRenderer[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject(tag + i);
                go.transform.SetParent(root.transform, false);
                go.layer = src.gameObject.layer;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sharedMaterial = HaloMaterial;
                arr[i] = sr;
            }
            return arr;
        }

        static bool IsPlayerColour(Color c)
        {
            if (c.a < 0.1f)
            {
                return false;
            }
            // Color.white is what an unpicked character gets
            return !(c.r > 0.98f && c.g > 0.98f && c.b > 0.98f);
        }

        void LateUpdate()
        {
            if (root == null || src == null)
            {
                return;
            }
            Color pc = character.PlayerColor;
            bool show = MorePlayersMod.HaloEnabled.Value && IsPlayerColour(pc) && src.enabled && src.gameObject.activeInHierarchy
                && src.sprite != null && src.color.a > 0.05f && !character.dead
                // treehouse copies are kept invisible by the game; only characters in a match get a halo
                && character.AssociatedGamePlayer != null;
            if (root.activeSelf != show)
            {
                root.SetActive(show);
            }
            if (!show)
            {
                return;
            }
            Vector3 ls = src.transform.lossyScale;
            float sx = Mathf.Abs(ls.x) > 1e-4f ? Mathf.Abs(ls.x) : 1f;
            float sy = Mathf.Abs(ls.y) > 1e-4f ? Mathf.Abs(ls.y) : 1f;
            float w = MorePlayersMod.HaloWidth.Value;
            float alpha = src.color.a;
            bool own = MorePlayersMod.HaloMode.Value == 1;
            if (own)
            {
                // draw with the character's own material/property block, so whatever hides or lights
                // the character hides or lights the halo too
                src.GetPropertyBlock(mpb);
            }
            Set(outline, pc, alpha, w, sx, sy, -1, own);
            Set(glow, pc, alpha * 0.35f, w * 2.4f, sx, sy, -2, own);
        }

        readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

        void Set(SpriteRenderer[] arr, Color pc, float alpha, float dist, float sx, float sy, int orderOffset, bool own)
        {
            var c = new Color(pc.r, pc.g, pc.b, alpha);
            if (own)
            {
                // the game's sprite shader treats 0.5 grey as "no tint": push far past it to get a solid colour
                c = new Color(pc.r * 4f - 1.5f, pc.g * 4f - 1.5f, pc.b * 4f - 1.5f, alpha);
            }
            for (int i = 0; i < arr.Length; i++)
            {
                var sr = arr[i];
                sr.sprite = src.sprite;
                sr.flipX = src.flipX;
                sr.flipY = src.flipY;
                sr.color = c;
                sr.sortingLayerID = src.sortingLayerID;
                sr.sortingOrder = src.sortingOrder + orderOffset;
                if (own)
                {
                    if (sr.sharedMaterial != src.sharedMaterial)
                    {
                        sr.sharedMaterial = src.sharedMaterial;
                    }
                    sr.SetPropertyBlock(mpb);
                }
                sr.transform.localPosition = new Vector3(Dirs[i].x * dist / sx, Dirs[i].y * dist / sy, 0f);
            }
        }

        void OnDestroy()
        {
            if (root != null)
            {
                Destroy(root);
            }
        }
    }

    [HarmonyPatch(typeof(Character), nameof(Character.Awake))]
    static class CharacterHaloPatch
    {
        static void Postfix(Character __instance)
        {
            if (__instance.GetComponent<CharacterHalo>() == null)
            {
                __instance.gameObject.AddComponent<CharacterHalo>();
            }
        }
    }
}
