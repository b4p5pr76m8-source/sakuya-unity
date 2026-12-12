#nullable enable
namespace Sakuya.Unity
{
    public interface ITimeScaled
    {
        void Advance(float realDeltaTime, float timeScale);
    }
}
