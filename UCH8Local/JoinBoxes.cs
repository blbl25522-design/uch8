using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MorePlayers
{
    // Own "Press / Choose Character / Ready" box for players 5-8 in the treehouse.
    // The vanilla boxes sit in a HorizontalLayoutGroup (with two spacers), so the copies join
    // the same row and every box gets an equal share of the width.
    static class JoinBoxes
    {
        public static void Build(playerJoinIndicator[] boxes, int vanillaCount)
        {
            int total = boxes.Length;
            for (int i = vanillaCount; i < total; i++)
            {
                var src = boxes[i % vanillaCount];
                if (src == null)
                {
                    continue;
                }
                var go = Object.Instantiate(src.gameObject, src.transform.parent);
                go.name = "UCH8 JoinIndicator " + (i + 1);
                // a copied scene object would carry the same scene id and be spawned twice by UNET:
                // the copy stays a plain local object (it never has authority, so it never sends commands)
                var nid = go.GetComponent<NetworkIdentity>();
                if (nid != null)
                {
                    nid.ForceSceneId(0);
                }
                go.SetActive(true);
                boxes[i] = go.GetComponent<playerJoinIndicator>();
            }

            var row = boxes[0] != null ? boxes[0].transform.parent : null;
            if (row != null && row.GetComponent<JoinBoxRow>() == null)
            {
                var keeper = row.gameObject.AddComponent<JoinBoxRow>();
                keeper.boxes = boxes;
                keeper.vanillaCount = vanillaCount;
            }
        }
    }

    public class JoinBoxRow : MonoBehaviour
    {
        public playerJoinIndicator[] boxes;
        public int vanillaCount;

        void Start()
        {
            // spacers would push the 8 boxes off screen
            for (int c = 0; c < transform.childCount; c++)
            {
                var ch = transform.GetChild(c);
                if (ch.GetComponent<playerJoinIndicator>() == null)
                {
                    ch.gameObject.SetActive(false);
                }
            }
            float scale = Mathf.Clamp(MorePlayersMod.JoinBoxScale.Value, 0.4f, 1f);
            foreach (var b in boxes)
            {
                if (b == null)
                {
                    continue;
                }
                var le = b.GetComponent<LayoutElement>() ?? b.gameObject.AddComponent<LayoutElement>();
                le.minWidth = 0f;
                le.preferredWidth = 0f;
                le.flexibleWidth = 1f;
                b.transform.localScale = Vector3.one * scale;
            }
            var hlg = GetComponent<HorizontalLayoutGroup>();
            if (hlg != null)
            {
                hlg.childControlWidth = true;
                hlg.childForceExpandWidth = true;
            }
            LayoutRebuilder.MarkLayoutForRebuild(transform as RectTransform);
        }

        void Update()
        {
            if (boxes == null)
            {
                return;
            }
            // UNET keeps unspawned scene objects switched off; our local copies have no network spawn,
            // so follow the vanilla boxes instead
            bool on = boxes[0] != null && boxes[0].gameObject.activeSelf;
            for (int i = vanillaCount; i < boxes.Length; i++)
            {
                if (boxes[i] != null && boxes[i].gameObject.activeSelf != on)
                {
                    boxes[i].gameObject.SetActive(on);
                }
            }
        }
    }
}
