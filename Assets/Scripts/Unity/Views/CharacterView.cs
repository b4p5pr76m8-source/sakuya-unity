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
        public CharacterView(Transform parent, Shader shader)
        {
            board = new GameObject("Illustration"); board.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Illustration quad" };
            board.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = board.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            material = new Material(shader); renderer.sharedMaterial = material;
        }
        public void Hide() => board.SetActive(false);
        public void Show(ViewSpace space, Texture texture, Rect rect, float depth, bool flip = false,
            double radians = Config.Zero, double alpha = Config.One, Rect? clip = null, bool fixable = false, Color? tint = null, bool star = false, int sortingOrder = 0, bool unlit = false, bool outline = true)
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
            int layer = fixable ? LayerMask.NameToLayer(UnityConfig.FixableLayer) : Config.Zero;
            board.layer = layer < Config.Zero ? Config.Zero : layer;
            Vector2 center = visible.center;
            board.transform.SetPositionAndRotation(space.ToWorld(center.x, center.y, depth),
                space.Rotation * Quaternion.AngleAxis((float)(-radians * Config.HalfTurnDegrees / System.Math.PI), Vector3.forward));
            float w = space.PixelsToMeters(visible.width, depth) * (float)Config.Half;
            float h = space.PixelsToMeters(visible.height, depth) * (float)Config.Half;
            float u0 = (visible.xMin - rect.xMin) / rect.width, u1 = (visible.xMax - rect.xMin) / rect.width;
            if (flip) { u0 = Config.One - u0; u1 = Config.One - u1; }
            float v0 = Config.One - (visible.yMax - rect.yMin) / rect.height, v1 = Config.One - (visible.yMin - rect.yMin) / rect.height;
            material.SetFloat("_FxUnlit", unlit ? 1 : 0);
            material.SetFloat("_FixableOutline", fixable && outline ? 1 : 0);
            if (fixable && !star && outline)
            {
                float virtualPadding = TimeStopSettings.OutlinePixels * (float)Config.VirtualHeight / Mathf.Max(1,space.Camera.pixelHeight);
                float padding = space.PixelsToMeters(virtualPadding, depth);
                float du = (u1-u0) * padding / (w*2), dv = (v1-v0) * padding / (h*2);
                w += padding; h += padding; u0 -= du; u1 += du; v0 -= dv; v1 += dv;
            }
            mesh.Clear();
            mesh.vertices = new[] { new Vector3(-w,-h,0), new Vector3(-w,h,0), new Vector3(w,h,0), new Vector3(w,-h,0) };
            mesh.uv = new[] { new Vector2(u0,v0), new Vector2(u0,v1), new Vector2(u1,v1), new Vector2(u1,v0) };
            mesh.triangles = new[] { 0,1,2,0,2,3 };
            if (star)
            {
                int count = UnityConfig.StarPoints*(Config.One+Config.One);
                var vertices = new Vector3[count+Config.One]; var uv = new Vector2[vertices.Length]; var triangles = new int[count*3];
                for (int i = Config.Zero; i < count; i++)
                {
                    double a = Config.FullCircle*i/count + Config.FullCircle*Config.Half*Config.Half;
                    float radius = i % 2 == Config.Zero ? Config.One : (float)UnityConfig.StarInnerRadius;
                    vertices[i+Config.One] = new Vector3((float)System.Math.Cos(a)*w*radius,(float)System.Math.Sin(a)*h*radius,Config.Zero);
                    triangles[i*3] = Config.Zero; triangles[i*3+1] = i+Config.One; triangles[i*3+2] = (i+Config.One)%count+Config.One;
                }
                mesh.Clear(); mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles;
            }
            var colors=new Color[mesh.vertexCount]; for(int i=0;i<colors.Length;i++) colors[i]=Color.white; mesh.colors=colors;
            mesh.RecalculateBounds();
            material.mainTexture = texture; Color color = tint ?? Color.white; color.a *= (float)alpha; material.SetColor("_Color", color);
        }
        public void Dispose() { Object.Destroy(board); Object.Destroy(mesh); Object.Destroy(material); }
    }
}
