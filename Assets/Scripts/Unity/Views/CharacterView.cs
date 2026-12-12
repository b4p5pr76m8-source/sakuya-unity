#nullable enable
using Sakuya.Game;
using UnityEngine;
using UnityEngine.Rendering;
namespace Sakuya.Unity
{
    // すべてのイラスト板の生成・配置・切り抜きはここに集約。
    public sealed class CharacterView : System.IDisposable
    {
        private readonly GameObject board;
        private readonly Mesh mesh;
        private readonly Material material;
        private readonly MeshRenderer renderer;
        private readonly Vector3[] quadVertices=new Vector3[4];
        private readonly Vector2[] quadUv=new Vector2[4];
        private static readonly int[] QuadIndices={0,1,2,0,2,3};
        private static readonly Color[] QuadColors={Color.white,Color.white,Color.white,Color.white};
        private readonly Vector3[] starVertices=new Vector3[UnityConfig.StarPoints*2+1];
        private readonly Vector2[] starUv=new Vector2[UnityConfig.StarPoints*2+1];
        private readonly int[] starIndices=new int[UnityConfig.StarPoints*6];
        private readonly Color[] starColors=new Color[UnityConfig.StarPoints*2+1];
        private bool geometryReady,wasStar;
        private float lastW,lastH,lastU0,lastU1,lastV0,lastV1;
        public CharacterView(Transform parent, Shader shader)
        {
            board = new GameObject("Illustration"); board.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Illustration quad" };
            mesh.MarkDynamic();
            for(int i=0;i<starColors.Length;i++) starColors[i]=Color.white;
            for(int i=0;i<UnityConfig.StarPoints*2;i++) { starIndices[i*3]=0;starIndices[i*3+1]=i+1;starIndices[i*3+2]=(i+1)%(UnityConfig.StarPoints*2)+1; }
            board.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = board.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            material = new Material(shader); renderer.sharedMaterial = material;
        }
        public void Hide() => board.SetActive(false);
        public void Show(ViewSpace space, Texture texture, Rect rect, float depth, bool flip = false,
            double radians = Config.Zero, double alpha = Config.One, Rect? clip = null, bool fixable = false, Color? tint = null, bool star = false, int sortingOrder = 0, bool unlit = false, bool outline = true, bool additive = false, bool soft = false, bool foreground = false)
        {
            Rect visible = rect;
            if (clip.HasValue)
            {
                Rect c = clip.Value;
                visible = Rect.MinMaxRect(Mathf.Max(rect.xMin, c.xMin), Mathf.Max(rect.yMin, c.yMin),
                    Mathf.Min(rect.xMax, c.xMax), Mathf.Min(rect.yMax, c.yMax));
            }
            if (visible.width <= Config.Zero || visible.height <= Config.Zero || alpha <= Config.Zero) { Hide(); return; }
            board.SetActive(true); board.name = texture.name; renderer.sortingOrder = sortingOrder;
            int layer = fixable || foreground ? LayerMask.NameToLayer(UnityConfig.FixableLayer) : Config.Zero;
            board.layer = layer < Config.Zero ? Config.Zero : layer;
            Vector2 center = visible.center;
            board.transform.SetPositionAndRotation(space.ToWorld(center.x, center.y, depth),
                space.Rotation * Quaternion.AngleAxis((float)(-radians * Config.HalfTurnDegrees / System.Math.PI), Vector3.forward));
            float w = space.PixelsToMeters(visible.width, depth) * (float)Config.Half;
            float h = space.PixelsToMeters(visible.height, depth) * (float)Config.Half;
            float u0 = (visible.xMin - rect.xMin) / rect.width, u1 = (visible.xMax - rect.xMin) / rect.width;
            if (flip) { u0 = Config.One - u0; u1 = Config.One - u1; }
            float v0 = Config.One - (visible.yMax - rect.yMin) / rect.height, v1 = Config.One - (visible.yMin - rect.yMin) / rect.height;
            material.SetFloat("_DstBlend",additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SoftDisc",soft ? 1 : 0);
            material.SetFloat("_RoomFit",texture.name.StartsWith("remilia-") || texture.name.StartsWith("fairy-") ? 1 : 0);
            material.SetColor("_BoardAmbient",UnityConfig.BoardAmbient);
            material.SetFloat("_FixableBoard",fixable ? 1 : 0);
            material.SetFloat("_FxUnlit", unlit ? 1 : 0);
            material.SetFloat("_FixableOutline", fixable && outline ? 1 : 0);
            if (fixable && !star && outline)
            {
                float virtualPadding = TimeStopSettings.OutlinePixels * (float)Config.VirtualHeight / Mathf.Max(1,space.Camera.pixelHeight);
                float padding = space.PixelsToMeters(virtualPadding, depth);
                float du = (u1-u0) * padding / (w*2), dv = (v1-v0) * padding / (h*2);
                w += padding; h += padding; u0 -= du; u1 += du; v0 -= dv; v1 += dv;
            }
            UpdateGeometry(w,h,u0,u1,v0,v1,star);
            material.mainTexture = texture; Color color = tint ?? Color.white; color.a *= (float)alpha; material.SetColor("_Color", color);
        }
        private void UpdateGeometry(float w,float h,float u0,float u1,float v0,float v1,bool star)
        {
            if(geometryReady && wasStar==star && lastW==w && lastH==h && lastU0==u0 && lastU1==u1 && lastV0==v0 && lastV1==v1) return;
            bool topologyChanged=!geometryReady || wasStar!=star;
            if(topologyChanged) mesh.Clear();
            if(star)
            {
                int count=UnityConfig.StarPoints*2;
                for(int i=0;i<count;i++)
                {
                    double a=Config.FullCircle*i/count+Config.FullCircle*Config.Half*Config.Half;
                    float r=i%2==0?1:(float)UnityConfig.StarInnerRadius;
                    starVertices[i+1]=new Vector3((float)System.Math.Cos(a)*w*r,(float)System.Math.Sin(a)*h*r,0);
                }
                mesh.vertices=starVertices;
                if(topologyChanged) { mesh.uv=starUv;mesh.triangles=starIndices;mesh.colors=starColors; }
            }
            else
            {
                quadVertices[0]=new Vector3(-w,-h,0);quadVertices[1]=new Vector3(-w,h,0);quadVertices[2]=new Vector3(w,h,0);quadVertices[3]=new Vector3(w,-h,0);
                quadUv[0]=new Vector2(u0,v0);quadUv[1]=new Vector2(u0,v1);quadUv[2]=new Vector2(u1,v1);quadUv[3]=new Vector2(u1,v0);
                mesh.vertices=quadVertices;mesh.uv=quadUv;
                if(topologyChanged) { mesh.triangles=QuadIndices;mesh.colors=QuadColors; }
            }
            mesh.RecalculateBounds();geometryReady=true;wasStar=star;
            lastW=w;lastH=h;lastU0=u0;lastU1=u1;lastV0=v0;lastV1=v1;
        }
        public void Dispose() { Object.Destroy(board); Object.Destroy(mesh); Object.Destroy(material); }
    }
}
