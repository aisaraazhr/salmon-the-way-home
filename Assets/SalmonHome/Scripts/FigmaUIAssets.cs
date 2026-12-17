using UnityEngine;
using UnityEngine.UI;

namespace SalmonHome
{
    public static class FigmaUIAssets
    {
        static Sprite rounded;
        public static Sprite Rounded
        {
            get
            {
                if (rounded) return rounded;
                const int size=132; const float radius=64;
                var pixels=new Color32[size*size];
                for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                {
                    float dx=Mathf.Max(radius-x-.5f,x+.5f-(size-radius));
                    float dy=Mathf.Max(radius-y-.5f,y+.5f-(size-radius));
                    float distance=new Vector2(Mathf.Max(0,dx),Mathf.Max(0,dy)).magnitude-radius;
                    pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01(.5f-distance));
                }
                var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="RoundedUI",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                texture.SetPixels32(pixels);texture.Apply(false,true);
                rounded=UnityEngine.Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(64,64,64,64));
                rounded.name="RoundedUI";return rounded;
            }
        }
        public static UnityEngine.UI.Image Round(UnityEngine.UI.Image image,float radius)
        {
            image.sprite=Rounded; image.type=UnityEngine.UI.Image.Type.Sliced;
            image.pixelsPerUnitMultiplier=64/Mathf.Max(.5f,radius);return image;
        }
        public static Sprite Sprite(string name) => Resources.Load<Sprite>("UserUI/"+name);
        public static Material Silhouette => Resources.Load<Material>("UserUI/FishAlphaMask");
    }
}
