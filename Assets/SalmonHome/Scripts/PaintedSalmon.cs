using UnityEngine;

namespace SalmonHome
{
    // Fixed UVs keep the original painting intact while only the tail flexes.
    public sealed class PaintedSalmon : MonoBehaviour
    {
        const int Columns = 40, Rows = 4;
        SpriteRenderer source;
        Mesh mesh;
        Material material;
        Transform skin;
        Vector3[] rest, deformed;
        Color32[] colors;
        float width, phase;
        Color lastColor;

        public void Initialize(SpriteRenderer visual)
        {
            source = visual;
            var sprite = visual.sprite;
            width = sprite.bounds.size.x;
            float height = sprite.bounds.size.y;
            var go = new GameObject("PaintedSalmonSkin");
            skin = go.transform; skin.SetParent(visual.transform, false);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sortingLayerID = visual.sortingLayerID; renderer.sortingOrder = visual.sortingOrder;
            material = new Material(visual.sharedMaterial) { name = "PaintedSalmonMaterial" };
            material.mainTexture = sprite.texture; renderer.sharedMaterial = material;
            rest = new Vector3[(Columns + 1) * (Rows + 1)];
            deformed = new Vector3[rest.Length]; colors = new Color32[rest.Length];
            var uv = new Vector2[rest.Length]; var triangles = new int[Columns * Rows * 6];
            Rect rect = sprite.textureRect;
            for (int y = 0; y <= Rows; y++)
                for (int x = 0; x <= Columns; x++)
                {
                    int i = y * (Columns + 1) + x;
                    float u = x / (float)Columns, v = y / (float)Rows;
                    rest[i] = new Vector3((u - .5f) * width, (v - .5f) * height);
                    uv[i] = new Vector2((rect.x + u * rect.width) / sprite.texture.width,
                        (rect.y + v * rect.height) / sprite.texture.height);
                    colors[i] = Color.white;
                }
            int index = 0;
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                {
                    int a = y * (Columns + 1) + x, b = a + Columns + 1;
                    triangles[index++] = a; triangles[index++] = b; triangles[index++] = a + 1;
                    triangles[index++] = a + 1; triangles[index++] = b; triangles[index++] = b + 1;
                }
            mesh = new Mesh { name = "PaintedSalmonTailMesh" }; mesh.MarkDynamic();
            mesh.vertices = rest; mesh.uv = uv; mesh.triangles = triangles; mesh.colors32 = colors;
            mesh.RecalculateBounds(); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            visual.enabled = false; lastColor = Color.white;
        }

        public void Animate(float speed, bool paused)
        {
            if (!mesh) return;
            if (!paused) phase += Time.unscaledDeltaTime * Mathf.Lerp(13, 23, Mathf.Clamp01(speed / 7.4f));
            for (int i = 0; i < rest.Length; i++)
            {
                var p = rest[i]; float u = p.x / width + .5f;
                // The final 68% (body, dorsal fin, head and jaw) never deform.
                float weight = Mathf.SmoothStep(0, 1, Mathf.Clamp01((.32f - u) / .32f));
                p.y += Mathf.Sin(phase - u * 5) * width * .04f * weight;
                p.x += (1 - Mathf.Cos(phase)) * width * .025f * weight;
                deformed[i] = p;
            }
            mesh.vertices = deformed; mesh.RecalculateBounds();
            skin.localScale = new Vector3(source.flipX ? -1 : 1, 1, 1);
            if (source.color != lastColor)
            {
                lastColor = source.color;
                for (int i = 0; i < colors.Length; i++) colors[i] = lastColor;
                mesh.colors32 = colors;
            }
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
            if (material) Destroy(material);
        }
    }
}
