namespace GameKit.Runtime
{
    // 見た目はゲームが決めるので、キットは濃さと進み具合だけを渡し、どう描くか (幕・絵・棒) は実装に任せる。
    public interface ILoadingScreen
    {
        void Show(float darkness, float progress);
    }
}
