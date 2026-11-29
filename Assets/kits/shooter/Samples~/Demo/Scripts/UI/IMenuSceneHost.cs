namespace Shooter.Runtime
{
    public interface IMenuSceneHost
    {
        int BuildIndexOf(string path);

        // シーンの表の Id で切り替えを始める。始められなければ false を返す。
        bool Go(string sceneId);

        void Quit();
    }
}
