using UnityEngine;

namespace SalmonHome
{
    public sealed class PaintedBackdrop : MonoBehaviour
    {
        SpriteRenderer sky, skyWash, forest;
        readonly Transform[] treeRows = new Transform[3];
        readonly float[] depth = { .18f, .38f, .62f };
        const float BankStart = -72, BankWidth = 18, SoilDepth = 3.9f, RootOverlap = .43f, BankTop = .18f;
        [System.Serializable]
        class BankProfile { public float pivotY; public float[] surface; }
        BankProfile bankProfile;
        Sprite bankSprite;

        public void Initialize()
        {
            sky = RiverWorld.Draw("PaintedDawnSky", Resources.Load<Sprite>("PaintedArt/Sky"), Vector2.zero,
                Vector2.one, -100, parent: transform);
            // A light neutral wash softens the warm sky without altering the source painting.
            skyWash = RiverWorld.Draw("QuietSkyWash", PaintedArt.Flat(), Vector2.zero,
                Vector2.one, -99, new Color(.64f, .72f, .76f, .3f), transform);
            var tree = Resources.Load<Sprite>("PaintedArt/Tree");
            if (tree) BuildTrees(tree);
            else
            {
                var trees = Resources.Load<Sprite>("PaintedArt/Forest");
                if (trees) forest = RiverWorld.Draw("PaintedForest", trees, Vector2.zero, Vector2.one, -60, parent: transform);
            }
        }

        void BuildTrees(Sprite tree)
        {
            bankSprite = PaintedArt.Get("Ground");
            var groundProfile = PaintedArt.GetProfile("Ground");
            if (bankSprite && groundProfile != null)
                bankProfile = new BankProfile { pivotY = groundProfile.pivot.y, surface = groundProfile.surface };
            else
            {
                bankSprite = Resources.Load<Sprite>("PaintedArt/Bank");
                var profile = Resources.Load<TextAsset>("PaintedArt/BankProfile");
                if (bankSprite && profile) bankProfile = JsonUtility.FromJson<BankProfile>(profile.text);
            }
            var rng = new System.Random(15423);
            float[] spacing = { 2.1f, 2.8f, 3.4f };
            float[] minHeight = { 3.6f, 4.8f, 5.5f };
            float[] heightRange = { 2.1f, 2.2f, 2.7f };
            Color[] tint = { new Color(.8f, .9f, .84f, .78f), new Color(.48f, .72f, .72f, .94f), new Color(.29f, .5f, .54f, 1) };
            for (int layer = 0; layer < treeRows.Length; layer++)
            {
                var root = new GameObject("IndividualTreeRow" + layer).transform;
                root.SetParent(transform, false); treeRows[layer] = root;
                if (bankProfile != null) BuildBank(root, layer);
                for (int i = 0; i < 100; i++)
                {
                    float x = (i - 14) * spacing[layer] + ((float)rng.NextDouble() - .5f) * spacing[layer] * .65f;
                    float height = minHeight[layer] + (float)rng.NextDouble() * heightRange[layer];
                    float scale = height / tree.bounds.size.y;
                    float width = .84f + (float)rng.NextDouble() * .3f;
                    float brightness = .9f + (float)rng.NextDouble() * .15f;
                    Color color = tint[layer] * brightness; color.a = tint[layer].a;
                    var sr = RiverWorld.Draw("PaintedTree", tree,
                        new Vector2(x, bankProfile != null ? BankHeight(x, layer) - RootOverlap : -.25f - layer * .3f), new Vector2(scale * width, scale),
                        -80 + layer * 10, color, root);
                    sr.flipX = rng.NextDouble() > .5;
                    sr.transform.localRotation = Quaternion.Euler(0, 0, ((float)rng.NextDouble() - .5f) * 3);
                }
            }
        }

        float BankHeight(float x, int layer)
        {
            float u = Mathf.Repeat(x - BankStart, BankWidth) / BankWidth;
            float sample = u * (bankProfile.surface.Length - 1);
            int left = Mathf.FloorToInt(sample), right = Mathf.Min(left + 1, bankProfile.surface.Length - 1);
            float top = Mathf.Lerp(bankProfile.surface[left], bankProfile.surface[right], sample - left);
            return BankTop - layer * .3f + (top - bankProfile.pivotY) * SoilDepth / bankProfile.pivotY;
        }

        void BuildBank(Transform root, int layer)
        {
            Color[] tint = { new Color(.86f, .92f, .84f), new Color(.72f, .86f, .84f), new Color(.62f, .8f, .82f) };
            if (bankSprite.name == "PaintedGround")
                tint = new[] { new Color(.72f, .82f, .76f), new Color(.6f, .74f, .74f), new Color(.5f, .67f, .72f) };
            float fullHeight = SoilDepth / bankProfile.pivotY;
            for (int tile = 0; tile < 24; tile++)
                RiverWorld.Draw("PaintedRootBank", bankSprite,
                    new Vector2(BankStart + (tile + .5f) * BankWidth, BankTop - layer * .3f),
                    new Vector2(BankWidth / bankSprite.bounds.size.x, fullHeight / bankSprite.bounds.size.y),
                    -79 + layer * 10, tint[layer], root);
        }

        public void Follow(Camera camera)
        {
            float height = camera.orthographicSize * 2, width = height * camera.aspect;
            var center = camera.transform.position; center.z = 0;
            // The sky fills the view while separate tree rows move at different depths.
            sky.transform.position = center;
            sky.transform.localScale = new Vector3(width / sky.sprite.bounds.size.x,
                height / sky.sprite.bounds.size.y, 1);
            skyWash.transform.position = center;
            skyWash.transform.localScale = new Vector3(width / skyWash.sprite.bounds.size.x,
                height / skyWash.sprite.bounds.size.y, 1);
            for (int layer = 0; layer < treeRows.Length; layer++)
                if (treeRows[layer]) treeRows[layer].position = new Vector3(center.x * (1 - depth[layer]), center.y - 1.3f, 0);
            if (forest)
            {
                forest.transform.position = center + new Vector3(-Mathf.Sin(center.x * .035f) * .65f, -.7f, 0);
                forest.transform.localScale = new Vector3((width + 2) / forest.sprite.bounds.size.x,
                    6.4f / forest.sprite.bounds.size.y, 1);
            }
        }
    }
}
