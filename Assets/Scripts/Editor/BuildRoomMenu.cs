#nullable enable
using System;
using System.IO;
using Sakuya.Game;
using Sakuya.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
namespace Sakuya.Editor
{
    // ProBuilder は生成時だけ使い、保存する物は通常の MeshFilter / MeshRenderer。
    public static class BuildRoomMenu
    {
        [MenuItem("Tools/Sakuya/Build Room")]
        public static void Build()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Play Mode を終了してから実行してください。");
            if (EditorSceneManager.GetActiveScene().path != UnityConfig.ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                if (!File.Exists(UnityConfig.ScenePath)) throw new InvalidOperationException("先に Setup Scene を実行してください。");
                EditorSceneManager.OpenScene(UnityConfig.ScenePath);
            }
            var rig = Object.FindAnyObjectByType<RoomCameraRig>();
            if (rig == null) throw new InvalidOperationException("RoomCameraRig がありません。Setup Scene を実行してください。");
            BuildFor(rig);
            EditorSceneManager.SaveScene(rig.gameObject.scene);
        }
        public static void BuildFor(RoomCameraRig rig)
        {
            rig.Refresh();
            Folder(RoomSettings.Root); Folder(RoomSettings.Meshes); Folder(RoomSettings.Materials); Folder(RoomSettings.Root + "/Textures");
            Folder("Assets/Rendering");
            ConfigurePipelines();
            // 削除範囲は生成専用の Room 階層だけ。既存のカメラ・板には触れない。
            var scene = rig.gameObject.scene;
            foreach (var root in scene.GetRootGameObjects()) if (root.name == "Room") Object.DestroyImmediate(root);
            var rootObject = new GameObject("Room",typeof(RoomLighting));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(rootObject,scene);
            var builder = new Builder(rootObject.transform, rig.RoomCamera);
            builder.Create();
            rig.RoomCamera.allowHDR = true;
            var data = rig.RoomCamera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true; data.volumeLayerMask |= 1;
            rig.OverlayCamera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
        }
        // 元の共有 URP アセットを編集せず、各品質の部屋用コピーを使う。
        // Mobile の初期設定は追加ライトの影が無効なので、Light.shadows だけでは影が出ない。
        private static void ConfigurePipelines()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var qualities = settings.FindProperty("m_QualitySettings");
            for (int i = 0; i < qualities.arraySize; i++)
            {
                var entry = qualities.GetArrayElementAtIndex(i);
                var slot = entry.FindPropertyRelative("customRenderPipeline");
                var source = slot.objectReferenceValue as UniversalRenderPipelineAsset;
                if (source == null) source = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
                if (source == null) throw new InvalidOperationException("URP の品質設定が必要です。");
                string path = RoomSettings.Root + "/RoomPipeline-" + i + ".asset";
                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (pipeline == null) { pipeline = Object.Instantiate(source); AssetDatabase.CreateAsset(pipeline,path); }
                var serialized = new SerializedObject(pipeline);
                serialized.FindProperty("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.PerPixel;
                serialized.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
                serialized.FindProperty("m_AnyShadowsSupported").boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                pipeline.supportsHDR = true;
                pipeline.maxAdditionalLightsCount = RoomSettings.TotalLightCount;
                pipeline.additionalLightsShadowmapResolution = RoomSettings.ShadowResolution;
                pipeline.shadowDistance = RoomSettings.ShadowDistance;
                EditorUtility.SetDirty(pipeline); slot.objectReferenceValue = pipeline;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            TimeStopSetup.ConfigurePipelines();
        }
        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            Folder(Path.GetDirectoryName(path)!.Replace('\\','/'));
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path)!.Replace('\\','/'),Path.GetFileName(path));
        }
        private sealed class Builder
        {
            private readonly Transform root;
            private readonly Camera camera;
            private readonly ViewSpace space;
            private int meshIndex;
            private Material wall = null!, wood = null!, cloth = null!, velvet = null!, gold = null!, flame = null!;
            public Builder(Transform root, Camera camera) { this.root = root; this.camera = camera; space = new ViewSpace(camera); }
            private Material Mat(string name, Color color, float smoothness, float metallic = 0, float emission = 0, Texture? texture = null)
            {
                string path = RoomSettings.Materials + "/" + name + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path); }
                m.SetColor("_BaseColor",color); m.SetFloat("_Smoothness",smoothness); m.SetFloat("_Metallic",metallic);
                m.SetTexture("_BaseMap",texture); m.SetFloat("_Cull",(float)CullMode.Off);
                if (emission > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",color * emission); m.SetTexture("_EmissionMap",texture); }
                else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor",Color.black); m.SetTexture("_EmissionMap",null); }
                EditorUtility.SetDirty(m); return m;
            }
            public void Create()
            {
                wall = Mat("Red wallpaper",RoomSettings.Wallpaper,RoomSettings.MatteSmoothness);
                wood = Mat("Dark wood",RoomSettings.Wood,RoomSettings.WoodSmoothness);
                cloth = Mat("Ivory linen",RoomSettings.Cloth,RoomSettings.MatteSmoothness);
                velvet = Mat("Red velvet",RoomSettings.Velvet,RoomSettings.MatteSmoothness);
                gold = Mat("Antique gold",RoomSettings.Gold,RoomSettings.GoldSmoothness,RoomSettings.GoldMetallic,RoomSettings.GoldEmission);
                flame = Mat("Candle flame",RoomSettings.Candle,RoomSettings.MatteSmoothness,emission:RoomSettings.FlameEmission);
                Shell(); Table(); CandelabraStands(); Chair(); Cupboard(); Banner(); Lights(); Volume();
                foreach (string guid in AssetDatabase.FindAssets("t:Mesh",new[] {RoomSettings.Meshes}))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (int.TryParse(Path.GetFileNameWithoutExtension(path),out int number) && number >= meshIndex)
                        AssetDatabase.DeleteAsset(path);
                }
                RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = RoomSettings.Ambient;
                RenderSettings.skybox = null;
            }
            private Vector3 WallPoint(float x, float y, float inset = 0)
            {
                // 左右の浅い壁にレイを当てる。両側とも中央の奥壁に接する。
                Vector3 ray = space.ToWorld(x,y,1) - camera.transform.position;
                float side = x < RoomSettings.HeadX ? -1 : 1;
                float slope = RoomSettings.WallSlope * side;
                float t = (RoomSettings.Length - inset - camera.transform.position.z + slope * camera.transform.position.x) / (ray.z - slope * ray.x);
                return camera.transform.position + ray * t;
            }
            private GameObject Save(ProBuilderMesh pb, string name, Material material)
            {
                pb.ToMesh(); pb.Refresh();
                Mesh source = pb.GetComponent<MeshFilter>().sharedMesh;
                string path = RoomSettings.Meshes + "/" + meshIndex++.ToString("D3") + ".asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) { mesh = Object.Instantiate(source); AssetDatabase.CreateAsset(mesh,path); }
                else EditorUtility.CopySerialized(source,mesh);
                mesh.name = name; EditorUtility.SetDirty(mesh);
                var go = new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)); go.transform.SetParent(root,false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = material;
                Object.DestroyImmediate(pb.gameObject);
                go.isStatic = true;
                return go;
            }
            private GameObject Box(string name, Vector3 center, Vector3 size, Material material)
            {
                var go = Save(ShapeGenerator.GenerateCube(PivotLocation.Center,size),name,material); go.transform.position = center; return go;
            }
            private GameObject Quad(string name, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Material material)
            {
                var pb = ProBuilderMesh.Create(new[] { a,b,c,d },new[] { new Face(new[] {0,1,2,0,2,3}) });
                pb.faces[0].manualUV = true;
                pb.textures = new[] { Vector2.zero,Vector2.up,Vector2.one,Vector2.right };
                return Save(pb,name,material);
            }
            private GameObject Facade(string name, Rect r, Material material, float inset = 0)
                => Quad(name,WallPoint(r.xMin,r.yMax,inset),WallPoint(r.xMin,r.yMin,inset),WallPoint(r.xMax,r.yMin,inset),WallPoint(r.xMax,r.yMax,inset),material);
            private void Shell()
            {
                float w = RoomSettings.Width, l = RoomSettings.Length, h = RoomSettings.Height, t = RoomSettings.Thickness;
                var floor = Mat("Stone floor",RoomSettings.Floor,RoomSettings.WoodSmoothness);
                Box("Floor",new Vector3(0,-t/2,l/2),new Vector3(w,t,l),floor);
                Box("Ceiling",new Vector3(0,h,l/2),new Vector3(w,t,l),wood);
                Box("Left return wall",new Vector3(-w/2,h/2,l/2),new Vector3(t,h,l),wall);
                Box("Right return wall",new Vector3(w/2,h/2,l/2),new Vector3(t,h,l),wall);
                Rect r = RoomSettings.Window;
                // 本物の開口。穴を覆う壁は作らず四周だけ作る。
                Facade("Left wall outside window",Rect.MinMaxRect(0,0,r.xMin,(float)(float)Config.Layout.FloorY),wall);
                Facade("Wall above window",Rect.MinMaxRect(r.xMin,0,r.xMax,r.yMin),wall);
                Facade("Wall below window",Rect.MinMaxRect(r.xMin,r.yMax,r.xMax,(float)(float)Config.Layout.FloorY),wall);
                Facade("Left inner wall",Rect.MinMaxRect(r.xMax,0,RoomSettings.HeadX,(float)(float)Config.Layout.FloorY),wall);
                Facade("Right wall",Rect.MinMaxRect(RoomSettings.HeadX,0,(float)Config.VirtualWidth,(float)(float)Config.Layout.FloorY),wall);
                var sky = Mat("Night sky",Color.white,0,emission:1,texture:Sky());
                Facade("Night beyond opening",r,sky,-RoomSettings.Inset);
                Frame("Window",r,wood,RoomSettings.FramePixels,RoomSettings.Inset);
                foreach (float x in RoomSettings.MullionX) Facade("Window mullion",new Rect(x,r.y,RoomSettings.ShelfLipPixels,r.height),wood,RoomSettings.Inset);
                foreach (float y in RoomSettings.MullionY) Facade("Window transom",new Rect(r.x,y,r.width,RoomSettings.ShelfLipPixels),wood,RoomSettings.Inset);
                foreach (float x in RoomSettings.Pilasters)
                    Facade("Pilaster",new Rect(x,0,RoomSettings.PilasterPixels,(float)(float)Config.Layout.FloorY),wood,RoomSettings.Trim);
                for (int span = 1; span < RoomSettings.Pilasters.Length; span++)
                {
                    float left = RoomSettings.Pilasters[span-1]+RoomSettings.PilasterPixels/2;
                    float right = RoomSettings.Pilasters[span]+RoomSettings.PilasterPixels/2;
                    for (int i = 1; i < RoomSettings.ArchPath.Length; i++)
                    {
                        Vector2 a = RoomSettings.ArchPath[i-1], b = RoomSettings.ArchPath[i];
                        Bar("Upper wall arch",WallPoint(Mathf.Lerp(left,right,a.x),a.y,RoomSettings.Trim),
                            WallPoint(Mathf.Lerp(left,right,b.x),b.y,RoomSettings.Trim),RoomSettings.ArchThickness,wood);
                    }
                }
                // 羽目板はメートル基準。窓の下端より下に収まる高さ。
                for (int side = -1; side <= 1; side += 2)
                {
                    float x0 = side < 0 ? -w/2 : 0, x1 = side < 0 ? 0 : w/2;
                    Vector3 a = new Vector3(x0,0,l+RoomSettings.WallSlope*Mathf.Abs(x0)-RoomSettings.Inset);
                    Vector3 b = new Vector3(x1,0,l+RoomSettings.WallSlope*Mathf.Abs(x1)-RoomSettings.Inset);
                    Quad("Wood wainscot",a,a+Vector3.up*RoomSettings.PanelHeight,b+Vector3.up*RoomSettings.PanelHeight,b,wood);
                    Bar("Panel rail",a+Vector3.up*RoomSettings.PanelHeight,b+Vector3.up*RoomSettings.PanelHeight,RoomSettings.Trim,wood);
                }
                foreach (float z in RoomSettings.BeamZ)
                    Box("Ceiling beam",new Vector3(0,h-RoomSettings.BeamHeight/2,z),new Vector3(w,RoomSettings.BeamHeight,RoomSettings.BeamWidth),wood);
                foreach (float x in new[] {-w/4,w/4})
                    Box("Long ceiling beam",new Vector3(x,h-RoomSettings.BeamHeight/2,l/2),new Vector3(RoomSettings.BeamWidth,RoomSettings.BeamHeight,l),wood);
                Box("Red carpet",new Vector3(0,RoomSettings.Inset/2,(l+RoomSettings.CarpetFront)/2),new Vector3(RoomSettings.CarpetWidth,RoomSettings.Inset,l-RoomSettings.CarpetFront),velvet);
                foreach (float x in new[] {-RoomSettings.CarpetWidth/2,RoomSettings.CarpetWidth/2})
                    Box("Carpet gold edge",new Vector3(x,RoomSettings.Inset,(l+RoomSettings.CarpetFront)/2),new Vector3(RoomSettings.Trim,RoomSettings.Inset,l-RoomSettings.CarpetFront),gold);
            }
            private void Table()
            {
                float depth = RoomSettings.TableDepth(Config.TableBackY);
                Vector3 a = space.ToWorld(RoomSettings.TableLeft,Config.TableBackY,depth), b = space.ToWorld(RoomSettings.TableRight,Config.TableBackY,depth);
                float front = RoomSettings.TableFrontZ, back = a.z, width = b.x-a.x, cx = (a.x+b.x)/2;
                Box("Long dining table",new Vector3(cx,RoomSettings.TableHeight-RoomSettings.Thickness, (front+back)/2),new Vector3(width,RoomSettings.Thickness,back-front),wood);
                Box("White tablecloth",new Vector3(cx,RoomSettings.TableHeight-RoomSettings.Inset/2,(front+back)/2),new Vector3(width,RoomSettings.Inset,back-front),cloth);
                float runner = width * RoomSettings.RunnerFraction;
                Box("Crimson runner",new Vector3(cx,RoomSettings.TableHeight+RoomSettings.Inset/2,(front+back)/2),new Vector3(runner,RoomSettings.Inset,back-front),velvet);
                foreach (float x in new[] {cx-runner/2,cx+runner/2})
                    Box("Runner gold edging",new Vector3(x,RoomSettings.TableHeight+RoomSettings.Inset,(front+back)/2),new Vector3(width*RoomSettings.GoldBandFraction,RoomSettings.Inset,back-front),gold);
                // 帯の金刺繍。菱形の線の太さまで含めて天板の内側に収める。
                float motifExtent = RoomSettings.RunnerMotifLength + RoomSettings.RunnerMotifStroke/2;
                for (float z = front+Mathf.Max(RoomSettings.RunnerMotifSpacing,motifExtent); z < back-motifExtent; z += RoomSettings.RunnerMotifSpacing)
                {
                    float y = RoomSettings.TableHeight+RoomSettings.Inset*2;
                    Vector3 top = new Vector3(cx,y,z-RoomSettings.RunnerMotifLength), right = new Vector3(cx+runner*RoomSettings.RunnerMotifWidthFraction,y,z);
                    Vector3 bottom = new Vector3(cx,y,z+RoomSettings.RunnerMotifLength), left = new Vector3(cx-runner*RoomSettings.RunnerMotifWidthFraction,y,z);
                    Bar("Runner embroidery",top,right,RoomSettings.RunnerMotifStroke,gold); Bar("Runner embroidery",right,bottom,RoomSettings.RunnerMotifStroke,gold);
                    Bar("Runner embroidery",bottom,left,RoomSettings.RunnerMotifStroke,gold); Bar("Runner embroidery",left,top,RoomSettings.RunnerMotifStroke,gold);
                }
                var drop = Mat("Ivory linen drop",RoomSettings.Cloth,RoomSettings.MatteSmoothness,emission:RoomSettings.ClothEmission);
                float hem = RoomSettings.TableHeight-RoomSettings.ClothDrop;
                Box("Cloth front drop",new Vector3(cx,(RoomSettings.TableHeight+hem)/2,front),new Vector3(width,RoomSettings.ClothDrop,RoomSettings.Thickness),drop);
                Box("Cloth front gold hem",new Vector3(cx,hem+RoomSettings.ClothHemHeight/2,front),new Vector3(width+RoomSettings.Thickness,RoomSettings.ClothHemHeight,RoomSettings.Thickness+RoomSettings.ClothHemHeight),gold);
                foreach (float x in new[] {a.x,b.x})
                {
                    Box("Cloth side drop",new Vector3(x,(RoomSettings.TableHeight+hem)/2,(front+back)/2),new Vector3(RoomSettings.Thickness,RoomSettings.ClothDrop,back-front),drop);
                    Box("Cloth side gold hem",new Vector3(x,hem+RoomSettings.ClothHemHeight/2,(front+back)/2),new Vector3(RoomSettings.Thickness+RoomSettings.ClothHemHeight,RoomSettings.ClothHemHeight,back-front),gold);
                }
                float legTop = RoomSettings.TableHeight-RoomSettings.Thickness;
                foreach (float x in new[] {a.x+RoomSettings.TableLegInset,b.x-RoomSettings.TableLegInset})
                    foreach (float z in new[] {front+RoomSettings.TableLegInset,back-RoomSettings.TableLegInset})
                        Box("Table wood leg",new Vector3(x,(RoomSettings.Inset+legTop)/2,z),new Vector3(RoomSettings.TableLegWidth,legTop-RoomSettings.Inset,RoomSettings.TableLegWidth),wood);
                // 絨毯のすぐ上。通常の深度判定で天板・脚を透かして影を描かない。
                string shadowPath = RoomSettings.Materials+"/Table soft shadow.mat";
                var shadow = AssetDatabase.LoadAssetAtPath<Material>(shadowPath);
                if (shadow == null) { shadow = new Material(Shader.Find(UnityConfig.ShaderName)); AssetDatabase.CreateAsset(shadow,shadowPath); }
                shadow.SetColor("_Color",new Color(0,0,0,RoomSettings.TableShadowAlpha));
                shadow.SetFloat("_SoftDisc",1); shadow.SetFloat("_FxUnlit",1);
                shadow.SetFloat("_ZTest",(float)CompareFunction.LessEqual);
                shadow.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                EditorUtility.SetDirty(shadow);
                float sy = RoomSettings.TableShadowHeight;
                var shade = Quad("Table soft floor shadow",new Vector3(a.x,sy,front),new Vector3(a.x,sy,back),new Vector3(b.x,sy,back),new Vector3(b.x,sy,front),shadow);
                shade.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            private void CandelabraStands()
            {
                Vector3 left = space.ToWorld(RoomSettings.TableLeft,Config.TableBackY,RoomSettings.TableDepth(Config.TableBackY));
                Vector3 right = space.ToWorld(RoomSettings.TableRight,Config.TableBackY,RoomSettings.TableDepth(Config.TableBackY));
                foreach (var placement in Config.Candelabra.Placements)
                {
                    // まず既存の板の足元で、天板上かどうかを判定する。
                    Vector3 top = space.ToWorld(placement.X,placement.Y,RoomSettings.TableDepth(placement.Y));
                    if (top.x >= left.x && top.x <= right.x && top.z >= RoomSettings.TableFrontZ && top.z <= left.z) continue;
                    // 上端を足元の画面点に合わせたまま、床の接地点が見える奥行きへ。
                    top = space.ToWorld(placement.X,placement.Y,RoomSettings.CandelabraStandDepth(placement.Y));
                    float floor = RoomSettings.Inset;
                    float columnBottom = floor+RoomSettings.StandBaseHeight;
                    float columnTop = top.y-RoomSettings.StandCapHeight;
                    Box("Candelabra stand base",new Vector3(top.x,floor+RoomSettings.StandBaseHeight/2,top.z),new Vector3(RoomSettings.StandBaseWidth,RoomSettings.StandBaseHeight,RoomSettings.StandBaseWidth),gold);
                    Box("Candelabra stand column",new Vector3(top.x,(columnTop+columnBottom)/2,top.z),new Vector3(RoomSettings.StandColumnWidth,columnTop-columnBottom,RoomSettings.StandColumnWidth),gold);
                    Box("Candelabra stand cap",top-Vector3.up*RoomSettings.StandCapHeight/2,new Vector3(RoomSettings.StandCapWidth,RoomSettings.StandCapHeight,RoomSettings.StandCapWidth),gold);
                }
            }
            private void Chair()
            {
                Rect r = RoomSettings.Chair;
                Vector3 a = space.ToWorld(r.xMin,r.yMax,RoomSettings.ChairDepth), b = space.ToWorld(r.xMax,r.yMin,RoomSettings.ChairDepth);
                Box("High velvet chair",(a+b)/2,new Vector3(b.x-a.x,b.y-a.y,RoomSettings.Thickness),velvet);
                FrameAtDepth("Chair gold frame",r,gold,RoomSettings.ChairDepth);
                Vector3 seat = space.ToWorld(r.center.x,r.yMax,RoomSettings.ChairDepth);
                Box("Velvet seat",seat,new Vector3(b.x-a.x,RoomSettings.Thickness,RoomSettings.ChairSeatDepth),velvet);
                foreach (float x in new[] {a.x,b.x})
                    Bar("Chair curved arm",new Vector3(x,seat.y,seat.z-RoomSettings.ChairSeatDepth),new Vector3(x,seat.y+RoomSettings.ChairArmHeight,seat.z),RoomSettings.Trim,gold);
            }
            private void Cupboard()
            {
                Rect r = Rect.MinMaxRect(RoomSettings.ShelfLeft,RoomSettings.ShelfTop,RoomSettings.ShelfRight,RoomSettings.ShelfBottom);
                Facade("Cupboard recessed back",r,wood,RoomSettings.Inset);
                Frame("Cupboard wood frame",r,wood,RoomSettings.ShelfWoodFramePixels,RoomSettings.ShelfProjection-RoomSettings.Inset);
                Frame("Cupboard gold frame",r,gold,RoomSettings.FramePixels,RoomSettings.ShelfProjection);
                foreach (float x in new[] {r.xMin,r.xMax})
                {
                    Vector3 a = WallPoint(x,r.yMin,RoomSettings.Inset), b = WallPoint(x,r.yMax,RoomSettings.Inset);
                    Quad("Cupboard side",a,b,b-Vector3.forward*RoomSettings.ShelfProjection,a-Vector3.forward*RoomSettings.ShelfProjection,wood);
                }
                foreach (float y in RoomSettings.ShelfLevels)
                {
                    Vector3 a = WallPoint(r.xMin,y,RoomSettings.ShelfProjection), b = WallPoint(r.xMax,y,RoomSettings.ShelfProjection);
                    Vector3 depth = Vector3.forward*(RoomSettings.ShelfProjection-RoomSettings.Inset);
                    // 手前を皿の下端に固定し、上面の法線を上へ向ける。
                    Quad("Cupboard shelf",a,b,b+depth,a+depth,wood);
                    Facade("Shelf wood edge",new Rect(r.x,y,r.width,RoomSettings.ShelfLipPixels*2),wood,RoomSettings.ShelfProjection-RoomSettings.Inset);
                    Facade("Shelf gold lip",new Rect(r.x,y,r.width,RoomSettings.ShelfLipPixels),gold,RoomSettings.ShelfProjection);
                }
                Facade("Cupboard crown body",RoomSettings.ShelfCrown,gold,RoomSettings.ShelfCrownInset);
                foreach (float side in new[] {-1f,1f})
                {
                    Vector2[] wing = RoomSettings.ShelfBatWing;
                    for (int i = 1; i < wing.Length-1; i++)
                    {
                        Vector3 a = WallPoint(r.center.x+side*(wing[0].x-r.center.x),wing[0].y,RoomSettings.ShelfCrownInset);
                        Vector3 b = WallPoint(r.center.x+side*(wing[i].x-r.center.x),wing[i].y,RoomSettings.ShelfCrownInset);
                        Vector3 c = WallPoint(r.center.x+side*(wing[i+1].x-r.center.x),wing[i+1].y,RoomSettings.ShelfCrownInset);
                        // 両翼とも正面向き。三角形は Quad の最後の辺を縮めて作る。
                        if (side < 0) Quad("Cupboard bat wing",a,b,c,a,gold);
                        else Quad("Cupboard bat wing",a,c,b,a,gold);
                    }
                }
            }
            private void Frame(string name, Rect r, Material material, float pixels, float inset)
            {
                Facade(name+" left",new Rect(r.xMin-pixels,r.yMin,pixels,r.height),material,inset);
                Facade(name+" right",new Rect(r.xMax,r.yMin,pixels,r.height),material,inset);
                Facade(name+" top",new Rect(r.xMin-pixels,r.yMin-pixels,r.width+pixels*2,pixels),material,inset);
                Facade(name+" bottom",new Rect(r.xMin-pixels,r.yMax,r.width+pixels*2,pixels),material,inset);
            }
            private void FrameAtDepth(string name, Rect r, Material material, float depth)
            {
                Vector3 a = space.ToWorld(r.xMin,r.yMax,depth), b = space.ToWorld(r.xMin,r.yMin,depth), c = space.ToWorld(r.xMax,r.yMin,depth), d = space.ToWorld(r.xMax,r.yMax,depth);
                Bar(name,a,b,RoomSettings.Trim,material); Bar(name,b,c,RoomSettings.Trim,material); Bar(name,c,d,RoomSettings.Trim,material); Bar(name,d,a,RoomSettings.Trim,material);
            }
            private GameObject Bar(string name, Vector3 a, Vector3 b, float thickness, Material material)
            {
                var go = Box(name,(a+b)/2,new Vector3(thickness,thickness,Vector3.Distance(a,b)),material);
                go.transform.rotation = Quaternion.LookRotation(b-a); return go;
            }
            private void Banner()
            {
                // room.jpg 自体は残す。生成済み二次創作の垂れ幕だけを抜き出す。
                var source = new Texture2D(2,2); source.LoadImage(File.ReadAllBytes(UnityConfig.ArtRoot+"Room/room.jpg"));
                Rect crop = RoomSettings.BannerCrop;
                int x = Mathf.RoundToInt(crop.x*source.width), y = Mathf.RoundToInt((1-crop.yMax)*source.height);
                int w = Mathf.RoundToInt(crop.width*source.width), h = Mathf.RoundToInt(crop.height*source.height);
                var tile = new Texture2D(w,h); tile.SetPixels(source.GetPixels(x,y,w,h)); tile.Apply();
                var texture = WriteTexture("Bat banner",tile); Object.DestroyImmediate(source); Object.DestroyImmediate(tile);
                Facade("Bat hanging banner",RoomSettings.Banner,Mat("Bat banner",Color.white,RoomSettings.MatteSmoothness,texture:texture),RoomSettings.Trim);
                Frame("Banner gold border",RoomSettings.Banner,gold,RoomSettings.ShelfLipPixels,RoomSettings.Trim);
            }
            private Texture2D Sky()
            {
                var t = new Texture2D(RoomSettings.SkySize,RoomSettings.SkySize);
                for (int y = 0; y < t.height; y++) for (int x = 0; x < t.width; x++)
                    t.SetPixel(x,y,Color.Lerp(RoomSettings.NightBottom,RoomSettings.NightTop,(float)y/(t.height-1)));
                t.Apply(); var result = WriteTexture("Night gradient",t); Object.DestroyImmediate(t); return result;
            }
            private static Texture2D WriteTexture(string name, Texture2D texture)
            {
                string path = RoomSettings.Root+"/Textures/"+name+".png";
                File.WriteAllBytes(path,texture.EncodeToPNG()); AssetDatabase.ImportAsset(path);
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            private void Lights()
            {
                int index = 0;
                foreach (Vector2 position in RoomSettings.Sconces)
                {
                    Vector3 p = WallPoint(position.x,position.y,RoomSettings.LightOffset);
                    Box("Sconce backplate",p+Vector3.forward*RoomSettings.LightOffset,new Vector3(RoomSettings.Trim,RoomSettings.ArmSpan,RoomSettings.Trim),gold);
                    Bar("Sconce arm",p-Vector3.right*RoomSettings.ArmSpan/2,p+Vector3.right*RoomSettings.ArmSpan/2,RoomSettings.ArmWidth,gold);
                    var flames = new Transform[2];
                    for (int i = 0; i < flames.Length; i++)
                    {
                        Vector3 q = p+Vector3.right*(i-.5f)*RoomSettings.ArmSpan;
                        Box("Wax candle",q,new Vector3(RoomSettings.CandleWidth,RoomSettings.CandleHeight,RoomSettings.CandleWidth),cloth);
                        q += Vector3.up*(RoomSettings.CandleHeight+RoomSettings.FlameHeight)/2;
                        var f = Quad("Flame",new Vector3(-RoomSettings.FlameWidth/2,-RoomSettings.FlameHeight/2,0),new Vector3(0,RoomSettings.FlameHeight/2,0),new Vector3(RoomSettings.FlameWidth/2,-RoomSettings.FlameHeight/2,0),new Vector3(-RoomSettings.FlameWidth/2,-RoomSettings.FlameHeight/2,0),flame);
                        f.isStatic = false; f.transform.SetPositionAndRotation(q,camera.transform.rotation); flames[i] = f.transform;
                    }
                    Vector3 lightPosition = WallPoint(position.x,position.y,RoomSettings.WallLightInset)+Vector3.up*RoomSettings.CandleHeight;
                    CandleLight("Wall candle light",lightPosition,RoomSettings.Candle,RoomSettings.WallIntensity,RoomSettings.WallLightRange,false,flames,index++);
                }
                CandleLight("Table candle light",RoomSettings.TableLightPosition,RoomSettings.TableLight,RoomSettings.TableIntensity,RoomSettings.TableLightRange,true,Array.Empty<Transform>(),index);
                PointLight("Ceiling bounce",RoomSettings.CeilingLightPosition,RoomSettings.FillLight,RoomSettings.CeilingIntensity,RoomSettings.CeilingRange);
                PointLight("Cupboard bounce",WallPoint(RoomSettings.CupboardLightPixels.x,RoomSettings.CupboardLightPixels.y,RoomSettings.CupboardLightInset),RoomSettings.FillLight,RoomSettings.CupboardIntensity,RoomSettings.CupboardRange);
                var moon = new GameObject("Blue moonlight",typeof(Light)); moon.transform.SetParent(root,false);
                moon.transform.position = WallPoint(RoomSettings.Window.center.x,RoomSettings.Window.center.y,RoomSettings.LightOffset);
                moon.transform.rotation = Quaternion.LookRotation(new Vector3(0,RoomSettings.TableHeight,RoomSettings.Length/2)-moon.transform.position);
                Light light = moon.GetComponent<Light>(); light.type = LightType.Spot; light.color = RoomSettings.Moon;
                light.intensity = RoomSettings.MoonIntensity; light.range = RoomSettings.MoonRange; light.spotAngle = RoomSettings.MoonAngle; light.shadows = LightShadows.None;
            }
            private Light PointLight(string name, Vector3 position, Color color, float intensity, float range)
            {
                var go = new GameObject(name,typeof(Light)); go.transform.SetParent(root,false); go.transform.position = position;
                Light light = go.GetComponent<Light>(); light.type = LightType.Point; light.color = color;
                light.intensity = intensity; light.range = range; light.shadows = LightShadows.None;
                return light;
            }
            private void CandleLight(string name, Vector3 position, Color color, float intensity, float range, bool shadows, Transform[] flames, int index)
            {
                Light light = PointLight(name,position,color,intensity,range);
                light.shadows = shadows ? LightShadows.Hard : LightShadows.None;
                light.gameObject.AddComponent<CandleFlicker>().Configure(light,flames,index);
            }
            private void Volume()
            {
                var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(RoomSettings.Profile);
                if (p == null) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p,RoomSettings.Profile); }
                var tonemap = Effect<Tonemapping>(p); tonemap.mode.Override(TonemappingMode.Neutral);
                var bloom = Effect<Bloom>(p); bloom.intensity.Override(RoomSettings.BloomIntensity); bloom.threshold.Override(RoomSettings.BloomThreshold); bloom.scatter.Override(RoomSettings.BloomScatter);
                var vignette = Effect<Vignette>(p); vignette.intensity.Override(RoomSettings.VignetteIntensity); vignette.smoothness.Override(RoomSettings.VignetteSmoothness);
                var go = new GameObject("Room Volume",typeof(UnityEngine.Rendering.Volume)); go.transform.SetParent(root,false);
                var volume = go.GetComponent<UnityEngine.Rendering.Volume>(); volume.isGlobal = true; volume.sharedProfile = p;
                EditorUtility.SetDirty(p);
            }
            private static T Effect<T>(VolumeProfile profile) where T : VolumeComponent, new()
            {
                if (!profile.TryGet<T>(out var result)) result = profile.Add<T>();
                // Contains は main asset と sub asset の両方を判定する。
                // 再実行時に既に保存されている override を追加し直さない。
                if (!AssetDatabase.Contains(result)) AssetDatabase.AddObjectToAsset(result,profile);
                EditorUtility.SetDirty(result); return result;
            }
        }
    }
}
