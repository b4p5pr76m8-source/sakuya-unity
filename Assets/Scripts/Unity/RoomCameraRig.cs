#nullable enable
using Sakuya.Game;
using UnityEngine;
namespace Sakuya.Unity
{
    public sealed class RoomCameraRig : MonoBehaviour
    {
        [SerializeField] private Camera roomCamera = null!;
        [SerializeField] private Camera fixableCamera = null!;
        public Camera RoomCamera => roomCamera;
        public Camera OverlayCamera => fixableCamera;
        public void Configure(Camera room, Camera overlay) { roomCamera = room; fixableCamera = overlay; Refresh(); }
        public void Refresh()
        {
            float aspect = (float)(Config.VirtualWidth / Config.VirtualHeight);
            Rect safe=UnityEngine.Screen.safeArea;
            if(safe.width<=0 || safe.height<=0) safe=new Rect(0,0,UnityEngine.Screen.width,UnityEngine.Screen.height);
            float width=Mathf.Min(safe.width,safe.height*aspect),height=width/aspect;
            Rect rect=new Rect((safe.x+(safe.width-width)*.5f)/UnityEngine.Screen.width,
                (safe.y+(safe.height-height)*.5f)/UnityEngine.Screen.height,width/UnityEngine.Screen.width,height/UnityEngine.Screen.height);
            foreach (Camera camera in new[] { roomCamera, fixableCamera })
            {
                camera.transform.SetPositionAndRotation(UnityConfig.CameraPosition, Quaternion.Euler(UnityConfig.CameraPitch, 0, 0));
                camera.transparencySortMode = TransparencySortMode.Orthographic;
                camera.orthographic = false; camera.fieldOfView = UnityConfig.FieldOfView;
                camera.nearClipPlane = UnityConfig.NearClip; camera.farClipPlane = UnityConfig.FarClip;
                camera.rect = rect; camera.aspect = aspect;
            }
        }
        public void Render(GameState state)
        {
            Refresh();
            if (state.Screen != Sakuya.Game.Screen.Play || state.Mode != TimeMode.Stopped || state.StopElapsed >= Config.CutinTime) return;
            float phase = Mathf.Clamp01((float)(state.StopElapsed / Config.CutinTime));
            float weight = Mathf.Sin(phase * Mathf.PI);
            Quaternion baseline = Quaternion.Euler(UnityConfig.CameraPitch, 0, 0);
            Vector3 pivot = UnityConfig.CameraPosition + baseline * Vector3.forward * TimeStopSettings.CameraPivotDepth;
            Quaternion orbit = Quaternion.AngleAxis(TimeStopSettings.CameraOrbitDegrees * weight, Vector3.up);
            Quaternion rotation = orbit * baseline;
            Vector3 position = pivot + orbit * (UnityConfig.CameraPosition - pivot)
                + rotation * Vector3.forward * (TimeStopSettings.CameraDolly * weight);
            roomCamera.transform.SetPositionAndRotation(position, rotation);
            fixableCamera.transform.SetPositionAndRotation(position, rotation);
        }
        private void OnGUI()
        {
            Rect r = roomCamera.pixelRect;
            GUI.DrawTexture(new Rect(0, 0, r.xMin, UnityEngine.Screen.height), Texture2D.blackTexture);
            GUI.DrawTexture(new Rect(r.xMax, 0, UnityEngine.Screen.width - r.xMax, UnityEngine.Screen.height), Texture2D.blackTexture);
            GUI.DrawTexture(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height - r.yMax), Texture2D.blackTexture);
            GUI.DrawTexture(new Rect(0, UnityEngine.Screen.height - r.yMin, UnityEngine.Screen.width, r.yMin), Texture2D.blackTexture);
        }
    }
}
